using DeviceMonitor1.Models;
using DeviceMonitor1.PlcClient;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Documents;

namespace DeviceMonitor1.Services
{
    //后台采集服务
     public class PlcPollingService: IDisposable
    {
        //Modbus 单次读保持寄存器上限是 125，留点余量。
        private const int MaxBlockRegisters = 120;

        private readonly IPlcClient _plc;

        private CancellationTokenSource? _cts;//发出「请停止」的信号
        private Task? _loop; //代表那个正在跑的后台任务
        private readonly AppSettings _appSettings;

        //最近一次成功采集的值，key 为点位名称（"车间温度"等）。线程安全。
        public ConcurrentDictionary<string, double> Latest { get; } = new();

        //连接/通讯状态文本（供页面显示或排查）。
        public string Status { get; private set; } = "未启动";

        public DateTime LastUpdate { get; private set; }
        public bool IsRunning => _cts is not null;

        public PlcPollingService(IPlcClient plc,AppSettings appSettings)
        {
            _plc = plc;
            _appSettings = appSettings;
        }

        //开启一个任务
        public void Start()
        {
            if (_cts is not null) return;
            _cts = new CancellationTokenSource();//停止信号
            _loop = Task.Run(() => LoopAsync(_cts.Token));//把循环丢到线程池
        }

        public void Stop()
        {
            _cts?.Cancel();//取消任务
            try { _loop?.Wait(TimeSpan.FromSeconds(2)); } catch {  }//留两秒等待任务真的停下
            _cts?.Dispose();
            _cts = null;//为下轮开始做准备
        }
        //轮询工作
        private async Task LoopAsync(CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    try
                    {
                        if (!_plc.IsConnected)
                        {
                            Status = "正在连接...";
                            await _plc.ConnectAsync(ct);
                            Status = "已连接";
                        }

                        await ReadOnceAsync(ct);
                        LastUpdate = DateTime.Now;
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        Status = "通讯中断: " + ex.Message;
                        try { await _plc.DisconnectAsync(); } catch { }
                    }

                    try
                    {
                        await Task.Delay(_appSettings.Plc.PollIntervalMs, ct);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                }
            }
            finally
            {
                //Test时暂时交出串口
                try { await _plc.DisconnectAsync(); } catch { }
                Status = "已停止";
            }
            
        }






        private async Task ReadOnceAsync(CancellationToken ct)
        {
            var s = _appSettings;

            foreach (var block in MergeBlocks(s.Points))
            {
                try
                {
                    var regs = await _plc.ReadHoldingRegisters(s.Plc.SlaveId, block.Start, block.Length, ct);
                    foreach (var item in block.Points)
                    {
                        Latest[item.Point.Name] = PlcValue.Decode(
                            regs, item.Offset, item.Point.DataType, item.Point.WordSwap, item.Point.Scale);
                    }
                }
                catch (Modbus.SlaveException)
                {
                    // 整块越界（异常码 0x02）时降级为逐点读：能读到的先上，读不到的跳过。
                    // 这样从站寄存器数量不够时，不会因为尾部点位把整块数据全丢掉。
                    Status = "部分点位越界（Illegal Data Address），已降级逐点读取";
                    await ReadPointsIndividuallyAsync(block, s, ct);
                }
            }
        }

        //如果整块读取失败，则还原回来，一个点位请求读一次
        private async Task ReadPointsIndividuallyAsync(Block block, AppSettings s, CancellationToken ct)
        {
            foreach (var item in block.Points)
            {
                var start = (ushort)(block.Start + item.Offset);
                var count = (ushort)PlcValue.RegisterCount(item.Point.DataType);
                try
                {
                    var regs = await _plc.ReadHoldingRegisters(s.Plc.SlaveId, start, count, ct);
                    Latest[item.Point.Name] = PlcValue.Decode(
                        regs, 0, item.Point.DataType, item.Point.WordSwap, item.Point.Scale);
                }
                catch (Modbus.SlaveException)
                {
                    // 单点越界，保持上一次的值
                }
            }
        }


        private sealed class Block
        {
            public ushort Start;//从哪个寄存器开始
            public ushort Length;//读几个
            public List<(PlcPoint Point, int Offset)> Points = new();//该块中装有哪些点位
        }


        //合并尽量少的读块，减少读取次数
        private static List<Block> MergeBlocks(IReadOnlyList<PlcPoint> points)
        {
            //标清哪个地址占几个寄存器,例如(2,2),(4,1)
            var items = new List<(int Off, int Count, PlcPoint P)>();
            foreach (var p in points)
            {
                if (PlcValue.TryParseHoldingAddress(p.Address, out var off))
                    items.Add((off, PlcValue.RegisterCount(p.DataType), p));
            }
            //按地址排序
            items.Sort((a, b) => a.Off.CompareTo(b.Off));
            //贪心扫描，边扫描边合并
            var blocks = new List<Block>();
            Block? cur = null;
            foreach (var it in items)
            {
                int end = it.Off + it.Count;
                bool needNew = cur is null
                               || it.Off > cur.Start + cur.Length          // 不连续
                               || end - cur.Start > MaxBlockRegisters;     // 超过单次请求上限

                if (needNew)
                {
                    cur = new Block { Start = (ushort)it.Off, Length = (ushort)it.Count };
                    blocks.Add(cur);
                }
                else if (end > cur.Start + cur.Length)
                {
                    cur.Length = (ushort)(end - cur.Start);
                }
                cur!.Points.Add((it.P, it.Off - cur.Start));
            }
            return blocks;
        }
        public void Dispose() => Stop();
    }
}

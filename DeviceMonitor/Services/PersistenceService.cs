using DeviceMonitor1.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceMonitor1.Services
{
    public class PersistenceService:IDisposable
    {
        //每5分钟采集一次数据
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

        private readonly PlcPollingService _polling;
        private readonly IDbContextFactory<MyDbContext> _factory;

        private CancellationTokenSource? _cts;
        private Task? _loop;

        public string Status { get; private set; } = "未启动";
        public DateTime? LastSavedAt { get; private set; }
        public long SavedCount { get; private set; }

        public PersistenceService(PlcPollingService polling, IDbContextFactory<MyDbContext> factory)
        {
            _polling = polling;
            _factory = factory;
        }

        public void Start()
        {
            if (_cts is not null) return;

            _cts = new CancellationTokenSource();
            _loop = Task.Run(() => LoopAsync(_cts.Token));
        }

        public void Stop()
        {
            try { _cts?.Cancel(); } catch { }
            try { _loop?.Wait(TimeSpan.FromSeconds(3)); } catch { }

            _cts?.Dispose();
            _cts = null;
        }

        private async Task LoopAsync(CancellationToken ct)
        {
            Status = "运行中";

            while (!ct.IsCancellationRequested)
            {
                try
                {
                    await SaveSnapshotAsync(ct);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Status = "落库失败: " + ex.Message;
                }

                try
                {
                    await Task.Delay(Interval, ct);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }

            Status = "已停止";
        }

        //保存快照
        private async Task SaveSnapshotAsync(CancellationToken ct)
        {
            // 采集还没连上，不写 0，直接跳过
            if (_polling.LastUpdate == default ||
                DateTime.Now - _polling.LastUpdate > TimeSpan.FromSeconds(10))
            {
                Status = "通讯未就绪，跳过本次快照";
                return;
            }

            // 拷贝一份快照
            var snapshot = _polling.Latest.ToArray();
            if (snapshot.Length == 0)
            {
                Status = "等待采集数据";
                return;
            }

            var now = DateTime.Now;
            var rows = snapshot
                .Where(kv => !string.IsNullOrWhiteSpace(kv.Key))
                .Select(kv => new Readings
                {
                    PointName = kv.Key,
                    Value = kv.Value,
                    SampleTime = now
                })
                .ToList();

            // 不要长期持有DbContext
            await using var db = await _factory.CreateDbContextAsync(ct);
            db.readings.AddRange(rows);
            await db.SaveChangesAsync(ct);

            SavedCount += rows.Count;
            LastSavedAt = now;
            Status = "运行中";
        }

        public void Dispose() => Stop();
    }
}

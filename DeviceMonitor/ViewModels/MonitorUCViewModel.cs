using CommunityToolkit.Mvvm.ComponentModel;
using DeviceMonitor1.Models;
using DeviceMonitor1.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Threading;

namespace DeviceMonitor1.ViewModels
{
    /// <summary>
    /// 总览大屏页视图模型。
    /// 数据暂时写死（真实数据后续接 Modbus 采集），字段名与大屏 XAML 绑定一一对应。
    /// 车间详情已改为「整页导航」，浮层相关的状态与命令已移除。
    /// </summary>
    public partial class MonitorUCViewModel : ObservableObject
    {
        private readonly DispatcherTimer _clockTimer;//实时的时间钟
        private readonly PlcPollingService _polling;
        private readonly DispatcherTimer _refreshTimer;
        private readonly MonitorDataService _data;

        public MonitorUCViewModel(PlcPollingService polling, MonitorDataService data)
        {
            _polling = polling;
            _data = data;
            EnvironmentList = _data.EnvironmentList;
            AlarmList = _data.AlarmList;
            DeviceList = _data.DeviceList;
            RaderList = _data.RaderList;
            StaffOutWorkList = _data.StaffOutWorkList;
            WorkShopList = data.WorkShopList;

            // 顶部数字由数据汇总而来，保证与下方车间卡片对得上
            MachineCount = data.TotalMachineCount.ToString("D4");
            ProductCount = "1643";
            BadCount = "023";

            UpdateClock();

            // 教程里时间只在构造时取一次、且属性不通知，钟是停的；这里每秒刷新
            _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _clockTimer.Tick += (_, _) => UpdateClock();
            _clockTimer.Start();

            // 采集快、UI 慢：采集线程只写 Latest，这里 200ms 批量拉到界面
            _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            _refreshTimer.Tick += (_, _) => RefreshRealtime();
            _refreshTimer.Start();
        }

        [ObservableProperty]
        private string timeStr = DateTime.Now.ToString("HH:mm");

        [ObservableProperty]
        private string dateStr = DateTime.Now.ToString("yyyy-MM-dd");

        [ObservableProperty]
        private string weekStr = new[] { "星期日", "星期一", "星期二", "星期三", "星期四", "星期五", "星期六" }[(int)DateTime.Now.DayOfWeek];

        [ObservableProperty]
        private string machineCount = string.Empty;

        [ObservableProperty]
        private string productCount = "1643";

        [ObservableProperty]
        private string badCount = "023";

        public ObservableCollection<EnvironmentModel> EnvironmentList { get; } = new();
        public List<AlarmModel> AlarmList { get; } = new();
        public List<DeviceModel> DeviceList { get; } = new();
        public List<RaderModel> RaderList { get; } = new();
        public List<StaffOutModel> StaffOutWorkList { get; } = new();
        public List<WorkShopModel> WorkShopList { get; } = new();

        private void UpdateClock()
        {
            var now = DateTime.Now;
            TimeStr = now.ToString("HH:mm");
            DateStr = now.ToString("yyyy-MM-dd");
            WeekStr = new[] { "星期日", "星期一", "星期二", "星期三", "星期四", "星期五", "星期六" }[(int)now.DayOfWeek];
        }
        //人工匹配点位表和界面绑定的数据
        private void RefreshRealtime()
        {
            MapEnv("光照(Lux)", "光照");
            MapEnv("噪音(db)", "噪音");
            MapEnv("温度(℃)", "车间温度");
            MapEnv("湿度(%)", "车间湿度");
            MapEnv("PM2.5(µg/m³)", "PM2.5");
            MapEnv("硫化氢(PPM)", "硫化氢");
            MapEnv("氮气(PPM)", "氮气");

            MapDevice("电能(Kw.h)", "电能");
            MapDevice("电压(V)", "电压");
            MapDevice("电流(A)", "电流");
            MapDevice("压差(kpa)", "压差");
            MapDevice("温度(℃)", "设备温度");
            MapDevice("振动(mm/s)", "振动");
            MapDevice("转速(r/min)", "转速");
            MapDevice("气压(kpa)", "气压");

            // 车间统计与机台明细统一用本地数据，不从从站读（避免"统计 0 / 明细 44"）
            // RefreshWorkShops();
        }

        //private void RefreshWorkShops()
        //{
        //    foreach (var ws in WorkShopList)
        //    {
        //        // 「作业」读不到 = 这个车间的数据还没到，整车间跳过
        //        if (!_polling.Latest.TryGetValue(ws.WorkShopName + "作业", out var w)) continue;

        //        _polling.Latest.TryGetValue(ws.WorkShopName + "等待", out var a);
        //        _polling.Latest.TryGetValue(ws.WorkShopName + "故障", out var f);
        //        _polling.Latest.TryGetValue(ws.WorkShopName + "停机", out var s);

        //        // 唯一数据源:用 PLC 的车间计数把机台列表增量对齐
        //        ws.SyncFromCounts((int)(w + 0.5), (int)(a + 0.5), (int)(f + 0.5), (int)(s + 0.5));
        //    }

        //    MachineCount = WorkShopList.Sum(x => x.TotalCount).ToString("D4");
        //}

        private void MapEnv(string itemName, string pointName)
        {
            if (!_polling.Latest.TryGetValue(pointName, out var value)) return;   // 没读到就保留旧值
            foreach (var item in EnvironmentList)
                if (item.EnItemName == itemName) { item.EnItemValue = value; return; }
        }

        private void MapDevice(string itemName, string pointName)
        {
            if (!_polling.Latest.TryGetValue(pointName, out var value)) return;
            foreach (var item in DeviceList)
                if (item.DeviceItem == itemName) { item.Value = value; return; }
        }
    }
}
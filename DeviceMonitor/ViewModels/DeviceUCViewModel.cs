using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DeviceMonitor1.Models;
using DeviceMonitor1.PlcClient;
using DeviceMonitor1.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace DeviceMonitor1.ViewModels
{
    public partial class DeviceUCViewModel : ObservableObject
    {
        private readonly PlcPollingService _polling;
        private readonly AppSettings _appSettings;
        private readonly IPlcClient _plc;
        private readonly DispatcherTimer _timer;
        private readonly List<PointRowViewModel> _allRows = new();
        private string _pointSignature = string.Empty;

        public DeviceUCViewModel(PlcPollingService polling, AppSettings appSettings, IPlcClient plc)
        {
            _polling = polling;
            _appSettings = appSettings;
            _plc = plc;

            GroupOptions = new[] { "全部", "环境", "设备", "车间汇总" };
            StatusOptions = new[] { "全部", "正常", "无数据" };

            RebuildRows();
            ApplyFilter();
            Refresh();

            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _timer.Tick += (_, _) => Refresh();
            _timer.Start();
        }

        public ObservableCollection<PointRowViewModel> Rows { get; } = new();
        public IReadOnlyList<string> GroupOptions { get; }
        public IReadOnlyList<string> StatusOptions { get; }

        [ObservableProperty] private string selectedGroup = "全部";
        [ObservableProperty] private string selectedStatus = "全部";
        [ObservableProperty] private string searchText = string.Empty;

        [ObservableProperty] private string connectionText = "未启动";
        [ObservableProperty] private bool isConnected;
        [ObservableProperty] private string connectionSubText = string.Empty;
        [ObservableProperty] private string serialText = string.Empty;
        [ObservableProperty] private string serialSubText = string.Empty;
        [ObservableProperty] private string pointCountText = "0 个点位";
        [ObservableProperty] private string pointStateText = string.Empty;
        [ObservableProperty] private string pollingText = string.Empty;
        [ObservableProperty] private string lastUpdateText = "--";
        [ObservableProperty] private string footerText = string.Empty;
        [ObservableProperty] private string actionMessage = string.Empty;

        partial void OnSelectedGroupChanged(string value) => ApplyFilter();
        partial void OnSelectedStatusChanged(string value) => ApplyFilter();
        partial void OnSearchTextChanged(string value) => ApplyFilter();

        private void RebuildRows()
        {
            _allRows.Clear();
            int index = 1;
            foreach (var p in _appSettings.Points)
            {
                _allRows.Add(new PointRowViewModel(index++, p, Classify(p))
                {
                    IntervalText = $"{_appSettings.Plc.PollIntervalMs}ms"
                });
            }
            _pointSignature = ComputeSignature();
        }

        private string ComputeSignature()
            => string.Join("|", _appSettings.Points.Select(p =>
                $"{p.Name}:{p.Address}:{p.DataType}:{p.Unit}:{p.WordSwap}:{p.Scale.ToString(CultureInfo.InvariantCulture)}"));

        private static string Classify(PlcPoint p)
        {
            if (PlcValue.TryParseHoldingAddress(p.Address, out var offset))
            {
                if (offset < 9) return "环境";
                if (offset < 20) return "设备";
            }
            return "车间汇总";
        }

        private void Refresh()
        {
            if (ComputeSignature() != _pointSignature)
            {
                RebuildRows();
                ApplyFilter();
            }

            var s = _appSettings.Plc;
            IsConnected = _plc.IsConnected;
            ConnectionText = IsConnected ? $"已连接（{s.Mode}）" : _polling.Status;
            ConnectionSubText = IsConnected
                ? $"PLC 通讯正常 · 从站 #{s.SlaveId}"
                : "串口未打开或通讯异常，请检查系统设置";
            SerialText = $"{s.PortName} | {s.BaudRate}, {ParityShort(s.Parity)}, {s.DataBits}, {s.StopBits}";
            SerialSubText = $"从站号: #{s.SlaveId} | 采集周期: {s.PollIntervalMs}ms";

            int normal = 0;
            var updated = _polling.LastUpdate == default ? "--" : _polling.LastUpdate.ToString("HH:mm:ss");
            foreach (var row in _allRows)
            {
                row.IntervalText = $"{s.PollIntervalMs}ms";
                if (_polling.Latest.TryGetValue(row.Name, out var value))
                {
                    row.ValueText = FormatValue(value);
                    row.StatusText = "正常";
                    row.IsNormal = true;
                    row.UpdatedText = updated;
                    normal++;
                }
                else
                {
                    row.ValueText = "--";
                    row.StatusText = "无数据";
                    row.IsNormal = false;
                    row.UpdatedText = "--";
                }
            }

            PointCountText = $"{_allRows.Count} 个点位";
            PointStateText = $"正常: {normal} | 无数据: {_allRows.Count - normal}";
            PollingText = $"采集周期: {s.PollIntervalMs}ms";
            LastUpdateText = _polling.LastUpdate == default
                ? "尚未采集"
                : $"最后更新: {_polling.LastUpdate:HH:mm:ss}";
            FooterText = $"共 {_allRows.Count} 个点位 | 正常 {normal} | 无数据 {_allRows.Count - normal}";
        }

        private void ApplyFilter()
        {
            IEnumerable<PointRowViewModel> query = _allRows;

            if (SelectedGroup != "全部")
                query = query.Where(r => r.Group == SelectedGroup);

            if (SelectedStatus != "全部")
                query = query.Where(r => r.StatusText == SelectedStatus);

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var keyword = SearchText.Trim();
                query = query.Where(r =>
                    r.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    r.Address.Contains(keyword, StringComparison.OrdinalIgnoreCase));
            }

            Rows.Clear();
            int seq = 1;
            foreach (var row in query)
            {
                row.Seq = seq++;
                Rows.Add(row);
            }
        }

        [RelayCommand]
        private async Task ReReadAsync(PointRowViewModel? row)
        {
            if (row is null) return;

            if (!PlcValue.TryParseHoldingAddress(row.Address, out var offset))
            {
                ActionMessage = $"点位「{row.Name}」地址无效：{row.Address}";
                return;
            }

            try
            {
                var count = (ushort)PlcValue.RegisterCount(row.DataType);
                var regs = await _plc.ReadHoldingRegisters(_appSettings.Plc.SlaveId, offset, count);
                var value = PlcValue.Decode(regs, 0, row.DataType, row.Point.WordSwap, row.Point.Scale);
                _polling.Latest[row.Name] = value;
                ActionMessage = $"已重读「{row.Name}」：{FormatValue(value)} {row.Unit}";
                Refresh();
            }
            catch (Exception ex)
            {
                ActionMessage = $"重读「{row.Name}」失败：{ex.Message}";
            }
        }

        private static string FormatValue(double value)
            => value.ToString("0.###", CultureInfo.InvariantCulture);

        private static string ParityShort(string? parity)
            => (parity ?? string.Empty).Trim().ToUpperInvariant() switch
            {
                "EVEN" or "E" => "E",
                "ODD" or "O" => "O",
                "MARK" or "M" => "M",
                "SPACE" or "S" => "S",
                _ => "N"
            };
    }

    public sealed partial class PointRowViewModel : ObservableObject
    {
        public PlcPoint Point { get; }
        public string Group { get; }

        public PointRowViewModel(int index, PlcPoint point, string group)
        {
            Point = point;
            Group = group;
            seq = index;
        }

        [ObservableProperty] private int seq;
        [ObservableProperty] private string valueText = "--";
        [ObservableProperty] private string statusText = "无数据";
        [ObservableProperty] private bool isNormal;
        [ObservableProperty] private string updatedText = "--";
        [ObservableProperty] private string intervalText = string.Empty;

        public string Name => Point.Name;
        public string Address => Point.Address;
        public string DataType => Point.DataType;
        public string Unit => Point.Unit;
    }
}

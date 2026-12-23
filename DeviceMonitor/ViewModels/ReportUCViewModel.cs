using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DeviceMonitor1.Models;
using DeviceMonitor1.Services;
using Microsoft.EntityFrameworkCore;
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
    public partial class ReportUCViewModel : ObservableObject
    {
        private const int PageSize = 50;
        private const string AllPoints = "全部点位";

        private readonly IDbContextFactory<MyDbContext> _factory;
        private readonly AppSettings _appSettings;
        private readonly PersistenceService _persistence;
        private readonly DispatcherTimer _statsTimer;
        private readonly DispatcherTimer _queryDebounce;
        private bool _loading;
        private bool _ready;
        private string _pointSignature = string.Empty;

        private DateTime _qStart = DateTime.Today;
        private DateTime _qEndExclusive = DateTime.Today.AddDays(1);
        private string _qPoint = AllPoints;
        private string _qAggregate = "原始数据 (5 分钟)";

        public ReportUCViewModel(
            IDbContextFactory<MyDbContext> factory,
            AppSettings appSettings,
            PersistenceService persistence)
        {
            _factory = factory;
            _appSettings = appSettings;
            _persistence = persistence;

            _queryDebounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _queryDebounce.Tick += async (_, _) =>
            {
                _queryDebounce.Stop();
                await QueryIfValidAsync();
            };

            AggregateOptions = new[] { "原始数据 (5 分钟)", "按小时平均", "按日汇总" };
            SelectedAggregate = AggregateOptions[0];

            RefreshPointOptions();
            UpdatePersistenceText();

            _statsTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
            _statsTimer.Tick += async (_, _) =>
            {
                RefreshPointOptions();
                UpdatePersistenceText();
                await RefreshStatsAsync();
            };
            _statsTimer.Start();

            _ready = true;
            _ = InitAsync();
        }

        public ObservableCollection<ReportRowViewModel> Rows { get; } = new();
        public ObservableCollection<string> PointOptions { get; } = new();
        public IReadOnlyList<string> AggregateOptions { get; }

        [ObservableProperty] private DateTime? startDate = DateTime.Today;
        [ObservableProperty] private DateTime? endDate = DateTime.Today;
        [ObservableProperty] private string selectedPoint = AllPoints;
        [ObservableProperty] private string selectedAggregate = "原始数据 (5 分钟)";

        [ObservableProperty] private string todayCountText = "0 条";
        [ObservableProperty] private string earliestText = "--";
        [ObservableProperty] private string latestText = "--";
        [ObservableProperty] private string batchHintText = string.Empty;
        [ObservableProperty] private string persistenceStatusText = "未启动";
        [ObservableProperty] private string persistenceSubText = string.Empty;

        [ObservableProperty] private int pageIndex = 1;
        [ObservableProperty] private int totalPages = 1;
        [ObservableProperty] private int totalCount;
        [ObservableProperty] private bool hasPrev;
        [ObservableProperty] private bool hasNext;
        [ObservableProperty] private bool hasRows;
        [ObservableProperty] private string totalText = "共 0 条记录";
        [ObservableProperty] private string errorMessage = string.Empty;

        private async Task InitAsync()
        {
            await RefreshStatsAsync();
            await QueryAsync();
        }

        partial void OnStartDateChanged(DateTime? value) => QueueAutoQuery();
        partial void OnEndDateChanged(DateTime? value) => QueueAutoQuery();
        partial void OnSelectedPointChanged(string value) => QueueAutoQuery();
        partial void OnSelectedAggregateChanged(string value) => QueueAutoQuery();

        private void QueueAutoQuery()
        {
            if (!_ready) return;
            _queryDebounce.Stop();
            _queryDebounce.Start();
        }

        /// <summary>
        /// 输入变化后自动查询：只有日期完整合法时才查询，输入到一半不弹错误。
        /// </summary>
        private async Task QueryIfValidAsync()
        {
            if (StartDate is not DateTime start || EndDate is not DateTime end) return;
            if (end < start) return;

            ErrorMessage = string.Empty;
            _qStart = start.Date;
            _qEndExclusive = end.Date.AddDays(1);
            _qPoint = string.IsNullOrEmpty(SelectedPoint) ? AllPoints : SelectedPoint;
            _qAggregate = SelectedAggregate;
            PageIndex = 1;
            await LoadPageAsync();
        }

        [RelayCommand]
        private async Task QueryAsync()
        {
            if (StartDate is not DateTime start || EndDate is not DateTime end)
            {
                ErrorMessage = "请选择开始日期和结束日期";
                return;
            }

            if (end < start)
            {
                ErrorMessage = "结束日期不能早于开始日期";
                return;
            }

            ErrorMessage = string.Empty;
            _qStart = start.Date;
            _qEndExclusive = end.Date.AddDays(1);
            _qPoint = string.IsNullOrEmpty(SelectedPoint) ? AllPoints : SelectedPoint;
            _qAggregate = SelectedAggregate;
            PageIndex = 1;
            await LoadPageAsync();
        }

        [RelayCommand]
        private async Task PrevPageAsync()
        {
            if (PageIndex <= 1) return;
            PageIndex--;
            await LoadPageAsync();
        }

        [RelayCommand]
        private async Task NextPageAsync()
        {
            if (PageIndex >= TotalPages) return;
            PageIndex++;
            await LoadPageAsync();
        }

        [RelayCommand]
        private async Task RefreshAsync()
        {
            await RefreshStatsAsync();
            await QueryAsync();
        }

        private void RefreshPointOptions()
        {
            var signature = string.Join("|", _appSettings.Points.Select(p => p.Name));
            if (signature == _pointSignature && PointOptions.Count > 0) return;

            _pointSignature = signature;
            var current = SelectedPoint;

            PointOptions.Clear();
            PointOptions.Add(AllPoints);
            foreach (var name in _appSettings.Points
                         .Select(p => p.Name)
                         .Where(n => !string.IsNullOrWhiteSpace(n))
                         .Distinct())
            {
                PointOptions.Add(name);
            }

            SelectedPoint = PointOptions.Contains(current) ? current : AllPoints;
            BatchHintText = $"持久化服务每 5 分钟写入 {_appSettings.Points.Count} 个点位（T_Readings）";
        }

        private void UpdatePersistenceText()
        {
            PersistenceStatusText = _persistence.Status;
            PersistenceSubText = _persistence.LastSavedAt is DateTime t
                ? $"每 5 分钟一批 · 最近落库: {t:HH:mm:ss} · 已写 {_persistence.SavedCount:N0} 条"
                : "每 5 分钟一批 · 尚未落库";
        }

        private async Task RefreshStatsAsync()
        {
            try
            {
                await using var db = await _factory.CreateDbContextAsync();
                var today = DateTime.Today;
                var tomorrow = today.AddDays(1);
                var todayQuery = db.readings.AsNoTracking()
                    .Where(r => r.SampleTime >= today && r.SampleTime < tomorrow);

                var count = await todayQuery.CountAsync();
                TodayCountText = $"{count:N0} 条";

                var earliest = await todayQuery
                    .OrderBy(r => r.SampleTime)
                    .Select(r => r.SampleTime)
                    .FirstOrDefaultAsync();
                var latest = await todayQuery
                    .OrderByDescending(r => r.SampleTime)
                    .Select(r => r.SampleTime)
                    .FirstOrDefaultAsync();

                EarliestText = earliest == default ? "--" : earliest.ToString("yyyy-MM-dd HH:mm:ss");
                LatestText = latest == default ? "--" : latest.ToString("yyyy-MM-dd HH:mm:ss");
            }
            catch (Exception ex)
            {
                ErrorMessage = "读取采集统计失败：" + ex.Message;
            }
        }

        private async Task LoadPageAsync()
        {
            if (_loading) return;
            _loading = true;

            try
            {
                await using var db = await _factory.CreateDbContextAsync();

                var query = db.readings.AsNoTracking()
                    .Where(r => r.SampleTime >= _qStart && r.SampleTime < _qEndExclusive);
                if (!string.IsNullOrWhiteSpace(_qPoint) && _qPoint != AllPoints)
                    query = query.Where(r => r.PointName == _qPoint);

                var pointMap = _appSettings.Points
                    .GroupBy(p => p.Name)
                    .ToDictionary(g => g.Key, g => g.First());

                int total;
                List<ReportRowViewModel> pageRows;

                if (_qAggregate == AggregateOptions[0])
                {
                    total = await query.CountAsync();
                    var rows = await query
                        .OrderByDescending(r => r.SampleTime)
                        .ThenBy(r => r.PointName)
                        .Skip((PageIndex - 1) * PageSize)
                        .Take(PageSize)
                        .Select(r => new { r.PointName, r.Value, r.SampleTime })
                        .ToListAsync();

                    pageRows = rows
                        .Select(r => BuildRow(r.PointName, r.Value, r.SampleTime, pointMap, "正常", "PersistenceService"))
                        .ToList();
                }
                else
                {
                    var daily = _qAggregate == AggregateOptions[2];
                    var raw = await query
                        .Select(r => new { r.PointName, r.Value, r.SampleTime })
                        .ToListAsync();

                    var grouped = raw
                        .GroupBy(r => (r.PointName, Bucket: daily
                            ? r.SampleTime.Date
                            : new DateTime(r.SampleTime.Year, r.SampleTime.Month, r.SampleTime.Day, r.SampleTime.Hour, 0, 0)))
                        .Select(g => new
                        {
                            g.Key.PointName,
                            g.Key.Bucket,
                            Value = g.Average(x => x.Value),
                            Count = g.Count()
                        })
                        .OrderByDescending(x => x.Bucket)
                        .ThenBy(x => x.PointName)
                        .ToList();

                    total = grouped.Count;
                    pageRows = grouped
                        .Skip((PageIndex - 1) * PageSize)
                        .Take(PageSize)
                        .Select(x => BuildRow(
                            x.PointName,
                            x.Value,
                            x.Bucket,
                            pointMap,
                            daily ? $"按日汇总（{x.Count} 条）" : $"按小时平均（{x.Count} 条）",
                            daily ? "按日汇总" : "按小时平均"))
                        .ToList();
                }

                var pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
                if (PageIndex > pages) PageIndex = pages;
                if (PageIndex < 1) PageIndex = 1;

                TotalCount = total;
                TotalPages = pages;
                HasPrev = PageIndex > 1;
                HasNext = PageIndex < pages;

                Rows.Clear();
                int seq = (PageIndex - 1) * PageSize + 1;
                foreach (var r in pageRows)
                {
                    r.Seq = seq++;
                    Rows.Add(r);
                }

                HasRows = Rows.Count > 0;
                TotalText = $"共 {total} 条记录 | 每页 {PageSize} 条 | 第 {PageIndex} / {pages} 页";
            }
            catch (Exception ex)
            {
                ErrorMessage = "查询采集数据失败：" + ex.Message;
            }
            finally
            {
                _loading = false;
            }
        }

        private static ReportRowViewModel BuildRow(
            string pointName,
            double value,
            DateTime time,
            Dictionary<string, PlcPoint> pointMap,
            string status,
            string source)
        {
            pointMap.TryGetValue(pointName, out var p);
            return new ReportRowViewModel
            {
                TimeText = time.ToString("yyyy-MM-dd HH:mm:ss"),
                PointName = pointName,
                Address = p?.Address ?? "--",
                DataType = p?.DataType ?? "--",
                ValueText = FormatValue(value),
                Unit = p?.Unit ?? string.Empty,
                StatusText = status,
                SourceText = source
            };
        }

        private static string FormatValue(double value)
            => value.ToString("0.###", CultureInfo.InvariantCulture);
    }

    public sealed class ReportRowViewModel
    {
        public int Seq { get; set; }
        public string TimeText { get; init; } = string.Empty;
        public string PointName { get; init; } = string.Empty;
        public string Address { get; init; } = "--";
        public string DataType { get; init; } = "--";
        public string ValueText { get; init; } = "--";
        public string Unit { get; init; } = string.Empty;
        public string StatusText { get; init; } = "正常";
        public string SourceText { get; init; } = string.Empty;
    }
}

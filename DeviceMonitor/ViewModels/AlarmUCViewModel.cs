using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DeviceMonitor1.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace DeviceMonitor1.ViewModels
{
    public partial class AlarmUCViewModel : ObservableObject
    {
        private const int PageSize = 10;

        private readonly IDbContextFactory<MyDbContext> _factory;
        private readonly DispatcherTimer _timer;
        private bool _loading;

        public AlarmUCViewModel(IDbContextFactory<MyDbContext> factory)
        {
            _factory = factory;
            FilterOptions = new[] { "全部", "未确认", "进行中", "已恢复/已确认" };

            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
            _timer.Tick += async (_, _) => await LoadAsync();
            _timer.Start();

            _ = LoadAsync();
        }

        public ObservableCollection<AlarmRowViewModel> Rows { get; } = new();
        public IReadOnlyList<string> FilterOptions { get; }

        [ObservableProperty] private string selectedFilter = "全部";
        [ObservableProperty] private string searchText = string.Empty;
        [ObservableProperty] private int pageIndex = 1;
        [ObservableProperty] private int totalPages = 1;
        [ObservableProperty] private int totalCount;
        [ObservableProperty] private bool hasPrev;
        [ObservableProperty] private bool hasNext;
        [ObservableProperty] private bool hasRows;

        [ObservableProperty] private int unackedCount;
        [ObservableProperty] private int ongoingCount;
        [ObservableProperty] private int totalAlarmCount;
        [ObservableProperty] private int ackedCount;
        [ObservableProperty] private string ackRateText = "确认率 0%";
        [ObservableProperty] private string totalCountText = "共 0 条记录";
        [ObservableProperty] private string pageText = "第 1 / 1 页";
        [ObservableProperty] private string errorMessage = string.Empty;

        partial void OnSelectedFilterChanged(string value)
        {
            PageIndex = 1;
            _ = LoadAsync();
        }

        partial void OnSearchTextChanged(string value)
        {
            PageIndex = 1;
            _ = LoadAsync();
        }

        [RelayCommand]
        private async Task RefreshAsync() => await LoadAsync();

        [RelayCommand]
        private async Task PrevPageAsync()
        {
            if (PageIndex <= 1) return;
            PageIndex--;
            await LoadAsync();
        }

        [RelayCommand]
        private async Task NextPageAsync()
        {
            if (PageIndex >= TotalPages) return;
            PageIndex++;
            await LoadAsync();
        }

        [RelayCommand]
        private async Task AckAsync(AlarmRowViewModel? row)
        {
            if (row is null || row.IsAcked) return;

            try
            {
                await using var db = await _factory.CreateDbContextAsync();
                var entity = await db.alarmRecords.FirstOrDefaultAsync(a => a.Id == row.Id);
                if (entity is null) return;

                entity.IsAcked = true;
                await db.SaveChangesAsync();
                ErrorMessage = string.Empty;
                await LoadAsync();
            }
            catch (Exception ex)
            {
                ErrorMessage = "确认报警失败：" + ex.Message;
            }
        }

        private async Task LoadAsync()
        {
            if (_loading) return;
            _loading = true;

            try
            {
                await using var db = await _factory.CreateDbContextAsync();
                var all = await db.alarmRecords.AsNoTracking()
                    .OrderByDescending(a => a.StartAt)
                    .ToListAsync();

                UnackedCount = all.Count(a => !a.IsAcked);
                OngoingCount = all.Count(a => a.EndAt == null);
                TotalAlarmCount = all.Count;
                AckedCount = all.Count(a => a.IsAcked);
                AckRateText = all.Count == 0
                    ? "确认率 0%"
                    : $"确认率 {AckedCount * 100.0 / all.Count:0.0}%";

                IEnumerable<AlarmRecord> filtered = all;
                switch (SelectedFilter)
                {
                    case "未确认":
                        filtered = filtered.Where(a => !a.IsAcked);
                        break;
                    case "进行中":
                        filtered = filtered.Where(a => a.EndAt == null);
                        break;
                    case "已恢复/已确认":
                        filtered = filtered.Where(a => a.IsAcked || a.EndAt != null);
                        break;
                }

                if (!string.IsNullOrWhiteSpace(SearchText))
                {
                    var kw = SearchText.Trim();
                    filtered = filtered.Where(a =>
                        (a.Num ?? string.Empty).Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        (a.AlarmMessage ?? string.Empty).Contains(kw, StringComparison.OrdinalIgnoreCase));
                }

                var list = filtered.ToList();
                TotalCount = list.Count;

                var pages = Math.Max(1, (int)Math.Ceiling(list.Count / (double)PageSize));
                if (PageIndex > pages) PageIndex = pages;
                if (PageIndex < 1) PageIndex = 1;

                TotalPages = pages;
                HasPrev = PageIndex > 1;
                HasNext = PageIndex < pages;

                var now = DateTime.Now;
                Rows.Clear();
                int seq = (PageIndex - 1) * PageSize + 1;
                foreach (var a in list.Skip((PageIndex - 1) * PageSize).Take(PageSize))
                {
                    Rows.Add(new AlarmRowViewModel(a, seq++, now));
                }

                HasRows = Rows.Count > 0;
                TotalCountText = $"共 {TotalCount} 条记录 | 数据库源: T_Alarms";
                PageText = $"每页 {PageSize} 条 | 第 {PageIndex} / {pages} 页";
            }
            catch (Exception ex)
            {
                ErrorMessage = "读取报警记录失败：" + ex.Message;
            }
            finally
            {
                _loading = false;
            }
        }
    }

    public sealed class AlarmRowViewModel
    {
        public long Id { get; }
        public int Seq { get; }
        public string Num { get; }
        public string Message { get; }
        public string StartText { get; }
        public string EndText { get; }
        public string DurationText { get; }
        public string AckText { get; }
        public bool IsAcked { get; }

        public AlarmRowViewModel(AlarmRecord record, int seq, DateTime now)
        {
            Id = record.Id;
            Seq = seq;
            Num = record.Num ?? string.Empty;
            Message = record.AlarmMessage ?? string.Empty;
            StartText = record.StartAt.ToString("yyyy-MM-dd HH:mm:ss");
            EndText = record.EndAt.HasValue
                ? record.EndAt.Value.ToString("yyyy-MM-dd HH:mm:ss")
                : "-- (进行中)";

            var end = record.EndAt ?? now;
            var span = end - record.StartAt;
            if (span < TimeSpan.Zero) span = TimeSpan.Zero;
            DurationText = record.EndAt.HasValue
                ? FormatDuration(span)
                : FormatDuration(span) + " (进行中)";

            IsAcked = record.IsAcked;
            AckText = record.IsAcked ? "已确认" : "未确认";
        }

        private static string FormatDuration(TimeSpan d)
        {
            if (d.TotalDays >= 1) return $"{(int)d.TotalDays}天 {d.Hours:00}h {d.Minutes:00}m";
            if (d.TotalHours >= 1) return $"{(int)d.TotalHours}h {d.Minutes:00}m";
            return $"{d.Minutes}分{d.Seconds:00}秒";
        }
    }
}

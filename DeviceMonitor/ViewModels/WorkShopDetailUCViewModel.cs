using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DeviceMonitor1.Models;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace DeviceMonitor1.ViewModels
{
    /// <summary>
    /// 车间详情页视图模型：由某个车间驱动，展示机台列表并按状态筛选。
    /// 每次点「详情」都会 new 一个新的实例，所以筛选状态天然从「全部」开始。
    /// </summary>
    public partial class WorkShopDetailUCViewModel : ObservableObject
    {
        private readonly WorkShopModel _workShop;

        public WorkShopDetailUCViewModel(WorkShopModel workShop)
        {
            _workShop = workShop;
            _workShop.PropertyChanged += OnWorkShopChanged;
            ApplyFilter();
        }

        public string WorkShopName => _workShop.WorkShopName;
        public int TotalCount => _workShop.TotalCount;
        public int WorkingCount => _workShop.WorkingCount;
        public int WaitCount => _workShop.WaitCount;
        public int WrongCount => _workShop.WrongCount;
        public int StopCount => _workShop.StopCount;

        /// <summary>当前筛选：全部 / 作业中 / 等待 / 故障 / 停机</summary>
        [ObservableProperty]
        private string statusFilter = "全部";

        /// <summary>筛选后的机台，绑定到页面里的 ItemsControl</summary>
        public ObservableCollection<MachineModel> SelectedMachines { get; } = new();

        // 筛选值一变就重算（[ObservableProperty] 生成的钩子）
        partial void OnStatusFilterChanged(string value) => ApplyFilter();

        [RelayCommand]
        private void ChangeFilter(string? status) => StatusFilter = status ?? "全部";

        private void ApplyFilter()
        {
            SelectedMachines.Clear();
            foreach (var machine in _workShop.MachineList)
            {
                if (StatusFilter == "全部" || machine.Status == StatusFilter)
                    SelectedMachines.Add(machine);
            }
        }

        private void OnWorkShopChanged(object? sender, PropertyChangedEventArgs e)
        {
            OnPropertyChanged(nameof(TotalCount));
            OnPropertyChanged(nameof(WorkingCount));
            OnPropertyChanged(nameof(WaitCount));
            OnPropertyChanged(nameof(WrongCount));
            OnPropertyChanged(nameof(StopCount));

            if (e.PropertyName is nameof(WorkShopModel.WorkingCount) or nameof(WorkShopModel.WaitCount)
        or nameof(WorkShopModel.WrongCount) or nameof(WorkShopModel.StopCount))
                ApplyFilter();
        }
    }
}
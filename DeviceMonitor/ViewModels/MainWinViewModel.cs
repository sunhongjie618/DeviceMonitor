using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DeviceMonitor1.Models;
using DeviceMonitor1.PlcClient;
using DeviceMonitor1.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Generic;

namespace DeviceMonitor1.ViewModels
{
    /// <summary>
    /// 主窗口视图模型：左侧菜单 + 内容区切换。
    /// 目前只有「总览大屏」有页面，其余菜单项点击后内容区为空（页面还没建）。
    /// </summary>
    public partial class MainWinViewModel : ObservableObject
    {
        private readonly Dictionary<string, object> _pageCache = new();
        private readonly IServiceProvider _services;
        private readonly Stack<object> _backStack = new();//返回的历史栈
        private readonly AppSettings _appsettings;
        private readonly PlcPollingService _polling;
        private readonly MonitorDataService _data;

        public MainWinViewModel(IServiceProvider service, AppSettings appsettings,PlcPollingService polling,MonitorDataService data)
        {
            // 先存字段
            _services = service;
            _appsettings = appsettings;
            _polling = polling;
            _data = data;

            // 再建菜单、触发导航
            CreateMenu();
            SelectedMenu = LeftMenuList[0];
        }

        [ObservableProperty]
        private List<LeftMenuInfo> leftMenuList = new();

        [ObservableProperty]
        private LeftMenuInfo? selectedMenu;

        [ObservableProperty]
        private object? currentPage;
        [RelayCommand]
        private void ShowSettings()
        {
            var item = LeftMenuList.FirstOrDefault(m => m.ViewName == "SettingsUC");
            if (item is null) return;
            // 已经停在系统设置页时要主动刷新触发导航
            if (ReferenceEquals(SelectedMenu, item))
            {
                _backStack.Clear();
                CurrentPage = GetOrCreatePage(item.ViewName);
                return;
            }

            SelectedMenu = item;
        }

        /// <summary>大屏车间卡片上的 [详情]：下钻到该车间的详情页</summary>
        [RelayCommand]
        private void ShowDetail(WorkShopModel? workShop)
        {
            if (workShop is null) return;

            Navigate(ActivatorUtilities.CreateInstance<WorkShopDetailUCViewModel>(_services, workShop));
        }

        /// <summary>车间详情页的「返回」：回到进入前的页面（大屏或车间列表）</summary>
        [RelayCommand]
        private void GoBackMonitor()
        {
            CurrentPage = _backStack.Count > 0
                ? _backStack.Pop()
                : GetOrCreatePage("MonitorUC");
        }

        private void Navigate(object page)
        {
            if (CurrentPage is not null)
                _backStack.Push(CurrentPage);

            CurrentPage = page;
        }

        // 菜单选中变化 → 切换内容区页面
        partial void OnSelectedMenuChanged(LeftMenuInfo? value)
        {
            if (value is null) return;
            _backStack.Clear();
            CurrentPage = GetOrCreatePage(value.ViewName);
        }

        //按菜单 ViewName 取页面 VM（缓存 = 页面保活，切回来不重建）
        private object? GetOrCreatePage(string viewName)
        {
            if (_pageCache.TryGetValue(viewName, out var cached))
                return cached;

            object? page = viewName switch
            {
                "MonitorUC" => _services.GetRequiredService<MonitorUCViewModel>(),
                "WorkshopUC" => _services.GetRequiredService<WorkShopListUCViewModel>(),
                "DeviceUC" => _services.GetRequiredService<DeviceUCViewModel>(),
                "AlarmUC" => _services.GetRequiredService<AlarmUCViewModel>(),
                "ReportUC" => _services.GetRequiredService<ReportUCViewModel>(),
                "SettingsUC" => _services.GetRequiredService<SettingsUCViewModel>(),
                _ => _services.GetRequiredService<MonitorUCViewModel>()
            };

            if (page is not null)
                _pageCache[viewName] = page;

            return page;
        }

        // 静态菜单数据
        private void CreateMenu()
        {
            LeftMenuList.Add(new LeftMenuInfo { Icon = "Home", MenuName = "总览大屏", ViewName = "MonitorUC" });
            LeftMenuList.Add(new LeftMenuInfo { Icon = "Factory", MenuName = "车间监控", ViewName = "WorkshopUC" });
            LeftMenuList.Add(new LeftMenuInfo { Icon = "Wrench", MenuName = "设备管理", ViewName = "DeviceUC" });
            LeftMenuList.Add(new LeftMenuInfo { Icon = "Bell", MenuName = "报警中心", ViewName = "AlarmUC" });
            LeftMenuList.Add(new LeftMenuInfo { Icon = "ChartBar", MenuName = "数据报表", ViewName = "ReportUC" });
            LeftMenuList.Add(new LeftMenuInfo { Icon = "Cog", MenuName = "系统设置", ViewName = "SettingsUC" });
        }
    }
}

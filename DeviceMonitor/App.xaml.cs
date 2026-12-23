using DeviceMonitor1.Models;
using DeviceMonitor1.PlcClient;
using DeviceMonitor1.Services;
using DeviceMonitor1.ViewModels;
using DeviceMonitor1.Views;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace DeviceMonitor1
{
    public partial class App : Application
    {
        public static IServiceProvider Services { get; private set; } = null!;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ShutdownMode = ShutdownMode.OnExplicitShutdown;


            var services = new ServiceCollection();
            services.AddDbContextFactory<MyDbContext>(opt => opt.UseSqlite(DbPath.ConnectionString));
            DbPath.EnsureDirectory();

            services.AddSingleton<AuthService>();
            services.AddTransient<LoginWindowViewModel>();
            services.AddTransient<LoginWindow>();

            // 外壳：主窗口与其 VM 各一份
            services.AddSingleton<MainWinViewModel>();
            services.AddSingleton<MainWin>();
            services.AddSingleton<AppSettings>();                                 
            services.AddSingleton<MonitorDataService>();
            services.AddSingleton<IPlcClient>(sp =>
                new ModbusRtuPlcClient(sp.GetRequiredService<AppSettings>()));
            services.AddSingleton<PlcPollingService>();
            services.AddSingleton<PersistenceService>();
            services.AddSingleton<AlarmRecordService>();

            // 页面与页面 VM：先把可用的几页注册上，导航逻辑后续再实现。
            services.AddTransient<MonitorUCViewModel>();
            services.AddTransient<WorkShopDetailUCViewModel>();
            services.AddTransient<WorkShopListUCViewModel>();
            services.AddTransient<DeviceUCViewModel>();
            services.AddTransient<ReportUCViewModel>();
            services.AddTransient<SettingsUCViewModel>();
            services.AddTransient<AlarmUCViewModel>();

            Services = services.BuildServiceProvider();
            var factory = Services.GetRequiredService<IDbContextFactory<MyDbContext>>();
            using (var db = factory.CreateDbContext())
            {
                db.Database.Migrate();

            }

            var login = Services.GetRequiredService<LoginWindow>();
            if (login.ShowDialog() != true)
            {
                Shutdown();
                return;
            }


            MainWindow = Services.GetRequiredService<MainWin>();
            MainWindow.Show();

            //启动后删除30天前的记录
            _ = Task.Run(async () =>
            {
                try
                {
                    await using var db = await factory.CreateDbContextAsync();
                    var deleted = await db.readings
                        .Where(r => r.SampleTime < DateTime.Today.AddDays(-30))
                        .ExecuteDeleteAsync();
                    if (deleted > 0)
                        System.Diagnostics.Debug.WriteLine($"已清理 {deleted} 条 30 天前的采集记录");
                }
                catch (Exception ex) {
                    System.Diagnostics.Debug.WriteLine("清理历史数据失败: " + ex);
                }
            });

            ShutdownMode = ShutdownMode.OnMainWindowClose;
            Services.GetRequiredService<PlcPollingService>().Start();
            Services.GetRequiredService<PersistenceService>().Start();
            Services.GetRequiredService<AlarmRecordService>().SaveStaticAlarms();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            Services.GetRequiredService<PlcPollingService>().Stop();
            Services.GetRequiredService<PersistenceService>().Stop();
            base.OnExit(e);
        }

        





    }
}

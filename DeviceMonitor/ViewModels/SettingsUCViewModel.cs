using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DeviceMonitor1.Models;
using DeviceMonitor1.PlcClient;
using DeviceMonitor1.Services;
using MaterialDesignThemes.Wpf;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Runtime;
using System.Text;
using System.Threading.Tasks;

namespace DeviceMonitor1.ViewModels
{
    public partial class SettingsUCViewModel:ObservableObject
    {
        private readonly PlcPollingService _polling;
        private readonly AppSettings _appsettings;
        /// <summary>采集点位表：可增删行，随配置一起保存。</summary>
        public ObservableCollection<PlcPointViewModel> Points { get; } = new();
        //允许的数据类型
        private static readonly string[] AllowedDataTypes = { "UInt16", "Int16", "UInt32", "Int32", "Float32", "Bool" };
        //通讯参数
        [ObservableProperty] private string mode = "Modbus RTU";
        [ObservableProperty] private string portName = "COM3";
        [ObservableProperty] private string baudRate = "9600";
        [ObservableProperty] private string dataBits = "8";
        [ObservableProperty] private string parity = "None";
        [ObservableProperty] private string stopBits = "1";
        [ObservableProperty] private string slaveId = "1";
        [ObservableProperty] private string readTimeoutMs = "350";
        [ObservableProperty] private string pollIntervalMs = "500";
        //状态提示
        [ObservableProperty] private string statusText = "本次运行有效";
        [ObservableProperty] private bool hasError;

        public SettingsUCViewModel(AppSettings appsettings,PlcPollingService polling)
        {
            _appsettings = appsettings;
            _polling = polling;

            // 首次打开设置页时，把当前配置（含默认点位表）灌到编辑态，
            // 否则「采集点位」页签会是空表，用户以为点位丢了。
            LoadFrom(_appsettings);
        }

        [RelayCommand]
        private void Save()
        {
            if (!TryBuild(out var settings, out var error))
            {
                Fail(error);
                return;
            }

            _appsettings.Plc = settings.Plc;
            _appsettings.Points = settings.Points;

            if (_polling.IsRunning) { _polling.Stop(); _polling.Start(); }
            HasError = false;
            StatusText = "已保存到内存配置（本次运行有效，重启后恢复默认值）。";
        }

        [RelayCommand]
        private async Task TestConnection()
        {
            if (!TryBuild(out var settings, out var error))
            {
                Fail(error);
                return;
            }
            var wasRunning = _polling.IsRunning;
            _polling.Stop();
                
            try
            {
                HasError = false;
                StatusText = "正在连接并试读寄存器...";

                using var plc = new ModbusRtuPlcClient(_appsettings,settings.Plc);
                await plc.ConnectAsync();
                var regs = await plc.ReadHoldingRegisters(settings.Plc.SlaveId, 0, 2);
                await plc.DisconnectAsync();

                StatusText = $"连接成功：当前连接从站:{settings.Plc.SlaveId}寄存器 40001 = {regs[0]} (0x{regs[0]:X4})";
            }
            catch (Exception ex)
            {
                Fail($"连接失败：{ex.Message}");
            }
            finally
            {
                if (wasRunning) _polling.Start();//测试完归还串口
            }
        }

        [RelayCommand]
        private void ResetDefault()
        {
            LoadFrom(new AppSettings());
            HasError = false;
            StatusText = "已恢复默认值，尚未保存。";
        }

        [RelayCommand]
        private void AddPoint()
        {
            Points.Add(new PlcPointViewModel
            {
                Name = "新点位",
                Address = "40010",
                DataType = "UInt16",
                Unit = string.Empty
            });
        }

        [RelayCommand]
        private void DeletePoint(PlcPointViewModel? point)
        {
            if (point is null) return;
            Points.Remove(point);
            StatusText = $"已删除点位「{point.Name}」，保存后生效。";
        }

        private void Fail(string message)
        {
            HasError = true;
            StatusText = message;
        }



        private void LoadFrom(AppSettings s)
        {
            Mode = s.Plc.Mode;
            PortName = s.Plc.PortName;
            BaudRate = s.Plc.BaudRate.ToString(CultureInfo.InvariantCulture);
            DataBits = s.Plc.DataBits.ToString(CultureInfo.InvariantCulture);
            Parity = s.Plc.Parity;
            StopBits = s.Plc.StopBits.ToString(CultureInfo.InvariantCulture);
            SlaveId = s.Plc.SlaveId.ToString(CultureInfo.InvariantCulture);
            ReadTimeoutMs = s.Plc.ReadTimeoutMs.ToString(CultureInfo.InvariantCulture);
            PollIntervalMs = s.Plc.PollIntervalMs.ToString(CultureInfo.InvariantCulture);


            Points.Clear();
            foreach (var point in s.Points)
                Points.Add(new PlcPointViewModel(point));
        }




        /// <summary>把界面上的字符串解析成强类型配置，并做业务校验。</summary>
        private bool TryBuild(out AppSettings settings, out string error)
        {
            settings = new AppSettings();

            if (!TryInt(BaudRate, out var baud)) { error = "波特率必须是整数。"; return false; }
            if (baud < 1200 || baud > 115200) { error = "波特率超出范围（1200 ~ 115200）。"; return false; }

            if (!TryInt(DataBits, out var dataBitsValue)) { error = "数据位必须是整数。"; return false; }
            if (dataBitsValue < 5 || dataBitsValue > 8) { error = "数据位只能是 5 ~ 8。"; return false; }

            if (!TryInt(StopBits, out var stopBitsValue)) { error = "停止位必须是整数。"; return false; }
            if (stopBitsValue != 1 && stopBitsValue != 2) { error = "停止位只能是 1 或 2。"; return false; }

            if (!TryInt(SlaveId, out var slave)) { error = "从站地址必须是整数。"; return false; }
            if (slave < 1 || slave > 247) { error = "从站地址范围是 1 ~ 247。"; return false; }

            if (!TryInt(ReadTimeoutMs, out var readTimeout)) { error = "读取超时必须是整数（毫秒）。"; return false; }
            if (readTimeout < 50 || readTimeout > 5000) { error = "读取超时范围是 50 ~ 5000 毫秒。"; return false; }

            if (!TryInt(PollIntervalMs, out var poll)) { error = "采集周期必须是整数（毫秒）。"; return false; }
            if (poll < 100 || poll > 10000) { error = "采集周期范围是 100 ~ 10000 毫秒。"; return false; }

            // 关键约束：超时 >= 周期时，一次读失败会把整个采集节拍拖死
            if (readTimeout >= poll)
            {
                error = $"读取超时（{readTimeout}ms）必须小于采集周期（{poll}ms），否则一次读失败会把采集线程拖住。";
                return false;
            }

            if (string.IsNullOrWhiteSpace(PortName)) { error = "串口号不能为空。"; return false; }


            // ---- 点位表 ----
            var points = new List<PlcPoint>(Points.Count);
            for (var i = 0; i < Points.Count; i++)
            {
                var row = Points[i];
                var rowNo = i + 1;

                if (string.IsNullOrWhiteSpace(row.Name))
                { error = $"点位表第 {rowNo} 行：名称不能为空。"; return false; }

                if (!int.TryParse(row.Address?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var address)
                    || address < 1 || address > 99999)
                { error = $"点位表第 {rowNo} 行：地址「{row.Address}」不合法，应填 40001 这种数字。"; return false; }

                var type = row.DataType?.Trim() ?? "UInt16";
                if (!AllowedDataTypes.Any(t => string.Equals(t, type, StringComparison.OrdinalIgnoreCase)))
                { error = $"点位表第 {rowNo} 行：数据类型「{type}」不支持，可选 {string.Join(" / ", AllowedDataTypes)}。"; return false; }

                points.Add(new PlcPoint
                {
                    Name = row.Name.Trim(),
                    Address = address.ToString(CultureInfo.InvariantCulture),
                    DataType = type,
                    Unit = row.Unit?.Trim() ?? string.Empty
                });
            }

            settings.Points = points;

            settings.Plc = new PlcConnectionSettings
            {
                Mode = Mode?.Trim() ?? "Modbus RTU",
                PortName = PortName.Trim(),
                BaudRate = baud,
                DataBits = dataBitsValue,
                Parity = Parity?.Trim() ?? "None",
                StopBits = stopBitsValue,
                SlaveId = (byte)slave,
                ReadTimeoutMs = readTimeout,
                PollIntervalMs = poll
            };

            error = string.Empty;
            return true;
        }
        private static bool TryInt(string? text, out int value)
            => int.TryParse(text?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);

        private static bool TryDouble(string? text, out double value)
            => double.TryParse(text?.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }
}

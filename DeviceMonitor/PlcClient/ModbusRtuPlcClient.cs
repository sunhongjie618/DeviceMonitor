using DeviceMonitor1.Models;
using Modbus.Device;
using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceMonitor1.PlcClient
{
    public class ModbusRtuPlcClient : IPlcClient,IDisposable
    {
        private readonly SemaphoreSlim _gate = new(1, 1);   // 串口非线程安全，必须串行化
        private SerialPort? _port;
        private IModbusSerialMaster? _master;
        private readonly PlcConnectionSettings? _settings;
        private readonly AppSettings _appsettings;
        private int _disposed;


        // 当前生效的配置：测试连接用 _settings，平时每次现取 appsettings.Plc
        private PlcConnectionSettings CurrentPlc => _settings ?? _appsettings.Plc;

        public ModbusRtuPlcClient(AppSettings appsettings, PlcConnectionSettings? settings=null)
        {
            _settings = settings;
            _appsettings = appsettings;
        }

        public bool IsConnected => _port?.IsOpen == true;

        public async Task ConnectAsync(CancellationToken ct = default)
        {
            await _gate.WaitAsync(ct);
            try
            {
                ThrowIfDisposed();
                ClosePortInternal();

                var s = CurrentPlc;

                _port = new SerialPort(
                    s.PortName,
                    s.BaudRate,
                    ParseParity(s.Parity),
                    s.DataBits,
                    ParseStopBits(s.StopBits)

                    )
                {
                    ReadTimeout = s.ReadTimeoutMs,
                    WriteTimeout = s.ReadTimeoutMs,
                    WriteBufferSize = 4096
                };
                _port.Open();

                _master = ModbusSerialMaster.CreateRtu(_port);
                _master.Transport.ReadTimeout = s.ReadTimeoutMs;
                _master.Transport.Retries = 1;
                _master.Transport.WaitToRetryMilliseconds = 50;
            }
            finally
            {
                _gate.Release();
            }

        }

        public async Task DisconnectAsync()
        {
            await _gate.WaitAsync();
            try
            {
                ClosePortInternal();
            }
            finally
            {
                _gate.Release();
            }
        }

        public async Task<ushort[]> ReadHoldingRegisters(byte slaveId, ushort start, ushort length, CancellationToken ct = default)
        {
            await _gate.WaitAsync(ct);
            try
            {
                ThrowIfDisposed();
                var master = _master;
                if(master is null || !IsConnected)
                    throw new InvalidOperationException("PLC 未连接");
                return master.ReadHoldingRegisters(slaveId, start, length);
            }
            finally
            {
                _gate.Release();
            }
        }
        //死亡开关，一旦Dispose过的再调用，就报错
        private void ThrowIfDisposed()
        {
            if (Volatile.Read(ref _disposed) != 0)
                throw new ObjectDisposedException(nameof(ModbusRtuPlcClient));
        }


        private static Parity ParseParity(string? text) => (text ?? string.Empty).Trim().ToUpperInvariant() switch
        {
            "EVEN" or "E" => Parity.Even,
            "ODD" or "O" => Parity.Odd,
            "MARK" or "M" => Parity.Mark,
            "SPACE" or "S" => Parity.Space,
            _ => Parity.None
        };
        private static StopBits ParseStopBits(int bits) => bits switch
        {
            1 => StopBits.One,
            2 => StopBits.Two,
            _ => StopBits.None
        };

        private void ClosePortInternal()
        {
            var master = _master;
            _master = null;
            if (master is not null)
            {
                master.Dispose();
            }

            var port = _port;
            _port = null;
            CloseDispose(port);
        }

        private static void CloseDispose(SerialPort? port)
        {
            if (port is null) return;
            try { if (port.IsOpen) port.Close(); } catch { }
            try { port.Dispose(); } catch { }
        }

        public void Dispose()
        {
            // 防重入：只允许关一次
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
                return;

            _gate.Wait();   // 等正在进行的读写完成（读超时 350ms，不会无限等）
            try { ClosePortInternal(); }
            finally { _gate.Release(); }

            _gate.Dispose();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceMonitor1.Models
{
    public class PlcConnectionSettings
    {
        public string Mode { get; set; } = "Modbus RTU";
        public string PortName { get; set; } = "COM3";
        public int BaudRate { get; set; } = 9600;
        public int DataBits { get; set; } = 8;
        public string Parity { get; set; } = "None";
        public int StopBits { get; set; } = 1;
        public byte SlaveId { get; set; } = 1;
        public int ReadTimeoutMs { get; set; } = 350;
        public int PollIntervalMs { get; set; } = 500;
    }
}

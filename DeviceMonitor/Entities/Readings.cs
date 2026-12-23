using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceMonitor1.Entities
{
    public class Readings
    {
        public long Id { get; set; }
        public string PointName { get; set; } = string.Empty;   // 对应 PlcPoint.Name，如 "车间温度"
        public double Value { get; set; }                       // 解码后的物理量
        public DateTime SampleTime { get; set; }                //采样时间
    }
}

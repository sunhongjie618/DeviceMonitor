using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceMonitor1.Models
{
    //采集点位
    public class PlcPoint
    {
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string DataType { get; set; } = "UInt16";
        public string Unit { get; set; } = string.Empty;

        //判断是大端在前还是小端在前
        public bool WordSwap { get; set; }

        //换算系数：物理量 = 原始值 × Scale（默认 1）作用:由于Modbus寄存器里存数据小数不精确，一般存放整数，拿到后乘与换算系数拿到小数
        public double Scale { get; set; } = 1;
    }
}

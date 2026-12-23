using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceMonitor1.Models
{
    //缺岗数据模型
    public class StaffOutModel
    {
        public string StaffName { get; set; } = string.Empty;
        public string Position { get; set; } = string.Empty;
        public int OutWorkCount { get; set; }
        public int ShowWidth { get
            {
                return OutWorkCount * 45 / 100;
            } }
    }
}

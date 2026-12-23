using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceMonitor1.Models
{
    //报警记录数据模型
    public class AlarmModel
    {
        //编号
        public string Num { get; set; }
        //报警信息
        public string Msg { get; set; }
        //报警时间
        public string Time { get; set; }

        //报警时长 单位:秒
        public int Duration { get; set; }
    }
}

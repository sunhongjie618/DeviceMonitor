using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceMonitor1.Entities
{
    public class AlarmRecord
    {
        public long Id { get; set; }
        public string AlarmMessage { get; set; } = string.Empty;
        public string Num { get; set; }//编号
        public DateTime StartAt { get; set; }//报警开始时间
        public DateTime? EndAt { get; set; }//EndAt = StartAt + Duration
        public bool IsAcked { get; set; }//是否已确认


    }
}

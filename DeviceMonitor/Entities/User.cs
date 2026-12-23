using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceMonitor1.Entities
{
    public class User
    {
        public long UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string UserPassword { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public DateTime RegisterTime { get; set; }
        public bool IsDeleted { get; set; }
    }
}

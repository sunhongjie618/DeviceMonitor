using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceMonitor1.Models
{
    //机台数据模型
    public partial class MachineModel:ObservableObject
    {
        public string MachineName { get; set; }
        public string Status { get; set; }
        public int PlanCount { get; set; }
        public int FinishedCount { get; set; }
        public string OrderNo { get; set; }

        public double Percent { get {
                return FinishedCount*100.0 / PlanCount;
            } 
        }
    }
}

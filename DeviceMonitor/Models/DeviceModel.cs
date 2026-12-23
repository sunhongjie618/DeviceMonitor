using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceMonitor1.Models
{
    //设备数据模型
    public partial class DeviceModel:ObservableObject
    {
        //设备监控项名称
        [ObservableProperty]
        private string deviceItem=string.Empty;
        //值 
        [ObservableProperty]
        private double value;
    }
}

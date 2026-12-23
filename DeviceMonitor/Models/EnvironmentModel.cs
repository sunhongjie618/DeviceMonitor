using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceMonitor1.Models
{
    //环境信息
    public partial class EnvironmentModel:ObservableObject
    {
        //环境项名称
        public string EnItemName { get; set; }

        //环境项的值
        [ObservableProperty]
        private double enItemValue;
    }
}

using CommunityToolkit.Mvvm.ComponentModel;
using DeviceMonitor1.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace DeviceMonitor1.ViewModels
{
    //点位表的一行
    public partial class PlcPointViewModel:ObservableObject
    {
        [ObservableProperty] private string name = string.Empty;
        [ObservableProperty] private string address = string.Empty;
        [ObservableProperty] private string dataType = "UInt16";
        [ObservableProperty] private string unit = string.Empty;

        public PlcPointViewModel() { }

        public PlcPointViewModel(PlcPoint point)
        {
            Name = point.Name;
            Address = point.Address;
            DataType = point.DataType;
            Unit = point.Unit;
        }

        public PlcPoint ToModel() => new()
        {
            Name = Name?.Trim() ?? string.Empty,
            Address = Address?.Trim() ?? string.Empty,
            DataType = DataType?.Trim() ?? "UInt16",
            Unit = Unit?.Trim() ?? string.Empty
        };
    }
}

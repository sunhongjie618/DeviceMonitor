using DeviceMonitor1.Models;
using DeviceMonitor1.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceMonitor1.ViewModels
{
    public class WorkShopListUCViewModel
    {
        public WorkShopListUCViewModel(MonitorDataService data)
        {
            WorkShops = data.WorkShopList;
        }

        public List<WorkShopModel> WorkShops { get; }
    }
}

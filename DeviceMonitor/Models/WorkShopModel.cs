using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.Generic;

namespace DeviceMonitor1.Models
{
    public partial class WorkShopModel : ObservableObject
    {
        // 车间名称（生成的属性叫 WorkShopName）
        [ObservableProperty]
        private string workShopName = string.Empty;

        // 机台名前缀：贴片机 / 封装机 / 焊接机 / 测试机
        [ObservableProperty]
        private string machinePrefix = "机台";

        private int _seq;   // 机台编号自增，保证名字不重复

        // 该车间下的机台集合（车间详情页用）
        public List<MachineModel> MachineList { get; } = new();

        public int WorkingCount => MachineList.Count(m => m.Status == "作业中");
        public int WaitCount => MachineList.Count(m => m.Status == "等待");
        public int WrongCount => MachineList.Count(m => m.Status == "故障");
        public int StopCount => MachineList.Count(m => m.Status == "停机");
        public int TotalCount => MachineList.Count;

        // 用 PLC 给的四个车间计数，把机台明细「对齐」到目标数量。
        //多了就删、少了就补，不清空重建。返回是否发生了变化。
        public bool SyncFromCounts(int working, int wait, int wrong, int stop)
        {
            bool changed = Align("作业中", working);
            changed |= Align("等待", wait);
            changed |= Align("故障", wrong);
            changed |= Align("停机", stop);

            if (changed) RaiseCounts();
            return changed;
        }

        private bool Align(string status, int target)
        {
            int current = MachineList.Count(m => m.Status == status);
            if (current == target) return false;

            if (current > target)
            {
                // 多了：从后往前删
                for (int i = MachineList.Count - 1; i >= 0 && current > target; i--)
                {
                    if (MachineList[i].Status != status) continue;
                    MachineList.RemoveAt(i);
                    current--;
                }
            }
            else
            {
                // 少了：按状态补新机台
                var random = new Random(StableSeed(WorkShopName + status));
                while (current < target)
                {
                    int plan = random.Next(60, 120);
                    int finished = status switch
                    {
                        "作业中" => random.Next(plan / 2, plan + 1),
                        "等待" => random.Next(0, plan / 3 + 1),
                        "故障" => random.Next(0, plan / 4 + 1),
                        _ => 0
                    };

                    MachineList.Add(new MachineModel
                    {
                        MachineName = $"{MachinePrefix}-{++_seq}",
                        Status = status,
                        PlanCount = plan,
                        FinishedCount = finished,
                        OrderNo = $"#2022{random.Next(100000000, 999999999)}"
                    });
                    current++;
                }
            }
            return true;
        }
        //哈希种子
        private static int StableSeed(string text)
        {
            int hash = 17;
            foreach (char c in text) hash = hash * 31 + c;
            return hash & 0x7FFFFFFF;
        }

        private void RaiseCounts()
        {
            OnPropertyChanged(nameof(WorkingCount));
            OnPropertyChanged(nameof(WaitCount));
            OnPropertyChanged(nameof(WrongCount));
            OnPropertyChanged(nameof(StopCount));
            OnPropertyChanged(nameof(TotalCount));
        }
    }
}

using DeviceMonitor1.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceMonitor1.Services
{
    //暂时只存写好的死数据,后续从Modbus slave从站采集环境阈值等数据时，采用轮询采集
    public class AlarmRecordService
    {
        private readonly MonitorDataService _monitorData;
        private readonly IDbContextFactory<MyDbContext> _factory;

        public AlarmRecordService(MonitorDataService monitorData, IDbContextFactory<MyDbContext> factory)
        {
            _monitorData = monitorData;
            _factory = factory;
        }

        // 把写死的报警记录补存到数据库。重复调用不会重复插入。
        public void SaveStaticAlarms()
        {
            using var db = _factory.CreateDbContext();

            // 数据库里已经有的报警编号
            var existed = db.alarmRecords
                .Select(a => a.Num)
                .ToHashSet();

            foreach (var item in _monitorData.AlarmList)
            {
                // 编号为空或已经入库过：跳过
                if (string.IsNullOrWhiteSpace(item.Num) || existed.Contains(item.Num))
                {
                    continue;
                }

                //暂时只存死数据，需要转一下
                // Time 是字符串（"2024-02-04 18:34:56"），解析成 DateTime
                if (!DateTime.TryParseExact(item.Time, "yyyy-MM-dd HH:mm:ss",
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
                {
                    continue;
                }

                db.alarmRecords.Add(new AlarmRecord
                {
                    Num = item.Num,
                    AlarmMessage = item.Msg,
                    StartAt = start,
                    EndAt = start.AddSeconds(item.Duration),
                    IsAcked = false
                });
            }

            db.SaveChanges();
        }

    }
}

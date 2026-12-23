using DeviceMonitor1.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceMonitor1.EntityConfigs
{
    public class AlarmRecordConfig : IEntityTypeConfiguration<AlarmRecord>
    {
        public void Configure(EntityTypeBuilder<AlarmRecord> builder)
        {
            builder.ToTable("T_Alarms");
            builder.HasKey(a => a.Id);
            builder.Property(a => a.AlarmMessage)
                   .IsRequired()
                   .HasMaxLength(200);
            builder.Property(a => a.Num).HasMaxLength(20).IsRequired();
            builder.Property(a => a.StartAt).IsRequired();
            builder.Property(a => a.IsAcked).IsRequired();
            builder.HasIndex(a => a.StartAt);   // 按时间倒序查列表 / 按时间段过滤
            builder.HasIndex(a => a.IsAcked);   // 筛"未确认"
        }
    }
}

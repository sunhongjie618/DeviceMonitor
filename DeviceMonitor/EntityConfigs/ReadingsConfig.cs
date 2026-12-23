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
    public class ReadingsConfig : IEntityTypeConfiguration<Readings>
    {
        public void Configure(EntityTypeBuilder<Readings> builder)
        {
            builder.ToTable("T_Readings");
            builder.HasKey(r => r.Id);
            builder.Property(r => r.PointName).IsRequired().HasMaxLength(50);
            builder.HasIndex(r => r.SampleTime);                       
            builder.HasIndex(r => new { r.PointName, r.SampleTime });  
        }
    }
}

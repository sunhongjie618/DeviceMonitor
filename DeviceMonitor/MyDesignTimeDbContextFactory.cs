using DeviceMonitor1.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceMonitor1
{
    public  class MyDesignTimeDbContextFactory : IDesignTimeDbContextFactory<MyDbContext>
    {
        public MyDbContext CreateDbContext(string[] args)
        {
            DbPath.EnsureDirectory();      

            var builder = new DbContextOptionsBuilder<MyDbContext>();
            builder.UseSqlite(DbPath.ConnectionString);
            return new MyDbContext(builder.Options);
        }
    }
}

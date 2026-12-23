using DeviceMonitor1.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceMonitor1.Services
{
    public class AuthService
    {
        private readonly IDbContextFactory<MyDbContext> _factory;

        public AuthService(IDbContextFactory<MyDbContext> factory)
        {
            _factory = factory;
        }
        public async Task<User?> LoginAsync(string userName,string password)
        {
            await using var db = await _factory.CreateDbContextAsync();

            var user = await db.users.AsNoTracking().FirstOrDefaultAsync(u => u.UserName == userName&&u.IsDeleted==false);
            if (user==null)
            {
                return null;
            }
            return user.UserPassword == password ? user : null;
        }
        public async Task<(bool Success,string Message)> RegisterAsync(string UserName,string? email,string Password)
        {
            await using var db = await _factory.CreateDbContextAsync();
            bool isexist = await db.users.IgnoreQueryFilters().AsNoTracking().AnyAsync(u => u.UserName == UserName);
            if (isexist) return (false, "该账号已存在!");
            db.users.Add(new User
            {
                UserName = UserName,
                UserPassword = Password,
                UserEmail = email ?? string.Empty,
                RegisterTime = DateTime.UtcNow,
                IsDeleted=false
            });

            await db.SaveChangesAsync();
            return (true, "注册成功");
        }
        
    }
}

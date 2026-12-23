using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceMonitor1.Services
{
    internal static class DbPath
    {
        public static string DataDirectory { get; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DeviceMonitor1", "data");

        public static string FilePath { get; } = Path.Combine(DataDirectory, "deivce.db");

        public static string ConnectionString =>
            $"Data Source={FilePath};Default Timeout=30;Foreign Keys=True";

        public static void EnsureDirectory() => Directory.CreateDirectory(DataDirectory);
    }
}

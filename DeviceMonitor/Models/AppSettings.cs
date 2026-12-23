using System.Collections.Generic;

namespace DeviceMonitor1.Models
{
    public class AppSettings
    {
        public PlcConnectionSettings Plc { get; set; } = new();

        /// <summary>
        /// 采集点位表。地址写 40001 这类 1 基展示地址（和手册一致），
        /// 解析层再换算成 0 基偏移；相邻点位会合并成一次读请求。
        /// 初始值统一由 <see cref="PointDefaults.Create"/> 提供，别在这里再抄一份。
        /// </summary>
        public List<PlcPoint> Points { get; set; } = PointDefaults.Create();
    }
}

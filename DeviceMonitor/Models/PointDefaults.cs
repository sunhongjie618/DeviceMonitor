using System.Collections.Generic;

namespace DeviceMonitor1.Models
{
    /// <summary>
    /// 采集点位的出厂默认表。
    /// 什么时候用它：
    ///   1) 新建配置（AppSettings.Points 的初始值）；
    ///   2) 设置页「恢复默认」；
    ///   3) 配置文件损坏/为空，回退到默认值。
    /// 地址一律写 40001 这类 **1 基展示地址**（和现场手册一致），
    /// 由 PlcValue.TryParseHoldingAddress 负责换成 0 基偏移。
    /// </summary>
    public static class PointDefaults
    {
        /// <summary>
        /// 默认 32 个点位，覆盖大屏全部指标：
        ///   40001~40020  环境 7 项 + 设备 9 项（共 16）
        ///   40021~40036  四个车间 × 作业/等待/故障/停机（共 16）
        /// 从站寄存器数量（Quantity）至少要 36 个，否则尾部点位会越界。
        /// </summary>
        public static List<PlcPoint> Create()
        {
            return new List<PlcPoint>
            {
                // ===== 环境面板（大屏左上） =====
                new PlcPoint { Name = "车间温度", Address = "40001", DataType = "Float32", Unit = "℃" },
                new PlcPoint { Name = "车间湿度", Address = "40003", DataType = "Float32", Unit = "%" },
                new PlcPoint { Name = "光照", Address = "40005", DataType = "UInt16", Unit = "Lux" },
                new PlcPoint { Name = "噪音", Address = "40006", DataType = "UInt16", Unit = "db" },
                new PlcPoint { Name = "PM2.5", Address = "40007", DataType = "UInt16", Unit = "µg/m³" },
                new PlcPoint { Name = "硫化氢", Address = "40008", DataType = "UInt16", Unit = "PPM" },
                new PlcPoint { Name = "氮气", Address = "40009", DataType = "UInt16", Unit = "PPM" },

                // ===== 设备面板（大屏右上） =====
                new PlcPoint { Name = "当日产量", Address = "40010", DataType = "UInt32", Unit = "件" },
                new PlcPoint { Name = "电能", Address = "40012", DataType = "Float32", Unit = "Kw.h" },
                new PlcPoint { Name = "电压", Address = "40014", DataType = "UInt16", Unit = "V" },
                new PlcPoint { Name = "电流", Address = "40015", DataType = "UInt16", Unit = "A" },
                new PlcPoint { Name = "压差", Address = "40016", DataType = "Int16", Unit = "kpa" },
                new PlcPoint { Name = "设备温度", Address = "40017", DataType = "Int16", Unit = "℃" },
                // 振动、气压现场多是「整数放大 10 倍」，用 Scale 换算成小数
                new PlcPoint { Name = "振动", Address = "40018", DataType = "UInt16", Unit = "mm/s", Scale = 0.1 },
                new PlcPoint { Name = "转速", Address = "40019", DataType = "UInt16", Unit = "r/min" },
                new PlcPoint { Name = "气压", Address = "40020", DataType = "Int16", Unit = "kpa", Scale = 0.1 }

                // ===== 车间汇总（大屏底部四张卡）
                // 车间统计与机台明细统一用本地数据；从从站读会与明细不一致（统计 0 / 明细 44）。
                //new PlcPoint { Name = "贴片车间作业", Address = "40021", DataType = "UInt16", Unit = "台" },
                //new PlcPoint { Name = "贴片车间等待", Address = "40022", DataType = "UInt16", Unit = "台" },
                //new PlcPoint { Name = "贴片车间故障", Address = "40023", DataType = "UInt16", Unit = "台" },
                //new PlcPoint { Name = "贴片车间停机", Address = "40024", DataType = "UInt16", Unit = "台" },
                //new PlcPoint { Name = "封装车间作业", Address = "40025", DataType = "UInt16", Unit = "台" },
                //new PlcPoint { Name = "封装车间等待", Address = "40026", DataType = "UInt16", Unit = "台" },
                //new PlcPoint { Name = "封装车间故障", Address = "40027", DataType = "UInt16", Unit = "台" },
                //new PlcPoint { Name = "封装车间停机", Address = "40028", DataType = "UInt16", Unit = "台" },
                //new PlcPoint { Name = "焊接车间作业", Address = "40029", DataType = "UInt16", Unit = "台" },
                //new PlcPoint { Name = "焊接车间等待", Address = "40030", DataType = "UInt16", Unit = "台" },
                //new PlcPoint { Name = "焊接车间故障", Address = "40031", DataType = "UInt16", Unit = "台" },
                //new PlcPoint { Name = "焊接车间停机", Address = "40032", DataType = "UInt16", Unit = "台" },
                //new PlcPoint { Name = "测试车间作业", Address = "40033", DataType = "UInt16", Unit = "台" },
                //new PlcPoint { Name = "测试车间等待", Address = "40034", DataType = "UInt16", Unit = "台" },
                //new PlcPoint { Name = "测试车间故障", Address = "40035", DataType = "UInt16", Unit = "台" },
                //new PlcPoint { Name = "测试车间停机", Address = "40036", DataType = "UInt16", Unit = "台" }
            };
        }
    }
}

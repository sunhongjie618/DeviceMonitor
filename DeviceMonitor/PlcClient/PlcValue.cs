using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceMonitor1.PlcClient
{
    public enum PlcDataType
    {
        UInt16,
        Int16,
        UInt32,
        Int32,
        Float32
    }

    //根据点位表解码
    public class PlcValue
    {
        //根据前端ui添加的点位信息精选转换
        public static PlcDataType ParseType(string? text) => (text ?? "UInt16").Trim().ToUpperInvariant() switch
        {
            "INT16" => PlcDataType.Int16,
            "UINT32" => PlcDataType.UInt32,
            "INT32" => PlcDataType.Int32,
            "FLOAT32" or "FLOAT" or "SINGLE" => PlcDataType.Float32,
            _ => PlcDataType.UInt16
        };

        //判断该类型占几个16位的寄存器
        public static int RegisterCount(string? dataType) => ParseType(dataType) switch
        {
            PlcDataType.UInt16 or PlcDataType.Int16 => 1,
            _ => 2
        };

        public static double Decode(ushort[] regs, int offset, string? dataType, bool wordSwap = false, double scale = 1)
        {
            var type = ParseType(dataType);
            double raw = type switch
            {
                PlcDataType.Int16 => unchecked((short)regs[offset]),
                PlcDataType.UInt32 => ToUInt32(regs, offset, wordSwap),
                PlcDataType.Int32 => unchecked((int)ToUInt32(regs, offset, wordSwap)),
                PlcDataType.Float32 => ToFloat32(regs, offset, wordSwap),
                _ => regs[offset]
            };
            return raw * scale;
        }

        public static uint ToUInt32(ushort[] regs, int offset, bool wordSwap)
        {
            ushort hi = regs[offset], lo = regs[offset + 1];
            if (wordSwap) (hi, lo) = (lo, hi);
            return ((uint)hi << 16) | lo;
        }



        public static float ToFloat32(ushort[] regs, int offset, bool wordSwap)
        {
            Span<byte> b = stackalloc byte[4];
            ushort hi = regs[offset], lo = regs[offset + 1];
            if (wordSwap) (hi, lo) = (lo, hi);
            BinaryPrimitives.WriteUInt16BigEndian(b,hi);
            BinaryPrimitives.WriteUInt16BigEndian(b[2..], lo);
            return BinaryPrimitives.ReadSingleBigEndian(b);
        }

        //偏移
        public static bool TryParseHoldingAddress(string? text, out ushort offset)
        {
            offset = 0;
            if (!int.TryParse((text ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var addr)
                || addr < 0)
                return false;

            offset = (ushort)(addr >= 40001 ? addr - 40001 : addr);
            return true;
        }
    }
}

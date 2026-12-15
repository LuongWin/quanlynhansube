using System;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace HRM.Application.DungChung.TepTin
{
    public static class NenDuLieuHelper
    {
        public static byte[]? NenChuoi(string? vanBan)
        {
            if (string.IsNullOrEmpty(vanBan)) return null;

            var bytes = Encoding.UTF8.GetBytes(vanBan);
            using var outputStream = new MemoryStream();
            using (var gzipStream = new GZipStream(outputStream, CompressionLevel.Optimal, leaveOpen: true))
            {
                gzipStream.Write(bytes, 0, bytes.Length);
            }

            return outputStream.ToArray();
        }

        public static string? GiaiNenChuoi(byte[]? duLieuNen)
        {
            if (duLieuNen == null || duLieuNen.Length == 0) return null;

            try
            {
                using var inputStream = new MemoryStream(duLieuNen);
                using var gzipStream = new GZipStream(inputStream, CompressionMode.Decompress);
                using var reader = new StreamReader(gzipStream, Encoding.UTF8);
                return reader.ReadToEnd();
            }
            catch
            {
                return Encoding.UTF8.GetString(duLieuNen);
            }
        }
    }
}

namespace HRM.Application.Helpers
{
    public static class NenDuLieuHelper
    {
        public static byte[]? NenChuoi(string? vanBan) => HRM.Application.DungChung.TepTin.NenDuLieuHelper.NenChuoi(vanBan);
        public static string? GiaiNenChuoi(byte[]? duLieuNen) => HRM.Application.DungChung.TepTin.NenDuLieuHelper.GiaiNenChuoi(duLieuNen);
    }
}


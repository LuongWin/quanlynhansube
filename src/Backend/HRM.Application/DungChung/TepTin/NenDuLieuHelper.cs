using System;
using System.IO;
using System.IO.Compression;
using System.Text;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn NenDuLieuHelper trong hệ thống HRM.
/// </summary>
namespace HRM.Application.DungChung.TepTin
{
    /// <summary>
    /// Tiện ích nén và giải nén chuỗi ký tự sử dụng thuật toán GZip nhằm tối ưu dung lượng lưu trữ CSDL
    /// </summary>
    public static class NenDuLieuHelper
    {
        /// <summary>
        /// Nén chuỗi văn bản thành mảng byte nhị phân (giảm 70% - 85% dung lượng)
        /// </summary>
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

        /// <summary>
        /// Giải nén mảng byte nhị phân trở lại chuỗi văn bản UTF-8 ban đầu
        /// </summary>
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

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn NenDuLieuHelper trong hệ thống HRM.
/// </summary>
namespace HRM.Application.Helpers
{
    public static class NenDuLieuHelper
    {
        public static byte[]? NenChuoi(string? vanBan) => HRM.Application.DungChung.TepTin.NenDuLieuHelper.NenChuoi(vanBan);
        public static string? GiaiNenChuoi(byte[]? duLieuNen) => HRM.Application.DungChung.TepTin.NenDuLieuHelper.GiaiNenChuoi(duLieuNen);
    }
}


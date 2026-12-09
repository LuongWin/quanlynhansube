using System;
using System.IO;
using System.Linq;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn KiemTraTepTinHelper trong hệ thống HRM.
/// </summary>
namespace HRM.Application.DungChung.TepTin
{
    /// <summary>
    /// Tiện ích kiểm tra định dạng và tính hợp lệ của tệp tin đính kèm và hình ảnh
    /// </summary>
    public static class KiemTraTepTinHelper
    {
        private const int DungLuongAnhToiDaBytes = 5 * 1024 * 1024; // 5MB
        private const int DungLuongTepToiDaBytes = 25 * 1024 * 1024; // 25MB

        /// <summary>
        /// Kiểm tra tính hợp lệ của hình ảnh upload
        /// </summary>
        public static bool LaAnhHopLe(Stream streamTep, string tenTep, long dungLuongTep, out string thongBaoLoi)
        {
            thongBaoLoi = string.Empty;

            if (streamTep == null || dungLuongTep == 0)
            {
                thongBaoLoi = "Vui lòng chọn tệp để upload.";
                return false;
            }

            if (dungLuongTep > DungLuongAnhToiDaBytes)
            {
                thongBaoLoi = "Kích thước tệp không được vượt quá 5MB.";
                return false;
            }

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var extension = Path.GetExtension(tenTep).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
            {
                thongBaoLoi = "Chỉ cho phép upload tệp ảnh (.jpg, .jpeg, .png, .webp).";
                return false;
            }

            if (!CoMagicBytesHopLe(streamTep))
            {
                thongBaoLoi = "Định dạng tệp không hợp lệ hoặc tệp bị hỏng (Magic Bytes không khớp). Nội dung không phải là ảnh thực sự.";
                return false;
            }

            return true;
        }

        /// <summary>
        /// Kiểm tra tính hợp lệ của tệp tài liệu đính kèm (PDF, Word, Excel, ZIP)
        /// </summary>
        public static bool LaTepDinhKemHopLe(Stream streamTep, string tenTep, long dungLuongTep, out string thongBaoLoi)
        {
            thongBaoLoi = string.Empty;

            if (streamTep == null || dungLuongTep == 0)
            {
                thongBaoLoi = "Vui lòng chọn tệp đính kèm.";
                return false;
            }

            if (dungLuongTep > DungLuongTepToiDaBytes)
            {
                thongBaoLoi = "Kích thước tệp đính kèm không được vượt quá 25MB.";
                return false;
            }

            var extension = Path.GetExtension(tenTep).ToLowerInvariant();
            var blockedExtensions = new[] { ".exe", ".dll", ".bat", ".cmd", ".ps1", ".vbs", ".js", ".sh" };
            if (blockedExtensions.Contains(extension))
            {
                thongBaoLoi = "Không cho phép tải lên tệp thực thi hoặc script nguy hiểm.";
                return false;
            }

            return true;
        }

        /// <summary>
        /// Hàm tiện ích nội bộ: CoMagicBytesHopLe
        /// </summary>
        private static bool CoMagicBytesHopLe(Stream stream)
        {
            if (stream == null || stream.Length < 12) return false;

            var originalPosition = stream.CanSeek ? stream.Position : 0;
            if (stream.CanSeek) stream.Position = 0;

            var buffer = new byte[12];
            var bytesRead = stream.Read(buffer, 0, buffer.Length);
            
            if (stream.CanSeek) stream.Position = originalPosition;

            if (bytesRead < 12) return false;

            var jpg = new byte[] { 0xFF, 0xD8, 0xFF };
            var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            var riff = new byte[] { 0x52, 0x49, 0x46, 0x46 };
            var webp = new byte[] { 0x57, 0x45, 0x42, 0x50 };

            if (buffer.Take(3).SequenceEqual(jpg)) return true;
            if (buffer.Take(8).SequenceEqual(png)) return true;
            if (buffer.Take(4).SequenceEqual(riff) && buffer.Skip(8).Take(4).SequenceEqual(webp)) return true;

            return false;
        }

        public static bool LaDuongDanAnToan(string duongDan)
        {
            if (string.IsNullOrWhiteSpace(duongDan)) return false;
            if (duongDan.Contains("..") || duongDan.Contains(":") || duongDan.StartsWith("/") || duongDan.StartsWith("\\"))
            {
                return false;
            }
            return true;
        }
    }
}

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn KiemTraTepTinHelper trong hệ thống HRM.
/// </summary>
namespace HRM.Application.Helpers
{
    /// <summary>
    /// Alias tương thích ngược cho ImageValidationHelper
    /// </summary>
    public static class ImageValidationHelper
    {
        public static bool IsValidImage(Stream fileStream, string fileName, long fileLength, out string errorMessage)
            => HRM.Application.DungChung.TepTin.KiemTraTepTinHelper.LaAnhHopLe(fileStream, fileName, fileLength, out errorMessage);

        public static bool IsSafePath(string filePath)
            => HRM.Application.DungChung.TepTin.KiemTraTepTinHelper.LaDuongDanAnToan(filePath);
    }
}


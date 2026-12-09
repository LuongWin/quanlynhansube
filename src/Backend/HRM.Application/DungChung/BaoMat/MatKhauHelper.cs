using System;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn MatKhauHelper trong hệ thống HRM.
/// </summary>
namespace HRM.Application.DungChung.BaoMat
{
    /// <summary>
    /// Tiện ích băm và xác thực mật khẩu sử dụng BCrypt
    /// </summary>
    public static class MatKhauHelper
    {
        public static string BamMatKhau(string matKhau)
        {
            return BCrypt.Net.BCrypt.HashPassword(matKhau);
        }

        public static bool XacThucMatKhau(string matKhau, string matKhauHash)
        {
            return BCrypt.Net.BCrypt.Verify(matKhau, matKhauHash);
        }

        public static void KiemTraDoPhucTap(string? matKhau)
        {
            if (string.IsNullOrWhiteSpace(matKhau) || matKhau.Length < 6)
            {
                throw new ArgumentException("Mật khẩu phải có độ dài tối thiểu 6 ký tự.");
            }
        }
    }
}

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn MatKhauHelper trong hệ thống HRM.
/// </summary>
namespace HRM.Application.Helpers
{
    public static class PasswordHelper
    {
        public static string HashPassword(string password) => HRM.Application.DungChung.BaoMat.MatKhauHelper.BamMatKhau(password);
        public static bool VerifyPassword(string password, string passwordHash) => HRM.Application.DungChung.BaoMat.MatKhauHelper.XacThucMatKhau(password, passwordHash);
        public static void KiemTraDoPhucTap(string? password) => HRM.Application.DungChung.BaoMat.MatKhauHelper.KiemTraDoPhucTap(password);
    }
}


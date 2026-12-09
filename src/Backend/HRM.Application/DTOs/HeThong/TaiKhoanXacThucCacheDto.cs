using System;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn TaiKhoanXacThucCacheDto trong hệ thống HRM.
/// </summary>
namespace HRM.Application.DTOs.HeThong
{
    /// <summary>
    /// DTO lưu thông tin tài khoản trên Redis Cache phục vụ xác thực đăng nhập tốc độ cao (0.2ms)
    /// Giúp chịu tải hàng ngàn lượt đăng nhập đồng thời mà không nghẽn SQL Server.
    /// </summary>
    public class TaiKhoanXacThucCacheDto
    {
        public Guid TaiKhoanId { get; set; }
        public string TenDangNhap { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string MatKhauHash { get; set; } = string.Empty;
        public bool TrangThai { get; set; }
        public int SoLanDangNhapSai { get; set; }
        public DateTime? ThoiGianKhoa { get; set; }
        public string? NhanVienId { get; set; }
        public string? HoTen { get; set; }
        public string? PhongBanId { get; set; }
        public string? TenPhongBan { get; set; }
        public string RoleStr { get; set; } = string.Empty;
    }
}


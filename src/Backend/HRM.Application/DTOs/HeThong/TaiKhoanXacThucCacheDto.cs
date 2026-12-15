using System;

namespace HRM.Application.DTOs.HeThong
{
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


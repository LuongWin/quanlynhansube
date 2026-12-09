using System;
using System.Collections.Generic;

/// <summary>
/// Nhiệm vụ: Định nghĩa thực thể CSDL (Entity) cho TaiKhoan.
/// </summary>
namespace HRM.Domain.Entities
{
    public class TaiKhoan : ThucTheCoSo
    {
        public string TenDangNhap { get; set; } = string.Empty;
        public string MatKhauHash { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool TrangThai { get; set; } = true;
        public bool LaDangNhapLanDau { get; set; } = true;
        public int SoLanDangNhapSai { get; set; } = 0;
        public DateTime? ThoiGianKhoa { get; set; }
        public string? OtpMaHoa { get; set; }
        public DateTime? OtpHetHan { get; set; }
        
        public ICollection<TaiKhoan_VaiTro> TaiKhoan_VaiTros { get; set; } = new List<TaiKhoan_VaiTro>();
        public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
        public NhanVien? NhanVien { get; set; }
    }
}


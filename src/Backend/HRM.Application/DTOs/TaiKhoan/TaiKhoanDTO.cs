using HRM.Domain.Enums;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System;

/// <summary>
/// NHIỆM VỤ FILE: Chứa toàn bộ các DTO phục vụ phân hệ Quản trị Tài Khoản & Phân Quyền.
/// Bao gồm: DTO tạo tài khoản mới, gán vai trò quyền hạn (Roles), khóa/mở khóa tài khoản.
/// </summary>
namespace HRM.Application.DTOs.TaiKhoan
{
/// <summary>
    /// DTO cho danh sách tài khoản (liệt kê)
    /// </summary>
    public class DanhSachTaiKhoanResponse
    {
        public Guid Id { get; set; }
        public string TenDangNhap { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool TrangThai { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }
        
        public List<string> VaiTros { get; set; } = new List<string>();
        
        // Thông tin nhân viên
        public string? MaNhanVien { get; set; }
        public string? TenNhanVien { get; set; }
    }

/// <summary>
    /// DTO cho yêu cầu đổi mật khẩu
    /// </summary>
    public class DoiMatKhauRequest
    {
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu cũ")]
        public string MatKhauCu { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu mới phải dài ít nhất 6 ký tự")]
        public string MatKhauMoi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu mới")]
        [Compare("MatKhauMoi", ErrorMessage = "Xác nhận mật khẩu không khớp")]
        public string XacNhanMatKhau { get; set; } = string.Empty;
    }

/// <summary>
    /// DTO trả về sau khi đổi mật khẩu thành công
    /// </summary>
    public class DoiMatKhauResponse
    {
        public Guid TaiKhoanId { get; set; }
        public bool ThanhCong { get; set; }
        public string TenDangNhap { get; set; } = string.Empty;
        public DateTime NgayCapNhat { get; set; }
    }

/// <summary>
    /// DTO cho yêu cầu sửa thông tin tài khoản
    /// </summary>
    public class SuaTaiKhoanRequest
    {
        [Required(ErrorMessage = "Vui lòng nhập Email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = string.Empty;

        public bool TrangThai { get; set; } = true;

        // Danh sách ID vai trò (nếu cần cập nhật)
        public List<Guid> VaiTroIds { get; set; } = new List<Guid>();
    }

/// <summary>
    /// DTO trả về sau khi sửa thành công tài khoản
    /// </summary>
    public class SuaTaiKhoanResponse
    {
        public Guid Id { get; set; }
        public string TenDangNhap { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool TrangThai { get; set; }
        public DateTime NgayCapNhat { get; set; }
    }

/// <summary>
    /// DTO chứa thông tin chi tiết tài khoản (xem)
    /// </summary>
    public class TaiKhoanChiTietResponse
    {
        public Guid Id { get; set; }
        public string TenDangNhap { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool TrangThai { get; set; }
        public bool LaDangNhapLanDau { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }
        public int SoLanDangNhapSai { get; set; }
        public DateTime? ThoiGianKhoa { get; set; }
        
        // Danh sách vai trò
        public List<string> VaiTros { get; set; } = new List<string>();
        
        // Thông tin nhân viên liên kết
        public Guid? NhanVienId { get; set; }
        public string? TenNhanVien { get; set; }
        public string? MaNhanVien { get; set; }
    }

public class TaoTaiKhoanRequest
    {
        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Tên đăng nhập phải từ 3 đến 50 ký tự")]
        public string TenDangNhap { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu phải dài ít nhất 6 ký tự")]
        public string MatKhau { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập Email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = string.Empty;

        // --- Personal Information fields added ---
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        public string HoTen { get; set; } = string.Empty;
        
        public DateTime? NgaySinh { get; set; }
        public GioiTinh GioiTinh { get; set; }
        public string? SoDienThoai { get; set; }
        public string? DiaChi { get; set; }
        public string? QueQuan { get; set; }
        public string? TrinhDoHocVan { get; set; }
        public string? CCCD { get; set; }
        public string? DanToc { get; set; }
        
        public Guid? PhongBanId { get; set; }
        // -----------------------------------------

        public Guid? ChucVuId { get; set; }

        public List<Guid> VaiTroIds { get; set; } = new List<Guid>();
    }

public class TaoTaiKhoanResponse
    {
        public Guid Id { get; set; }
        public string TenDangNhap { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime NgayTao { get; set; }
    }

/// <summary>
    /// DTO trả về sau khi xóa thành công tài khoản
    /// </summary>
    public class XoaTaiKhoanResponse
    {
        public Guid Id { get; set; }
        public string TenDangNhap { get; set; } = string.Empty;
        public bool DaXoa { get; set; }
        public DateTime NgayXoa { get; set; }
    }
}


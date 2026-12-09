using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System;

/// <summary>
/// NHIỆM VỤ FILE: Chứa toàn bộ các DTO (Data Transfer Objects) phục vụ phân hệ Quản lý Nhân sự / Hồ sơ nhân viên.
/// Bao gồm: DTO tạo mới, cập nhật hồ sơ, cập nhật ảnh thẻ/avatar, danh sách nhân viên phân trang, tìm kiếm và xuất Excel.
/// </summary>
namespace HRM.Application.DTOs.NhanVien
{
/// <summary>
    /// DTO trả về sau khi cập nhật ảnh đại diện thành công
    /// </summary>
    public class CapNhatAnhDaiDienDto
    {
        public Guid Id { get; set; }
        public string MaNhanVien { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public string? AnhDaiDien { get; set; }
        public DateTime NgayCapNhat { get; set; }
    }

/// <summary>
    /// DTO cho yêu cầu cập nhật ảnh đại diện
    /// </summary>
    public class CapNhatAnhDaiDienRequest
    {
        [Required(ErrorMessage = "Vui lòng cung cấp đường dẫn ảnh")]
        public string DuongDanAnh { get; set; } = string.Empty;
    }

/// <summary>
    /// DTO cho yêu cầu cập nhật ảnh thẻ
    /// </summary>
    public class CapNhatAnhTheRequest
    {
        [Required(ErrorMessage = "Vui lòng cung cấp đường dẫn ảnh")]
        public string DuongDanAnh { get; set; } = string.Empty;
    }

/// <summary>
    /// DTO trả về sau khi cập nhật hồ sơ cá nhân thành công
    /// </summary>
    public class CapNhatHoSoCaNhanDto
    {
        public Guid Id { get; set; }
        public string MaNhanVien { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public DateTime NgaySinh { get; set; }
        public string GioiTinh { get; set; } = string.Empty;
        public string SoDienThoai { get; set; } = string.Empty;
        public string DiaChi { get; set; } = string.Empty;
        public string? QueQuan { get; set; }
        public string? TrinhDoHocVan { get; set; }
        public string? CCCD { get; set; }
        public string? DanToc { get; set; }
        public string? AnhDaiDien { get; set; }
        public string? Email { get; set; }
        public DateTime NgayCapNhat { get; set; }
    }

/// <summary>
    /// DTO cho yêu cầu cập nhật hồ sơ cá nhân
    /// </summary>
    public class CapNhatHoSoCaNhanRequest
    {
        [StringLength(150, ErrorMessage = "Họ tên không được vượt quá 150 ký tự")]
        public string? HoTen { get; set; }

        public DateTime NgaySinh { get; set; }

        [RegularExpression(@"^\d{10}$|^\d{11}$", ErrorMessage = "Số điện thoại phải có 10 hoặc 11 chữ số")]
        public string? SoDienThoai { get; set; }

        [StringLength(500, ErrorMessage = "Địa chỉ không được vượt quá 500 ký tự")]
        public string? DiaChi { get; set; }

        public string? GioiTinh { get; set; } // "Nam", "Nữ", "Khác"

        [StringLength(250, ErrorMessage = "Quê quán không được vượt quá 250 ký tự")]
        public string? QueQuan { get; set; }

        [StringLength(100, ErrorMessage = "Trình độ học vấn không được vượt quá 100 ký tự")]
        public string? TrinhDoHocVan { get; set; }

        [StringLength(20, ErrorMessage = "CCCD không được vượt quá 20 ký tự")]
        public string? CCCD { get; set; }

        [StringLength(50, ErrorMessage = "Dân tộc không được vượt quá 50 ký tự")]
        public string? DanToc { get; set; }

        [EmailAddress(ErrorMessage = "Email không đúng định dạng")]
        public string? Email { get; set; }

        public string? AnhDaiDien { get; set; }
    }

/// <summary>
    /// DTO cho yêu cầu chỉnh sửa thông tin nhân viên
    /// </summary>
    public class CapNhatNhanVienRequest
    {
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Tên đăng nhập phải từ 3 đến 50 ký tự")]
        public string? TenDangNhap { get; set; }

        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string? Email { get; set; }

        public string? MatKhau { get; set; }

        [StringLength(150, ErrorMessage = "Họ tên không được vượt quá 150 ký tự")]
        public string? HoTen { get; set; }

        public DateTime? NgaySinh { get; set; }

        public string? GioiTinh { get; set; } // "Nam", "Nữ", "Khác"

        [StringLength(20, ErrorMessage = "Số điện thoại không được vượt quá 20 ký tự")]
        public string? SoDienThoai { get; set; }

        [StringLength(500, ErrorMessage = "Địa chỉ không được vượt quá 500 ký tự")]
        public string? DiaChi { get; set; }

        [StringLength(200, ErrorMessage = "Quê quán không được vượt quá 200 ký tự")]
        public string? QueQuan { get; set; }

        [StringLength(50, ErrorMessage = "Trình độ học vấn không được vượt quá 50 ký tự")]
        public string? TrinhDoHocVan { get; set; }

        [StringLength(20, ErrorMessage = "CCCD không được vượt quá 20 ký tự")]
        [RegularExpression(@"^\d{9,12}$", ErrorMessage = "CCCD phải là số từ 9-12 chữ số")]
        public string? CCCD { get; set; }

        [StringLength(50, ErrorMessage = "Dân tộc không được vượt quá 50 ký tự")]
        public string? DanToc { get; set; }

        public Guid? PhongBanId { get; set; }

        public bool LaTruongPhong { get; set; }

        public Guid? ChucVuId { get; set; }

        public string? AnhDaiDien { get; set; }
    }

/// <summary>
    /// DTO trả về sau khi chỉnh sửa nhân viên thành công
    /// </summary>
    public class CapNhatNhanVienResponse
    {
        public Guid Id { get; set; }
        public string MaNhanVien { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime NgayCapNhat { get; set; }
    }

/// <summary>
    /// DTO chứa thông tin chi tiết nhân viên
    /// </summary>
    public class NhanVienChiTietDto
    {
        public Guid Id { get; set; }
        public Guid TaiKhoanId { get; set; }
        public string TenDangNhap { get; set; } = string.Empty;
        public string MaNhanVien { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public DateTime NgaySinh { get; set; }
        public string GioiTinh { get; set; } = string.Empty;
        public string SoDienThoai { get; set; } = string.Empty;
        public string DiaChi { get; set; } = string.Empty;
        public string? QueQuan { get; set; }
        public string? TrinhDoHocVan { get; set; }
        public string? CCCD { get; set; }
        public string? DanToc { get; set; }
        public string? AnhDaiDien { get; set; }
        public string? AnhTheNhanVien { get; set; }
        public DateTime NgayVaoLam { get; set; }
        public string TrangThaiLamViec { get; set; } = string.Empty;
        public decimal? LuongCoBan { get; set; }
        public string Email { get; set; } = string.Empty;
        public string? TenPhongBan { get; set; }
        public bool LaTruongPhong { get; set; }
        public string? TenChucVu { get; set; }
        public List<string> VaiTros { get; set; } = new List<string>();
        public DateTime NgayTao { get; set; }
    }

public class NhanVienDto
    {
        public Guid Id { get; set; }
        public Guid TaiKhoanId { get; set; }
        public string MaNhanVien { get; set; } = string.Empty;
        public string TenDangNhap { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public List<string> VaiTros { get; set; } = new List<string>();
        public bool TrangThai { get; set; } // Lấy từ tài khoản
        public DateTime NgayTao { get; set; } // Ngày tạo tài khoản/nhân viên
        public DateTime? NgaySinh { get; set; }
        public string GioiTinh { get; set; } = string.Empty;
        public string SoDienThoai { get; set; } = string.Empty;
        public string DiaChi { get; set; } = string.Empty;
        public string? QueQuan { get; set; }
        public string? TrinhDoHocVan { get; set; }
        public string? Cccd { get; set; }
        public string? DanToc { get; set; }
        public Guid? PhongBanId { get; set; }
        public string? TenPhongBan { get; set; }
        public bool LaTruongPhong { get; set; }
        public Guid? ChucVuId { get; set; }
        public string? TenChucVu { get; set; }
        public string? AnhDaiDien { get; set; }
    }

/// <summary>
    /// DTO cho yêu cầu tạo nhân viên mới (kèm tài khoản)
    /// </summary>
    public class TaoNhanVienRequest
    {
        // Thông tin tài khoản (bắt buộc)
        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Tên đăng nhập phải từ 3 đến 50 ký tự")]
        public string TenDangNhap { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập Email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = string.Empty;

        public string? MatKhau { get; set; }

        public DateTime? NgayVaoLam { get; set; }

        // Thông tin nhân viên (bắt buộc)
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [StringLength(150, ErrorMessage = "Họ tên không được vượt quá 150 ký tự")]
        public string HoTen { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập ngày sinh")]
        public DateTime NgaySinh { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn giới tính")]
        public string GioiTinh { get; set; } = string.Empty; // "Nam", "Nữ", "Khác"

        // Thông tin chi tiết (tùy chọn)
        [StringLength(20, ErrorMessage = "Số điện thoại không được vượt quá 20 ký tự")]
        public string? SoDienThoai { get; set; }

        [StringLength(500, ErrorMessage = "Địa chỉ không được vượt quá 500 ký tự")]
        public string? DiaChi { get; set; }

        [StringLength(200, ErrorMessage = "Quê quán không được vượt quá 200 ký tự")]
        public string? QueQuan { get; set; }

        [StringLength(50, ErrorMessage = "Trình độ học vấn không được vượt quá 50 ký tự")]
        public string? TrinhDoHocVan { get; set; } // Cấp 1, Cấp 2, Cấp 3, Trung cấp, Cao đẳng, Đại học, Thạc sĩ, Tiến sĩ

        [StringLength(20, ErrorMessage = "CCCD không được vượt quá 20 ký tự")]
        [RegularExpression(@"^\d{9,12}$", ErrorMessage = "CCCD phải là số từ 9-12 chữ số")]
        public string? CCCD { get; set; }

        [StringLength(50, ErrorMessage = "Dân tộc không được vượt quá 50 ký tự")]
        public string? DanToc { get; set; }

        public Guid? PhongBanId { get; set; }

        public bool LaTruongPhong { get; set; }

        public Guid? ChucVuId { get; set; }

        public string? AnhDaiDien { get; set; }
    }

/// <summary>
    /// DTO trả về sau khi tạo nhân viên thành công
    /// </summary>
    public class TaoNhanVienResponse
    {
        public Guid NhanVienId { get; set; }
        public Guid TaiKhoanId { get; set; }
        public string MaNhanVien { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string TenDangNhap { get; set; } = string.Empty;
        public DateTime NgayTao { get; set; }
    }

/// <summary>
    /// DTO trả về sau khi upload ảnh thẻ thành công
    /// </summary>
    public class UploadAnhTheResponse
    {
        public Guid Id { get; set; }
        public string MaNhanVien { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public string? AnhTheNhanVien { get; set; }
        public DateTime NgayCapNhat { get; set; }
    }
}


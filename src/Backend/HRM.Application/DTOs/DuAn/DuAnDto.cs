using HRM.Domain.Enums;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System;

/// <summary>
/// NHIỆM VỤ FILE: Chứa toàn bộ các DTO phục vụ phân hệ Quản lý Dự Án.
/// Bao gồm: DTO tạo dự án, thêm/xóa thành viên (PM, Dev, Tester), cập nhật trạng thái tiến độ dự án.
/// </summary>
namespace HRM.Application.DTOs.DuAn
{
public class CapNhatDuAnRequest
    {
        [Required]
        public string TenDuAn { get; set; } = string.Empty;
        public string MoTa { get; set; } = string.Empty;
        public DateTime NgayBatDau { get; set; }
        public DateTime? NgayKetThucDuKien { get; set; }
        public DateTime? NgayKetThucThucTe { get; set; }
        public TrangThaiDuAn TrangThaiDuAn { get; set; }
        public LoaiDuAn LoaiDuAn { get; set; } = LoaiDuAn.Private;
    }

public class CapNhatVaiTroRequest
    {
        public int VaiTroDuAn { get; set; }
    }

public class DuAnDto
    {
        public Guid Id { get; set; }
        public string TenDuAn { get; set; } = string.Empty;
        public string MoTa { get; set; } = string.Empty;
        public DateTime NgayBatDau { get; set; }
        public DateTime? NgayKetThucDuKien { get; set; }
        public DateTime? NgayKetThucThucTe { get; set; }
        public TrangThaiDuAn TrangThaiDuAn { get; set; }
        public LoaiDuAn LoaiDuAn { get; set; } = LoaiDuAn.Private;
        public string CurrentUserRole { get; set; } = string.Empty;
        public List<ThanhVienDuAnDto> DanhSachThanhVien { get; set; } = new List<ThanhVienDuAnDto>();
    }

public class GuiThongBaoDuAnRequest
    {
        [Required(ErrorMessage = "Tiêu đề không được để trống")]
        public string TieuDe { get; set; } = string.Empty;

        [Required(ErrorMessage = "Nội dung không được để trống")]
        public string NoiDung { get; set; } = string.Empty;
    }

public class NhanVienCoTheThemDto
    {
        public Guid Id { get; set; }
        public string MaNhanVien { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public string TenChucVu { get; set; } = string.Empty;
        public string TenPhongBan { get; set; } = string.Empty;
        public string? AnhDaiDien { get; set; }
    }

public class TaoDuAnRequest
    {
        [Required]
        public string TenDuAn { get; set; } = string.Empty;
        public string MoTa { get; set; } = string.Empty;
        public DateTime NgayBatDau { get; set; }
        public DateTime? NgayKetThucDuKien { get; set; }
        public TrangThaiDuAn TrangThaiDuAn { get; set; } = TrangThaiDuAn.KhoiTao;
        public LoaiDuAn LoaiDuAn { get; set; } = LoaiDuAn.Private;
    }

/// <summary>
    /// DTO cho thành viên dự án
    /// </summary>
    public class ThanhVienDuAnDto
    {
        public Guid Id { get; set; }
        public Guid DuAnId { get; set; }
        public Guid NhanVienId { get; set; }
        public string MaNhanVien { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public int VaiTro { get; set; }  // 0: Member, 1: PM
        public string VaiTroName => VaiTro == 1 ? "Project Manager" : "Member";
        public DateTime NgayThamGia { get; set; }
    }

    public class AddMemberRequest
    {
        public Guid NhanVienId { get; set; }
        public int VaiTro { get; set; } = 0;  // Default: Member
    }

    public class UpdateMemberRoleRequest
    {
        public int VaiTro { get; set; }  // 0: Member, 1: PM
    }

    public class DuAnDetailDto
    {
        public Guid Id { get; set; }
        public string TenDuAn { get; set; } = string.Empty;
        public string MoTa { get; set; } = string.Empty;
        public int LoaiDuAn { get; set; }  // 0: Private, 1: Public
        public string LoaiDuAnName => LoaiDuAn == 1 ? "Public" : "Private";
        public DateTime NgayBatDau { get; set; }
        public DateTime? NgayKetThucDuKien { get; set; }
        public int TrangThaiDuAn { get; set; }
        public Guid? NguoiTaoId { get; set; }
        public string? TenNguoiTao { get; set; }
        public int SoThanhVien { get; set; }
        public bool CoQuyenQuanLy { get; set; }  // User là PM?
        public IEnumerable<ThanhVienDuAnDto>? ThanhVien { get; set; }
    }

public class ThemThanhVienRequest
    {
        [Required]
        [MinLength(1, ErrorMessage = "Vui lòng chọn ít nhất 1 nhân viên.")]
        public List<Guid> NhanVienIds { get; set; } = new List<Guid>();
        public VaiTroDuAn VaiTroDuAn { get; set; } = VaiTroDuAn.Member;
    }

public class ThongBaoDuAnDto
    {
        public Guid Id { get; set; }
        public string TieuDe { get; set; } = string.Empty;
        public string NoiDung { get; set; } = string.Empty;
        public DateTime ThoiGianTao { get; set; }
        // Thông tin người gửi (dựa vào NguoiTaoId)
        public string TenNguoiGui { get; set; } = string.Empty;
        public string AnhDaiDien { get; set; } = string.Empty;
    }
}


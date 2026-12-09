using HRM.Domain.Enums;
using System.Collections.Generic;
using System;

/// <summary>
/// NHIỆM VỤ FILE: Chứa toàn bộ các DTO phục vụ phân hệ Quản lý Thông Báo Nội Bộ.
/// Bao gồm: DTO tạo thông báo toàn công ty/phòng ban/dự án, DTO đánh dấu đã đọc và đếm thông báo mới.
/// </summary>
namespace HRM.Application.DTOs.ThongBao
{
public class GuiThongBaoRequest
    {
        public string TieuDe { get; set; } = string.Empty;
        public string NoiDung { get; set; } = string.Empty;
        public LoaiDoiTuongNhan LoaiDoiTuong { get; set; }
        public List<Guid> DoiTuongIds { get; set; } = new List<Guid>();
    }

public class ThongBaoCaNhanDto
    {
        public Guid Id { get; set; } // ID của ThongBaoNguoiNhan
        public Guid ThongBaoId { get; set; } // ID của ThongBao gốc
        public string TieuDe { get; set; } = string.Empty;
        public string NoiDung { get; set; } = string.Empty;
        public DateTime NgayTao { get; set; }
        public bool DaDoc { get; set; }
        public DateTime? NgayDoc { get; set; }
        public string TenNguoiGui { get; set; } = "Hệ thống";
        public LoaiThongBao LoaiThongBao { get; set; }
        public Guid? DuAnId { get; set; }
        public Guid? PhongBanId { get; set; }
    }

public class ThongBaoLichSuDto
    {
        public Guid Id { get; set; }
        public string TieuDe { get; set; } = string.Empty;
        public string NoiDung { get; set; } = string.Empty;
        public DateTime ThoiGianGui { get; set; }
        public int SoNguoiNhan { get; set; }
    }
}


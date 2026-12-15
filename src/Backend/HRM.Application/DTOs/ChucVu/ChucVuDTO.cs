using System;

namespace HRM.Application.DTOs.ChucVu
{
public class CapNhatChucVuRequest
    {
        public string TenChucVu { get; set; } = string.Empty;
        public string? MoTa { get; set; }
        public Guid? ChucVuQuanLyId { get; set; }
        public Guid? VaiTroId { get; set; }
    }

public class ChucVuResponse
    {
        public Guid Id { get; set; }
        public string MaChucVu { get; set; } = string.Empty;
        public string TenChucVu { get; set; } = string.Empty;
        public string? MoTa { get; set; }
        public int SoLuongNhanVien { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }
        public Guid? ChucVuQuanLyId { get; set; }
        public string? TenChucVuQuanLy { get; set; }
        public Guid? VaiTroId { get; set; }
        public string? TenVaiTro { get; set; }
    }

public class TaoChucVuRequest
    {
        public string MaChucVu { get; set; } = string.Empty;
        public string TenChucVu { get; set; } = string.Empty;
        public string? MoTa { get; set; }
        public Guid? ChucVuQuanLyId { get; set; }
        public Guid? VaiTroId { get; set; }
    }
}


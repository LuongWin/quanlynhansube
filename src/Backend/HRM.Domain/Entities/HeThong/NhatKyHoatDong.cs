using System;

/// <summary>
/// Nhiệm vụ: Định nghĩa thực thể CSDL (Entity) cho NhatKyHoatDong.
/// </summary>
namespace HRM.Domain.Entities
{
    public class NhatKyHoatDong : ThucTheCoSo
    {
        public Guid? TaiKhoanId { get; set; }
        public string TenBang { get; set; } = string.Empty;
        public string HanhDong { get; set; } = string.Empty;
        public string? DuLieuCu { get; set; }
        public string? DuLieuMoi { get; set; }
        public string? DiaChiIp { get; set; }
        public string? TenManHinh { get; set; }
        public DateTime ThoiGian { get; set; }
    }
}


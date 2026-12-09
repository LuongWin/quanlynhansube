using System;
using HRM.Domain.Enums;

/// <summary>
/// Nhiệm vụ: Định nghĩa thực thể CSDL (Entity) cho ChamCong.
/// </summary>
namespace HRM.Domain.Entities
{
    public class ChamCong : ThucTheCoSo
    {
        public Guid NhanVienId { get; set; }
        public DateTime NgayChamCong { get; set; }
        public DateTime? GioVao { get; set; }
        public DateTime? GioRa { get; set; }
        public string? DiaChiIp { get; set; }
        public string? ViTriGps { get; set; }
        public TrangThaiChamCong TrangThai { get; set; }
        public string? GhiChu { get; set; }
        
        public NhanVien? NhanVien { get; set; }
    }
}


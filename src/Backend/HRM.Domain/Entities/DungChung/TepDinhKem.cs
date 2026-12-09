using System;

/// <summary>
/// Nhiệm vụ: Định nghĩa thực thể CSDL (Entity) cho TepDinhKem.
/// </summary>
namespace HRM.Domain.Entities
{
    public class TepDinhKem : ThucTheCoSo
    {
        public Guid? GiaoViecId { get; set; }
        public string TenTep { get; set; } = string.Empty;
        public string DuongDan { get; set; } = string.Empty;
        public string LoaiTep { get; set; } = string.Empty;
        public long KichThuoc { get; set; }
        
        public GiaoViec? GiaoViec { get; set; }
    }
}


using System;
using HRM.Domain.Enums;

/// <summary>
/// Nhiệm vụ: Định nghĩa thực thể CSDL (Entity) cho ThongBao.
/// </summary>
namespace HRM.Domain.Entities
{
    public class ThongBao : ThucTheCoSo
    {
        public string TieuDe { get; set; } = string.Empty;
        public string NoiDung { get; set; } = string.Empty;
        public LoaiThongBao LoaiThongBao { get; set; }
        
        // Context variables if needed
        public Guid? DuAnId { get; set; }
        public Guid? PhongBanId { get; set; }

        public DuAn? DuAn { get; set; }
        public PhongBan? PhongBan { get; set; }
        
        // Navigation
        public ICollection<ThongBaoNguoiNhan> ThongBaoNguoiNhans { get; set; } = new List<ThongBaoNguoiNhan>();
    }
}


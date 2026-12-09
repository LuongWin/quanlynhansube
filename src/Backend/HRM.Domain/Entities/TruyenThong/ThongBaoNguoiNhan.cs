using System;

/// <summary>
/// Nhiệm vụ: Định nghĩa thực thể CSDL (Entity) cho ThongBaoNguoiNhan.
/// </summary>
namespace HRM.Domain.Entities
{
    public class ThongBaoNguoiNhan : ThucTheCoSo
    {
        public Guid ThongBaoId { get; set; }
        public Guid NhanVienId { get; set; }
        
        public bool DaDoc { get; set; } = false;
        public DateTime? NgayDoc { get; set; }

        public ThongBao? ThongBao { get; set; }
        public NhanVien? NhanVien { get; set; }
    }
}


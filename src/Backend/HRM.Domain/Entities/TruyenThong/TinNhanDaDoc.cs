using System;

/// <summary>
/// Nhiệm vụ: Định nghĩa thực thể CSDL (Entity) cho TinNhanDaDoc.
/// </summary>
namespace HRM.Domain.Entities
{
    public class TinNhanDaDoc : ThucTheCoSo
    {
        public Guid TinNhanId { get; set; }
        public Guid TaiKhoanId { get; set; }
        public DateTime ThoiGianDoc { get; set; } = DateTime.UtcNow;

        public TinNhan? TinNhan { get; set; }
        public TaiKhoan? TaiKhoan { get; set; }
    }
}


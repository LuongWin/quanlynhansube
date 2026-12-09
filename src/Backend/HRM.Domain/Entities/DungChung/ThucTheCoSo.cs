using System;

/// <summary>
/// Nhiệm vụ: Định nghĩa thực thể CSDL (Entity) cho ThucTheCoSo.
/// </summary>
namespace HRM.Domain.Entities
{
    public abstract class ThucTheCoSo
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTime NgayTao { get; set; } = DateTime.UtcNow;
        public DateTime? NgayCapNhat { get; set; }
        public Guid? NguoiTaoId { get; set; }
        public bool DaXoa { get; set; } = false;
    }
}


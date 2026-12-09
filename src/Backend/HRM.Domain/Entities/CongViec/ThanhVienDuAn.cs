using System;
using HRM.Domain.Enums;

/// <summary>
/// Nhiệm vụ: Định nghĩa thực thể CSDL (Entity) cho ThanhVienDuAn.
/// </summary>
namespace HRM.Domain.Entities
{
    /// <summary>
    /// Thành viên của dự án + vai trò trong dự án
    /// </summary>
    public class ThanhVienDuAn : ThucTheCoSo
    {
        public Guid DuAnId { get; set; }
        public Guid NhanVienId { get; set; }
        
        /// <summary>
        /// Vai trò trong dự án: PM (Project Manager) hoặc Member
        /// </summary>
        public VaiTroDuAn VaiTro { get; set; } = VaiTroDuAn.Member;

        // Navigation properties
        public DuAn? DuAn { get; set; }
        public NhanVien? NhanVien { get; set; }
    }
}


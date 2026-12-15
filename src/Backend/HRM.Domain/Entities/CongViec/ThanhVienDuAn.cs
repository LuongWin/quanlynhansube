using System;
using HRM.Domain.Enums;

namespace HRM.Domain.Entities
{
    public class ThanhVienDuAn : ThucTheCoSo
    {
        public Guid DuAnId { get; set; }
        public Guid NhanVienId { get; set; }
        
        public VaiTroDuAn VaiTro { get; set; } = VaiTroDuAn.Member;

        // Navigation properties
        public DuAn? DuAn { get; set; }
        public NhanVien? NhanVien { get; set; }
    }
}


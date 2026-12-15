using System;
using System.Collections.Generic;

namespace HRM.Domain.Entities
{
    public class PhongBan : ThucTheCoSo
    {
        public string MaPhongBan { get; set; } = string.Empty;
        public string TenPhongBan { get; set; } = string.Empty;
        public string? MoTa { get; set; }
        public Guid? TruongPhongId { get; set; }
        
        public NhanVien? TruongPhong { get; set; }
        public ICollection<NhanVien> NhanViens { get; set; } = new List<NhanVien>();
    }
}


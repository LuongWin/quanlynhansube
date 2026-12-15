using System;
using System.Collections.Generic;

namespace HRM.Domain.Entities
{
    public class ChucVu : ThucTheCoSo
    {
        public string MaChucVu { get; set; } = string.Empty;
        public string TenChucVu { get; set; } = string.Empty;
        public string? MoTa { get; set; }
        public Guid? ChucVuQuanLyId { get; set; }
        
        public Guid? VaiTroId { get; set; }
        public VaiTro? VaiTro { get; set; }

        public ChucVu? ChucVuQuanLy { get; set; }
        public ICollection<ChucVu> ChucVuCapDuois { get; set; } = new List<ChucVu>();
        public ICollection<NhanVien> NhanViens { get; set; } = new List<NhanVien>();
    }
}


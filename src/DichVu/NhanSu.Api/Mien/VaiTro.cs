using System;
using System.Collections.Generic;

namespace HRM.Domain.Entities
{
    public class VaiTro : ThucTheCoSo
    {
        public string TenVaiTro { get; set; } = string.Empty;
        public string MaVaiTro { get; set; } = string.Empty;
        public int CapVaiTro { get; set; }
        public int PhienBanKhoiTaoQuyen { get; set; }
        public int PhienBanKhoiTaoQuyenDuAn { get; set; }

        public ICollection<TaiKhoan_VaiTro> TaiKhoan_VaiTros { get; set; } = new List<TaiKhoan_VaiTro>();
        public ICollection<ChucVu> ChucVus { get; set; } = new List<ChucVu>();
    }
}

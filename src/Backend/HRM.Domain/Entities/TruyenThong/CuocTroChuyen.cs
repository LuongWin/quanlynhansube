using System;
using System.Collections.Generic;

namespace HRM.Domain.Entities
{
    public class CuocTroChuyen : ThucTheCoSo
    {
        public int LoaiCuocTroChuyen { get; set; } // 1: 1-1, 2: Group
        public string TenCuocTroChuyen { get; set; } = string.Empty;
        public string? MieuTa { get; set; }
        public string? AnhDaiDien { get; set; }
        
        public TaiKhoan? NguoiTao { get; set; }
        
        public ICollection<ThanhVienCuocTroChuyen> DanhSachThanhVien { get; set; } = new List<ThanhVienCuocTroChuyen>();
        public ICollection<TinNhan> DanhSachTinNhan { get; set; } = new List<TinNhan>();
    }
}


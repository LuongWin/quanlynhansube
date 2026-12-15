using System;
using HRM.Domain.Enums;

namespace HRM.Domain.Entities
{
    public class PhongHop : ThucTheCoSo
    {
        public string TenPhong { get; set; } = string.Empty;
        public string MaPhong { get; set; } = string.Empty;
        public DateTime ThoiGianBatDau { get; set; }
        public DateTime? ThoiGianKetThuc { get; set; }
        public TrangThaiPhongHop TrangThai { get; set; }
        
        public NhanVien? NguoiTao { get; set; }
    }
}


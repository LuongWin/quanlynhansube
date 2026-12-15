using System;
using HRM.Domain.Enums;

namespace HRM.Domain.Entities
{
    public class DonTu : ThucTheCoSo
    {
        public Guid NhanVienId { get; set; }
        public Guid? NguoiDuyetId { get; set; }
        
        public Guid? TaiKhoanIdNguoiDuyet { get; set; }
        
        public LoaiDon LoaiDon { get; set; }
        public DateTime TuNgay { get; set; }
        public DateTime DenNgay { get; set; }
        public string LyDo { get; set; } = string.Empty;
        public TrangThaiDon TrangThaiDon { get; set; }
        public DateTime? NgayDuyet { get; set; }
        public string? GhiChuCuaNguoiDuyet { get; set; }
        
        public NhanVien? NhanVien { get; set; }
        public NhanVien? NguoiDuyet { get; set; }
    }
}


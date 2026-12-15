using System;
using System.Collections.Generic;

namespace HRM.Application.DTOs.Excel
{
    public class CauHinhCotExcel<T>
    {
        public string TieuDe { get; set; } = string.Empty;

        public Func<T, object?> LayGiaTri { get; set; } = null!;

        public string? DinhDang { get; set; }

        public double? DoRong { get; set; }

        public CauHinhCotExcel(string tieuDe, Func<T, object?> layGiaTri, string? dinhDang = null, double? doRong = null)
        {
            TieuDe = tieuDe;
            LayGiaTri = layGiaTri;
            DinhDang = dinhDang;
            DoRong = doRong;
        }
    }

    public class ChiTietLoiDongExcel
    {
        public int SoDong { get; set; }
        public string TruongLoi { get; set; } = string.Empty;
        public string GiaTriDauVao { get; set; } = string.Empty;
        public string ThongDiepLoi { get; set; } = string.Empty;
    }

    public class KetQuaNhapExcelDto
    {
        public bool ThanhCong { get; set; }
        public string ThongDiepChung { get; set; } = string.Empty;
        public int TongSoDong { get; set; }
        public int SoDongThanhCong { get; set; }
        public int SoDongThatBai { get; set; }
        public List<ChiTietLoiDongExcel> DanhSachLoi { get; set; } = new();
    }

    public class NhanVienExcelImportDto
    {
        public int SoDong { get; set; }
        public string HoTen { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string SoDienThoai { get; set; } = string.Empty;
        public string Cccd { get; set; } = string.Empty;
        public string GioiTinh { get; set; } = "Nam";
        public DateTime? NgaySinh { get; set; }
        public string? QueQuan { get; set; }
        public string? DiaChi { get; set; }
        public string? TenPhongBan { get; set; }
        public string? TenChucVu { get; set; }
        public string? TrinhDoHocVan { get; set; }
        public DateTime? NgayVaoLam { get; set; }
    }
}


using HRM.Domain.Enums;
using System.Collections.Generic;
using System;

namespace HRM.Application.DTOs.ThongKe
{
    public class CongViecLichDto
    {
        public Guid Id { get; set; }
        public string TieuDe { get; set; } = string.Empty;
        public DateTime NgayHanChot { get; set; }
        public TrangThaiViec TrangThaiViec { get; set; }
        public MucDoUuTien MucDoUuTien { get; set; }
        public string? TenDuAn { get; set; }
        public Guid? DuAnId { get; set; }
        public bool IsNguoiThucHien { get; set; }
    }

    public class DuAnLichDto
    {
        public Guid Id { get; set; }
        public string TenDuAn { get; set; } = string.Empty;
        public DateTime NgayBatDau { get; set; }
        public DateTime? NgayKetThucDuKien { get; set; }
        public int TrangThaiDuAn { get; set; }
        public string VaiTroCuaToi { get; set; } = string.Empty;
    }

    public class NhanVienNghiPhepDto
    {
        public Guid NhanVienId { get; set; }
        public string HoTen { get; set; } = string.Empty;
        public string MaNhanVien { get; set; } = string.Empty;
        public string? AnhDaiDien { get; set; }
        public string? TenPhongBan { get; set; }
        public string? TenChucVu { get; set; }
        public LoaiDon LoaiDon { get; set; }
        public string TenLoaiDon { get; set; } = string.Empty;
        public DateTime TuNgay { get; set; }
        public DateTime DenNgay { get; set; }
        public string LyDo { get; set; } = string.Empty;
    }

    public class SinhNhatKyNiemDto
    {
        public Guid NhanVienId { get; set; }
        public Guid TaiKhoanId { get; set; }
        public string HoTen { get; set; } = string.Empty;
        public string MaNhanVien { get; set; } = string.Empty;
        public string? AnhDaiDien { get; set; }
        public string? TenPhongBan { get; set; }
        public string LoaiSuKien { get; set; } = string.Empty; // "SinhNhat" hoặc "KyNiemThamNien"
        public string TieuDe { get; set; } = string.Empty;
        public DateTime NgayDienRa { get; set; }
        public int? SoNamThamNien { get; set; }
        public bool IsHomNay { get; set; }
    }

    public class SuKienCongTyDto
    {
        public Guid? Id { get; set; }
        public string TieuDe { get; set; } = string.Empty;
        public DateTime ThoiGianBatDau { get; set; }
        public DateTime? ThoiGianKetThuc { get; set; }
        public string? DiaDiem { get; set; }
        public string LoaiSuKien { get; set; } = string.Empty; // "LichHop", "NgayLe", "DaoTao", "SuKien"
        public string? MoTa { get; set; }
        public bool IsHomNay { get; set; }
    }

    public class LichBieuSuKienResponse
    {
        public List<CongViecLichDto> DanhSachCongViecCuaToi { get; set; } = new();
        public List<DuAnLichDto> DanhSachDuAnCuaToi { get; set; } = new();
        public List<NhanVienNghiPhepDto> DanhSachNghiHomNay { get; set; } = new();
        public List<SinhNhatKyNiemDto> DanhSachSinhNhatKyNiem { get; set; } = new();
        public List<SuKienCongTyDto> DanhSachSuKien { get; set; } = new();
    }

    public class ThongKeTongQuanResponse
    {
        public int TongNhanVien { get; set; }

        public int NhanVienMoiTrongThang { get; set; }

        public int DonTuChoDuyet { get; set; }

        public int DuAnDangThucHien { get; set; }

        public int DuAnHoanThanh { get; set; }

        public int DuAnSapDenHan { get; set; }

        public int TongPhongBan { get; set; }

        public int TongChucVu { get; set; }
    }
}


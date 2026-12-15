using System;

namespace HRM.Application.DTOs.HeThong
{
public class LoiLogicToChucDto
    {
        public Guid NhanVienId { get; set; }
        public string HoTen { get; set; } = string.Empty;
        public string TenChucVu { get; set; } = string.Empty;
        public string TenPhongBan { get; set; } = string.Empty;
        
        public string VaiTroHienTai { get; set; } = string.Empty;
        
        public string VaiTroDeXuat { get; set; } = string.Empty;
        
        public string MoTaLoi { get; set; } = string.Empty;
        
        public Guid TaiKhoanId { get; set; }
    }

    public class ThongTinBanSaoLuuDto
    {
        public string TenFile { get; set; } = string.Empty;
        public string DuongDan { get; set; } = string.Empty;
        public long DungLuongBytes { get; set; }
        public string DungLuongHienThi { get; set; } = string.Empty;
        public DateTime NgayTao { get; set; }
        public string LoaiSaoLuu { get; set; } = "ThuCong"; // "ThuCong" | "TuDongHangTuan"
        public string MoTa { get; set; } = string.Empty;
    }

    public class KetQuaTaoSaoLuuResponse
    {
        public bool ThanhCong { get; set; }
        public string ThongDiep { get; set; } = string.Empty;
        public ThongTinBanSaoLuuDto? ThongTinSaoLuu { get; set; }
    }

    public class ThongTinServerDto
    {
        public string TenHeDieuHanh { get; set; } = string.Empty;
        public string KienTrucHeThong { get; set; } = string.Empty;
        public int SoLoiCpu { get; set; }
        public double TongDungLuongRamGB { get; set; }
        public double RamDaSuDungGB { get; set; }
        public double PhanTramRamSuDung { get; set; }
        public double TongDungLuongOcungGB { get; set; }
        public double OcungTrongGB { get; set; }
        public double PhanTramOcungSuDung { get; set; }
        public string ThoiGianHoatDong { get; set; } = string.Empty;
        public string PhienBanDotNet { get; set; } = string.Empty;
    }
}


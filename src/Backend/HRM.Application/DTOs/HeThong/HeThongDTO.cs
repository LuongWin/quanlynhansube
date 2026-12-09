using System;

/// <summary>
/// NHIỆM VỤ FILE: Chứa toàn bộ các DTO phục vụ phân hệ Cài Đặt Hệ Thống & Lịch Sử Hoạt Động (Audit Log).
/// Bao gồm: DTO cấu hình thông tin công ty, thời hạn token, và nhật ký thao tác của người dùng.
/// </summary>
namespace HRM.Application.DTOs.HeThong
{
public class LoiLogicToChucDto
    {
        public Guid NhanVienId { get; set; }
        public string HoTen { get; set; } = string.Empty;
        public string TenChucVu { get; set; } = string.Empty;
        public string TenPhongBan { get; set; } = string.Empty;
        
        /// <summary>
        /// Vai trò hiện tại trong hệ thống (VD: Admin, Manager, User...)
        /// </summary>
        public string VaiTroHienTai { get; set; } = string.Empty;
        
        /// <summary>
        /// Vai trò đề xuất dựa trên phân tích String Matching
        /// </summary>
        public string VaiTroDeXuat { get; set; } = string.Empty;
        
        /// <summary>
        /// Mô tả chi tiết lỗi (Under-privileged, Over-privileged...)
        /// </summary>
        public string MoTaLoi { get; set; } = string.Empty;
        
        /// <summary>
        /// ID của Tài Khoản, dùng để đồng bộ
        /// </summary>
        public Guid TaiKhoanId { get; set; }
    }

/// <summary>
    /// Thông tin bản sao lưu cơ sở dữ liệu
    /// </summary>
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

    /// <summary>
    /// Kết quả tạo bản sao lưu
    /// </summary>
    public class KetQuaTaoSaoLuuResponse
    {
        public bool ThanhCong { get; set; }
        public string ThongDiep { get; set; } = string.Empty;
        public ThongTinBanSaoLuuDto? ThongTinSaoLuu { get; set; }
    }

/// <summary>
    /// DTO chứa thông tin phần cứng và hệ điều hành của máy chủ Server
    /// </summary>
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


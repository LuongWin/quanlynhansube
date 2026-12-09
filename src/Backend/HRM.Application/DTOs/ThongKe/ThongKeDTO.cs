using HRM.Domain.Enums;
using System.Collections.Generic;
using System;

/// <summary>
/// NHIỆM VỤ FILE: Chứa toàn bộ các DTO phục vụ phân hệ Báo Cáo Thống Kê Dashboard.
/// Bao gồm: DTO tổng hợp số liệu biểu đồ nhân sự, tỷ lệ nghỉ phép, tiến độ dự án và năng suất công việc.
/// </summary>
namespace HRM.Application.DTOs.ThongKe
{
/// <summary>
    /// DTO Công việc cá nhân trên lịch
    /// </summary>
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

    /// <summary>
    /// DTO Dự án cá nhân tham gia trên lịch
    /// </summary>
    public class DuAnLichDto
    {
        public Guid Id { get; set; }
        public string TenDuAn { get; set; } = string.Empty;
        public DateTime NgayBatDau { get; set; }
        public DateTime? NgayKetThucDuKien { get; set; }
        public int TrangThaiDuAn { get; set; }
        public string VaiTroCuaToi { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO Nhân viên nghỉ phép trong ngày
    /// </summary>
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

    /// <summary>
    /// DTO Sinh nhật & Kỷ niệm thâm niên
    /// </summary>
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

    /// <summary>
    /// DTO Sự kiện & Lịch họp công ty
    /// </summary>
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

    /// <summary>
    /// Response tổng thể Lịch biểu & Sự kiện sắp tới cá nhân hóa
    /// </summary>
    public class LichBieuSuKienResponse
    {
        public List<CongViecLichDto> DanhSachCongViecCuaToi { get; set; } = new();
        public List<DuAnLichDto> DanhSachDuAnCuaToi { get; set; } = new();
        public List<NhanVienNghiPhepDto> DanhSachNghiHomNay { get; set; } = new();
        public List<SinhNhatKyNiemDto> DanhSachSinhNhatKyNiem { get; set; } = new();
        public List<SuKienCongTyDto> DanhSachSuKien { get; set; } = new();
    }

/// <summary>
    /// DTO chứa các chỉ số thống kê tổng quan của doanh nghiệp dành cho Bảng điều khiển (Dashboard)
    /// </summary>
    public class ThongKeTongQuanResponse
    {
        /// <summary>
        /// Tổng số lượng nhân viên đang làm việc trong công ty
        /// </summary>
        public int TongNhanVien { get; set; }

        /// <summary>
        /// Số lượng nhân sự mới gia nhập trong tháng hiện tại
        /// </summary>
        public int NhanVienMoiTrongThang { get; set; }

        /// <summary>
        /// Số lượng đơn từ đang ở trạng thái Chờ xét duyệt
        /// </summary>
        public int DonTuChoDuyet { get; set; }

        /// <summary>
        /// Số lượng dự án đang trong quá trình thực hiện
        /// </summary>
        public int DuAnDangThucHien { get; set; }

        /// <summary>
        /// Số lượng dự án đã hoàn thành
        /// </summary>
        public int DuAnHoanThanh { get; set; }

        /// <summary>
        /// Số lượng dự án sắp đến hạn (trong 7 ngày tới) hoặc đã quá hạn
        /// </summary>
        public int DuAnSapDenHan { get; set; }

        /// <summary>
        /// Tổng số lượng phòng ban đang hoạt động
        /// </summary>
        public int TongPhongBan { get; set; }

        /// <summary>
        /// Tổng số lượng chức vụ trong công ty
        /// </summary>
        public int TongChucVu { get; set; }
    }
}


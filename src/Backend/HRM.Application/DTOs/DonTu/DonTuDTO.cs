using HRM.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System;

/// <summary>
/// NHIỆM VỤ FILE: Chứa toàn bộ các DTO phục vụ phân hệ Quản lý Đơn Từ / Nghỉ Phép.
/// Bao gồm: DTO tạo đơn nghỉ phép/công tác, DTO phê duyệt/từ chối đơn của cấp quản lý, lịch sử đơn từ.
/// </summary>
namespace HRM.Application.DTOs.DonTu
{
public class DonTuResponse
    {
        public Guid Id { get; set; }
        public Guid NhanVienId { get; set; }
        public string TenNhanVien { get; set; } = string.Empty;
        public string MaNhanVien { get; set; } = string.Empty;
        public string TenPhongBan { get; set; } = string.Empty;
        public string? TenChucVu { get; set; }
        public bool LaQuanLy { get; set; }
        public string? VaiTroNguoiGui { get; set; }
        
        public Guid? NguoiDuyetId { get; set; }
        public string? TenNguoiDuyet { get; set; }

        public string LoaiDon { get; set; } = string.Empty;
        public DateTime TuNgay { get; set; }
        public DateTime DenNgay { get; set; }
        public double SoNgayNghi => (DenNgay.Date - TuNgay.Date).TotalDays + 1;

        public string LyDo { get; set; } = string.Empty;
        public string TrangThaiDon { get; set; } = string.Empty;
        
        public DateTime? NgayDuyet { get; set; }
        public string? GhiChuCuaNguoiDuyet { get; set; }

        public DateTime NgayTao { get; set; }
    }

public class DuyetDonTuRequest
    {
        [Required(ErrorMessage = "Trạng thái duyệt là bắt buộc")]
        public TrangThaiDon TrangThai { get; set; }

        public string? GhiChu { get; set; }
    }

public class TaoDonTuRequest
    {
        [Required(ErrorMessage = "Vui lòng chọn loại đơn")]
        public LoaiDon LoaiDon { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn ngày bắt đầu")]
        public DateTime TuNgay { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn ngày kết thúc")]
        public DateTime DenNgay { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập lý do")]
        [StringLength(500, ErrorMessage = "Lý do không được vượt quá 500 ký tự")]
        public string LyDo { get; set; } = string.Empty;
    }
}


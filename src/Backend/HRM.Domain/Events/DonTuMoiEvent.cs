using System;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn DonTuMoiEvent trong hệ thống HRM.
/// </summary>
namespace HRM.Domain.Events
{
    public class DonTuMoiEvent
    {
        public Guid DonTuId { get; set; }
        public Guid NhanVienId { get; set; }
        public string TenNhanVien { get; set; } = string.Empty;
        public string MaNhanVien { get; set; } = string.Empty;
        public Guid NguoiDuyetId { get; set; }
        public Guid? TaiKhoanIdNguoiDuyet { get; set; }
        public string LoaiDon { get; set; } = string.Empty;
        public DateTime TuNgay { get; set; }
        public DateTime DenNgay { get; set; }
        public string LyDo { get; set; } = string.Empty;
        public string TrangThai { get; set; } = "ChoXetDuyet";
        public DateTime NgayTao { get; set; }
    }
}


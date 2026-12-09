using System;

namespace HRM.Domain.Entities
{
    /// <summary>
    /// Thực thể quản lý cuộc gọi phòng họp WebRTC (MVP)
    /// </summary>
    public class CuocGoi : ThucTheCoSo
    {
        public string MaPhong { get; set; } = string.Empty;
        public string TenPhong { get; set; } = string.Empty;
        public string TrangThai { get; set; } = "DANG_HOAT_DONG";
        public DateTime? ThoiGianBatDau { get; set; }
        public DateTime? ThoiGianKetThuc { get; set; }
    }
}

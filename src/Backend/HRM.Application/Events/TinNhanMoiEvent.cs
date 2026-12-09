using System;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn TinNhanMoiEvent trong hệ thống HRM.
/// </summary>
namespace HRM.Application.Events
{
    public class TinNhanMoiEvent
    {
        public string Id { get; set; } = string.Empty;
        public Guid CuocTroChuyenId { get; set; }
        public Guid NguoiGuiId { get; set; }
        public string NoiDung { get; set; } = string.Empty; // Chứa nội dung đã được mã hóa
        public string LoaiNoiDung { get; set; } = string.Empty;
        public string? FileUrl { get; set; }
        public DateTime ThoiGianGui { get; set; }
    }
}


using System;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn TinNhanMoiEvent trong hệ thống HRM.
/// </summary>
namespace HRM.Domain.Events
{
    public class TinNhanMoiEvent
    {
        public string TinNhanId { get; set; } = string.Empty;
        public Guid CuocTroChuyenId { get; set; }
        public Guid NguoiGuiId { get; set; }
        public string NoiDung { get; set; } = string.Empty;
        public string LoaiNoiDung { get; set; } = "text";
        public string? FileUrl { get; set; }
        public string? FileName { get; set; }
        public long FileSize { get; set; } = 0;
        public DateTime ThoiGianGui { get; set; }
    }
}


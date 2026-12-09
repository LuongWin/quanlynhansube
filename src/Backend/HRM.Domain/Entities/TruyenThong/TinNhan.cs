using System;
using System.Collections.Generic;

/// <summary>
/// Nhiệm vụ: Định nghĩa thực thể CSDL (Entity) cho TinNhan.
/// </summary>
namespace HRM.Domain.Entities
{
    public class TinNhan : ThucTheCoSo
    {
        public Guid CuocTroChuyenId { get; set; }
        public Guid NguoiGuiId { get; set; }
        public string NoiDung { get; set; } = string.Empty; // Mã hóa AES-256
        public string LoaiNoiDung { get; set; } = "text"; // "text", "file"
        public string? FileUrl { get; set; }
        public string? FileName { get; set; }
        public long? FileSize { get; set; }
        public DateTime ThoiGianGui { get; set; } = DateTime.UtcNow;
        public bool DaThuHoi { get; set; } = false;
        public bool DaChinhSua { get; set; } = false;

        public CuocTroChuyen? CuocTroChuyen { get; set; }
        public TaiKhoan? NguoiGui { get; set; }
        public ICollection<TinNhanDaDoc> DanhSachDaDoc { get; set; } = new List<TinNhanDaDoc>();
    }
}


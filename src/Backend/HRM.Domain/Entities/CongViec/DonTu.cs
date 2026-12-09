using System;
using HRM.Domain.Enums;

/// <summary>
/// Nhiệm vụ: Định nghĩa thực thể CSDL (Entity) cho DonTu.
/// </summary>
namespace HRM.Domain.Entities
{
    public class DonTu : ThucTheCoSo
    {
        public Guid NhanVienId { get; set; }
        public Guid? NguoiDuyetId { get; set; }
        
        /// <summary>
        /// TaiKhoanId của người duyệt (để gửi SignalR notification)
        /// CRITICAL: Field này phải có giá trị để SignalR biết gửi tới ai
        /// </summary>
        public Guid? TaiKhoanIdNguoiDuyet { get; set; }
        
        public LoaiDon LoaiDon { get; set; }
        public DateTime TuNgay { get; set; }
        public DateTime DenNgay { get; set; }
        public string LyDo { get; set; } = string.Empty;
        public TrangThaiDon TrangThaiDon { get; set; }
        public DateTime? NgayDuyet { get; set; }
        public string? GhiChuCuaNguoiDuyet { get; set; }
        
        public NhanVien? NhanVien { get; set; }
        public NhanVien? NguoiDuyet { get; set; }
    }
}


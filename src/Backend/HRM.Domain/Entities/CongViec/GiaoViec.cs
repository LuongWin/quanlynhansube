using System;
using System.Collections.Generic;
using HRM.Domain.Enums;

/// <summary>
/// Nhiệm vụ: Định nghĩa thực thể CSDL (Entity) cho GiaoViec.
/// </summary>
namespace HRM.Domain.Entities
{
    public class GiaoViec : ThucTheCoSo
    {
        public Guid NguoiGiaoViecId { get; set; }
        public Guid NguoiNhanViecId { get; set; }
        public Guid? DuAnId { get; set; }
        public string TieuDe { get; set; } = string.Empty;
        public string MoTa { get; set; } = string.Empty;
        public DateTime NgayBatDau { get; set; }
        public DateTime NgayHanChot { get; set; }
        public DateTime? NgayHoanThanh { get; set; }
        public TrangThaiViec TrangThaiViec { get; set; } = TrangThaiViec.ChuaNhan; // Mặc định: Chưa nhận
        public MucDoUuTien MucDoUuTien { get; set; }
        public int? DiemDanhGia { get; set; } // Điểm đánh giá (1-5) - nullable cho đến khi được đánh giá
        public string? NhanXetPM { get; set; } // Nhận xét từ PM khi duyệt/đóng task
        public byte[]? BaoCaoKetQuaNen { get; set; } // Mảng byte nén GZip chứa báo cáo/kết quả thực hiện chi tiết của nhân viên
        
        public NhanVien? NguoiGiaoViec { get; set; }
        public NhanVien? NguoiNhanViec { get; set; }
        public DuAn? DuAn { get; set; }
        
        public ICollection<TepDinhKem> TepDinhKems { get; set; } = new List<TepDinhKem>();
    }
}


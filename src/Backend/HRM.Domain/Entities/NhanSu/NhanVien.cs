using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using HRM.Domain.Enums;

/// <summary>
/// Nhiệm vụ: Định nghĩa thực thể CSDL (Entity) cho NhanVien.
/// </summary>
namespace HRM.Domain.Entities
{
    public class NhanVien : ThucTheCoSo
    {
        public Guid TaiKhoanId { get; set; }
        public Guid? PhongBanId { get; set; }
        public Guid ChucVuId { get; set; }
        
        /// <summary>
        /// Số thứ tự tự động (dùng để generate MaNhanVien)
        /// Auto-generated từ Database Sequence MaNhanVienSeq
        /// </summary>
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int SoThuTu { get; set; }
        
        public string MaNhanVien { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public DateTime NgaySinh { get; set; }
        public GioiTinh GioiTinh { get; set; }
        public string SoDienThoai { get; set; } = string.Empty;
        public string DiaChi { get; set; } = string.Empty;
        public string? QueQuan { get; set; } // Quê quán
        public string? TrinhDoHocVan { get; set; } // Trình độ học vấn (Cấp 1, Cấp 2, Cấp 3, Trung cấp, Cao đẳng, Đại học, Thạc sĩ, Tiến sĩ)
        public string? CCCD { get; set; } // Căn cước công dân
        public string? DanToc { get; set; } // Dân tộc
        public string? AnhDaiDien { get; set; }
        public string? AnhTheNhanVien { get; set; } // Ảnh thẻ nhân viên
        public DateTime NgayVaoLam { get; set; }
        public TrangThaiLamViec TrangThaiLamViec { get; set; }
        public decimal? LuongCoBan { get; set; }
        public Guid? QuanLyTrucTiepId { get; set; }
        
        public TaiKhoan? TaiKhoan { get; set; }
        public PhongBan? PhongBan { get; set; }
        public ChucVu? ChucVu { get; set; }
        public NhanVien? QuanLyTrucTiep { get; set; }
        
        public ICollection<NhanVien> NhanVienCapDuois { get; set; } = new List<NhanVien>();
        public ICollection<PhongBan> QuanLyPhongBans { get; set; } = new List<PhongBan>();
        public ICollection<ChamCong> ChamCongs { get; set; } = new List<ChamCong>();
        public ICollection<DonTu> DonTus { get; set; } = new List<DonTu>();
        public ICollection<DonTu> DonTuDaDuyet { get; set; } = new List<DonTu>();
        public ICollection<GiaoViec> ViecDaGiao { get; set; } = new List<GiaoViec>();
        public ICollection<GiaoViec> ViecDuocGiao { get; set; } = new List<GiaoViec>();
        public ICollection<PhongHop> PhongHops { get; set; } = new List<PhongHop>();
        public ICollection<ThongBaoNguoiNhan> ThongBaoNguoiNhans { get; set; } = new List<ThongBaoNguoiNhan>();
        public ICollection<ThanhVienDuAn> ThanhVienDuAns { get; set; } = new List<ThanhVienDuAn>();
    }
}


using System;
using System.Collections.Generic;
using HRM.Domain.Enums;

/// <summary>
/// Nhiệm vụ: Định nghĩa thực thể CSDL (Entity) cho DuAn.
/// </summary>
namespace HRM.Domain.Entities
{
    public class DuAn : ThucTheCoSo
    {
        public string TenDuAn { get; set; } = string.Empty;
        public string MoTa { get; set; } = string.Empty;
        public DateTime NgayBatDau { get; set; }
        public DateTime? NgayKetThucDuKien { get; set; }
        public DateTime? NgayKetThucThucTe { get; set; }
        public TrangThaiDuAn TrangThaiDuAn { get; set; } = TrangThaiDuAn.KhoiTao;
        
        //  NEW: Authorization & Visibility
        public Guid? NguoiTaoId { get; set; }
        public LoaiDuAn LoaiDuAn { get; set; } = LoaiDuAn.Private;

        // Navigation properties
        public NhanVien? NguoiTao { get; set; }
        public ICollection<ThanhVienDuAn> ThanhVienDuAns { get; set; } = new List<ThanhVienDuAn>();
        public ICollection<GiaoViec> GiaoViecs { get; set; } = new List<GiaoViec>();
    }
}



using System;

/// <summary>
/// Nhiệm vụ: Định nghĩa thực thể CSDL (Entity) cho ThanhVienCuocTroChuyen.
/// </summary>
namespace HRM.Domain.Entities
{
    public class ThanhVienCuocTroChuyen : ThucTheCoSo
    {
        public Guid CuocTroChuyenId { get; set; }
        public Guid TaiKhoanId { get; set; }  // Store TaiKhoanId (works for both Admin and Employee)
        public int VaiTroThanhVien { get; set; } // 1: Admin, 2: Member
        public DateTime? NgayRoiDi { get; set; }
        
        public CuocTroChuyen? CuocTroChuyen { get; set; }
        public TaiKhoan? TaiKhoan { get; set; }
    }
}


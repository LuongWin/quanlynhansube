using System;

/// <summary>
/// Nhiệm vụ: Định nghĩa thực thể CSDL (Entity) cho RefreshToken.
/// </summary>
namespace HRM.Domain.Entities
{
    public class RefreshToken : ThucTheCoSo
    {
        public Guid TaiKhoanId { get; set; }
        public string Token { get; set; } = string.Empty;
        public DateTime NgayHetHan { get; set; }
        public DateTime? NgayThuHoi { get; set; }
        public string? LyDoThuHoi { get; set; }
        public string? DaThayTheBoiToken { get; set; }
        
        public TaiKhoan? TaiKhoan { get; set; }
    }
}


using System;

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


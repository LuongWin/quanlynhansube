using System;

namespace HRM.Domain.Entities
{
    public class TaiKhoan_VaiTro
    {
        public Guid TaiKhoanId { get; set; }
        public Guid VaiTroId { get; set; }
        
        public TaiKhoan? TaiKhoan { get; set; }
        public VaiTro? VaiTro { get; set; }
    }
}


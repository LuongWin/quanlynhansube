using System;
using System.Collections.Generic;

namespace HRM.Application.Events
{
    public class ThanhVienDuAnMoiEvent
    {
        public Guid DuAnId { get; set; }
        public string TenDuAn { get; set; } = string.Empty;
        public List<Guid> NhanVienIds { get; set; } = new List<Guid>();
        public Guid? NguoiThemId { get; set; }
    }
}


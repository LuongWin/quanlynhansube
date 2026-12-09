using System;
using System.Collections.Generic;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn ThanhVienDuAnMoiEvent trong hệ thống HRM.
/// </summary>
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


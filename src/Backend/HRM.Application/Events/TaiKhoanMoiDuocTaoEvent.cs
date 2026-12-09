/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn TaiKhoanMoiDuocTaoEvent trong hệ thống HRM.
/// </summary>
namespace HRM.Application.Events
{
    public class TaiKhoanMoiDuocTaoEvent
    {
        public string Email { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public string TenDangNhap { get; set; } = string.Empty;
        public string MatKhau { get; set; } = string.Empty;
    }
}


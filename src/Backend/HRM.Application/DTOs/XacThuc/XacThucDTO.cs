using System.ComponentModel.DataAnnotations;

/// <summary>
/// NHIỆM VỤ FILE: Chứa toàn bộ các DTO phục vụ phân hệ Xác Thực & Bảo Mật (Authentication).
/// Bao gồm: DTO Đăng nhập, Đổi mật khẩu, Quên mật khẩu / Gửi OTP, Cấp mới Token (Refresh Token).
/// </summary>
namespace HRM.Application.DTOs.XacThuc
{
public class DangNhapRequest
    {
        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
        public string TenDangNhap { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        public string MatKhau { get; set; } = string.Empty;

        public bool GhiNhoDangNhap { get; set; }
    }

public class DangNhapResponse
    {
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public string? TaiKhoanId { get; set; }
        public string? NhanVienId { get; set; }
        public string HoTen { get; set; } = string.Empty;
        public string VaiTro { get; set; } = string.Empty;
        public string? PhongBanId { get; set; }
        public string? TenPhongBan { get; set; }
        public DateTime ThoiGianHetHan { get; set; }
    }

public class DatLaiMatKhauRequest
    {
        [Required(ErrorMessage = "Email không được để trống")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mã xác thực (OTP) không được để trống")]
        public string Otp { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mật khẩu mới không được để trống")]
        [MinLength(8, ErrorMessage = "Mật khẩu mới phải dài ít nhất 8 ký tự.")]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[\W_]).{8,}$", 
            ErrorMessage = "Mật khẩu mới phải chứa ít nhất 1 chữ hoa, 1 chữ thường, 1 số và 1 ký tự đặc biệt.")]
        public string MatKhauMoi { get; set; } = string.Empty;
    }

public class GoogleLoginRequest
    {
        [Required(ErrorMessage = "IdToken là bắt buộc.")]
        public string IdToken { get; set; } = string.Empty;
        
        public bool GhiNhoDangNhap { get; set; } = false;
    }

public class QuenMatKhauRequest
    {
        [Required(ErrorMessage = "Email không được để trống")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = string.Empty;
    }
}


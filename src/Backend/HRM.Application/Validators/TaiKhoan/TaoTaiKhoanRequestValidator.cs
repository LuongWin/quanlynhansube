using FluentValidation;
using HRM.Application.DTOs.TaiKhoan;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn TaoTaiKhoanRequestValidator trong hệ thống HRM.
/// </summary>
namespace HRM.Application.Validators.TaiKhoan
{
    public class TaoTaiKhoanRequestValidator : AbstractValidator<TaoTaiKhoanRequest>
    {
        public TaoTaiKhoanRequestValidator()
        {
            RuleFor(x => x.TenDangNhap)
                .NotEmpty().WithMessage("Tên đăng nhập không được để trống.")
                .MinimumLength(5).WithMessage("Tên đăng nhập phải có ít nhất 5 ký tự.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email không được để trống.")
                .EmailAddress().WithMessage("Email không hợp lệ.");

            RuleFor(x => x.MatKhau)
                .NotEmpty().WithMessage("Mật khẩu không được để trống.")
                .MinimumLength(8).WithMessage("Mật khẩu phải dài ít nhất 8 ký tự.")
                .Matches(@"[A-Z]").WithMessage("Mật khẩu phải chứa ít nhất 1 chữ cái viết hoa.")
                .Matches(@"[a-z]").WithMessage("Mật khẩu phải chứa ít nhất 1 chữ cái viết thường.")
                .Matches(@"\d").WithMessage("Mật khẩu phải chứa ít nhất 1 chữ số.")
                .Matches(@"[\W_]").WithMessage("Mật khẩu phải chứa ít nhất 1 ký tự đặc biệt.");
        }
    }
}


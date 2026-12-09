using FluentValidation;
using HRM.Application.DTOs.TaiKhoan;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn DoiMatKhauRequestValidator trong hệ thống HRM.
/// </summary>
namespace HRM.Application.Validators.TaiKhoan
{
    public class DoiMatKhauRequestValidator : AbstractValidator<DoiMatKhauRequest>
    {
        public DoiMatKhauRequestValidator()
        {
            RuleFor(x => x.MatKhauCu)
                .NotEmpty().WithMessage("Mật khẩu cũ không được để trống.");

            RuleFor(x => x.MatKhauMoi)
                .NotEmpty().WithMessage("Mật khẩu mới không được để trống.")
                .MinimumLength(8).WithMessage("Mật khẩu mới phải dài ít nhất 8 ký tự.")
                .Matches(@"[A-Z]").WithMessage("Mật khẩu mới phải chứa ít nhất 1 chữ cái viết hoa.")
                .Matches(@"[a-z]").WithMessage("Mật khẩu mới phải chứa ít nhất 1 chữ cái viết thường.")
                .Matches(@"\d").WithMessage("Mật khẩu mới phải chứa ít nhất 1 chữ số.")
                .Matches(@"[\W_]").WithMessage("Mật khẩu mới phải chứa ít nhất 1 ký tự đặc biệt.");
        }
    }
}


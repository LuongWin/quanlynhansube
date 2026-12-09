using FluentValidation;
using HRM.Application.DTOs.ChucVu;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn ChucVuValidators trong hệ thống HRM.
/// </summary>
namespace HRM.Application.Validators.ChucVu
{
    public class TaoChucVuRequestValidator : AbstractValidator<TaoChucVuRequest>
    {
        public TaoChucVuRequestValidator()
        {
            RuleFor(x => x.MaChucVu)
                .NotEmpty().WithMessage("Mã chức vụ không được để trống")
                .MaximumLength(20).WithMessage("Mã chức vụ không vượt quá 20 ký tự");

            RuleFor(x => x.TenChucVu)
                .NotEmpty().WithMessage("Tên chức vụ không được để trống")
                .MaximumLength(100).WithMessage("Tên chức vụ không vượt quá 100 ký tự");
        }
    }

    public class CapNhatChucVuRequestValidator : AbstractValidator<CapNhatChucVuRequest>
    {
        public CapNhatChucVuRequestValidator()
        {
            RuleFor(x => x.TenChucVu)
                .NotEmpty().WithMessage("Tên chức vụ không được để trống")
                .MaximumLength(100).WithMessage("Tên chức vụ không vượt quá 100 ký tự");
        }
    }
}


using FluentValidation;
using HRM.Application.DTOs.PhongBan;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn PhongBanValidators trong hệ thống HRM.
/// </summary>
namespace HRM.Application.Validators.PhongBan
{
    public class TaoPhongBanRequestValidator : AbstractValidator<TaoPhongBanRequest>
    {
        public TaoPhongBanRequestValidator()
        {
            RuleFor(x => x.MaPhongBan)
                .NotEmpty().WithMessage("Mã phòng ban không được để trống")
                .MaximumLength(20).WithMessage("Mã phòng ban không vượt quá 20 ký tự");

            RuleFor(x => x.TenPhongBan)
                .NotEmpty().WithMessage("Tên phòng ban không được để trống")
                .MaximumLength(100).WithMessage("Tên phòng ban không vượt quá 100 ký tự");
        }
    }

    public class CapNhatPhongBanRequestValidator : AbstractValidator<CapNhatPhongBanRequest>
    {
        public CapNhatPhongBanRequestValidator()
        {
            RuleFor(x => x.TenPhongBan)
                .NotEmpty().WithMessage("Tên phòng ban không được để trống")
                .MaximumLength(100).WithMessage("Tên phòng ban không vượt quá 100 ký tự");
        }
    }
}


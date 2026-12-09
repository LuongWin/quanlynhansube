using FluentValidation;
using HRM.Application.DTOs.NhanVien;
using System;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn TaoNhanVienRequestValidator trong hệ thống HRM.
/// </summary>
namespace HRM.Application.Validators.NhanVien
{
    public class TaoNhanVienRequestValidator : AbstractValidator<TaoNhanVienRequest>
    {
        public TaoNhanVienRequestValidator()
        {
            RuleFor(x => x.TenDangNhap)
                .NotEmpty().WithMessage("Vui lòng nhập tên đăng nhập.")
                .Length(3, 50).WithMessage("Tên đăng nhập phải từ 3 đến 50 ký tự.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Vui lòng nhập Email.")
                .EmailAddress().WithMessage("Email không hợp lệ.");

            RuleFor(x => x.MatKhau)
                .MinimumLength(6).WithMessage("Mật khẩu phải dài ít nhất 6 ký tự.")
                .When(x => !string.IsNullOrEmpty(x.MatKhau));

            RuleFor(x => x.HoTen)
                .NotEmpty().WithMessage("Vui lòng nhập họ tên.")
                .MaximumLength(150).WithMessage("Họ tên không được vượt quá 150 ký tự.");

            RuleFor(x => x.NgaySinh)
                .NotEmpty().WithMessage("Vui lòng nhập ngày sinh.")
                .Must(BeAtLeast18YearsOld).WithMessage("Nhân viên phải đủ 18 tuổi.");

            RuleFor(x => x.GioiTinh)
                .NotEmpty().WithMessage("Vui lòng chọn giới tính.");

            RuleFor(x => x.SoDienThoai)
                .MaximumLength(20).WithMessage("Số điện thoại không được vượt quá 20 ký tự.")
                .Matches(@"^(0[3|5|7|8|9])+([0-9]{8})\b").WithMessage("Số điện thoại không hợp lệ.")
                .When(x => !string.IsNullOrEmpty(x.SoDienThoai));

            RuleFor(x => x.CCCD)
                .Matches(@"^\d{9,12}$").WithMessage("CCCD phải là số từ 9-12 chữ số.")
                .When(x => !string.IsNullOrEmpty(x.CCCD));
        }

        /// <summary>
        /// Hàm tiện ích nội bộ: BeAtLeast18YearsOld
        /// </summary>
        private bool BeAtLeast18YearsOld(DateTime ngaySinh)
        {
            if (ngaySinh == default) return false;
            var age = DateTime.Today.Year - ngaySinh.Year;
            if (ngaySinh.Date > DateTime.Today.AddYears(-age)) age--;
            return age >= 18;
        }
    }
}


using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HRM.Application.DTOs.TaiKhoan;

/// <summary>
/// Nhiệm vụ: Định nghĩa giao diện hợp đồng (Interface) cho ITaiKhoanService.
/// </summary>
namespace HRM.Application.Interfaces.Services
{
    public interface ITaiKhoanService
    {
        /// <summary>
        /// Tạo tài khoản mới
        /// </summary>
        Task<TaoTaiKhoanResponse> TaoTaiKhoanAsync(TaoTaiKhoanRequest request, string currentUserRole);

        /// <summary>
        /// Lấy chi tiết tài khoản theo ID
        /// </summary>
        Task<TaiKhoanChiTietResponse> LayChiTietTaiKhoanAsync(Guid taiKhoanId);

        /// <summary>
        /// Lấy danh sách tất cả tài khoản
        /// </summary>
        Task<IEnumerable<DanhSachTaiKhoanResponse>> LayDanhSachTaiKhoanAsync();

        /// <summary>
        /// Sửa thông tin tài khoản
        /// </summary>
        Task<SuaTaiKhoanResponse> SuaTaiKhoanAsync(Guid taiKhoanId, SuaTaiKhoanRequest request, string currentUserRole);

        /// <summary>
        /// Xóa tài khoản (soft delete)
        /// </summary>
        Task<XoaTaiKhoanResponse> XoaTaiKhoanAsync(Guid taiKhoanId, string currentUserRole);

        /// <summary>
        /// Đổi mật khẩu (người dùng đăng nhập đổi mật khẩu của chính mình)
        /// </summary>
        Task<DoiMatKhauResponse> DoiMatKhauAsync(Guid taiKhoanId, DoiMatKhauRequest request);

        /// <summary>
        /// Reset mật khẩu (admin reset cho tài khoản khác)
        /// </summary>
        Task<TaoTaiKhoanResponse> ResetMatKhauAsync(Guid taiKhoanId, string newPassword, string currentUserRole);
    }
}


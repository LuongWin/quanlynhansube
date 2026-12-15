using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HRM.Application.DTOs.TaiKhoan;

namespace HRM.Application.Interfaces.Services
{
    public interface ITaiKhoanService
    {
        Task<TaoTaiKhoanResponse> TaoTaiKhoanAsync(TaoTaiKhoanRequest request, string currentUserRole);

        Task<TaiKhoanChiTietResponse> LayChiTietTaiKhoanAsync(Guid taiKhoanId);

        Task<IEnumerable<DanhSachTaiKhoanResponse>> LayDanhSachTaiKhoanAsync();

        Task<SuaTaiKhoanResponse> SuaTaiKhoanAsync(Guid taiKhoanId, SuaTaiKhoanRequest request, string currentUserRole);

        Task<XoaTaiKhoanResponse> XoaTaiKhoanAsync(Guid taiKhoanId, string currentUserRole);

        Task<DoiMatKhauResponse> DoiMatKhauAsync(Guid taiKhoanId, DoiMatKhauRequest request);

        Task<TaoTaiKhoanResponse> ResetMatKhauAsync(Guid taiKhoanId, string newPassword, string currentUserRole);
    }
}


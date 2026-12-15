using HRM.Application.Interfaces.Services;
using HRM.Application.Services;
using Microsoft.AspNetCore.Authorization;

namespace HRM.Api.BaoMat;

public static class DangKyPhanQuyen
{
    public static IServiceCollection ThemPhanQuyen(this IServiceCollection dichVu)
    {
        dichVu.AddAuthorization(cauHinh =>
        {
            cauHinh.AddPolicy(YeuCauTaiKhoan.DANG_HOAT_DONG, p => p.RequireAuthenticatedUser()
                .AddRequirements(new YeuCauTaiKhoan(false)));
            cauHinh.AddPolicy(YeuCauTaiKhoan.QUAN_TRI_QUYEN, p => p.RequireAuthenticatedUser()
                .AddRequirements(new YeuCauTaiKhoan(true)));
        });
        dichVu.AddScoped<IPhanQuyenService, PhanQuyenService>();
        dichVu.AddScoped<DongBoQuyenDuAnService>();
        dichVu.AddScoped<QuanLyQuyenService>();
        dichVu.AddScoped<QuanLyQuyenDuAnService>();
        dichVu.AddScoped<IAuthorizationHandler, XuLyYeuCauTaiKhoan>();
        dichVu.AddSingleton<IAuthorizationPolicyProvider, CungCapChinhSachQuyen>();
        dichVu.AddScoped<IAuthorizationHandler, XuLyYeuCauQuyen>();
        return dichVu;
    }
}

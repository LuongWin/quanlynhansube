using HRM.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;

namespace HRM.Api.BaoMat;

public sealed record YeuCauTaiKhoan(bool CanQuanTri) : IAuthorizationRequirement
{
    public const string DANG_HOAT_DONG = "TaiKhoanDangHoatDong";
    public const string QUAN_TRI_QUYEN = "QuanTriPhanQuyen";
}

public sealed class XuLyYeuCauTaiKhoan(IPhanQuyenService phanQuyen, IHttpContextAccessor nguCanh)
    : AuthorizationHandler<YeuCauTaiKhoan>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext nguCanhQuyen, YeuCauTaiKhoan yeuCau)
    {
        if (nguCanhQuyen.User.Identity?.IsAuthenticated != true) return;
        var huy = nguCanh.HttpContext?.RequestAborted ?? CancellationToken.None;
        var hopLe = yeuCau.CanQuanTri
            ? await phanQuyen.LaQuanTriPhanQuyenAsync(huy)
            : await phanQuyen.TaiKhoanHoatDongAsync(huy);
        if (hopLe) nguCanhQuyen.Succeed(yeuCau);
    }
}

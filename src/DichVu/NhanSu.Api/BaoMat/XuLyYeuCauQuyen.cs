using HRM.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;

namespace HRM.Api.BaoMat;

public sealed class XuLyYeuCauQuyen(IPhanQuyenService phanQuyen, IHttpContextAccessor nguCanh)
    : AuthorizationHandler<YeuCauQuyen>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext nguCanhQuyen, YeuCauQuyen yeuCau)
    {
        if (nguCanhQuyen.User.Identity?.IsAuthenticated != true) return;
        if (await phanQuyen.CoQuyenAsync(yeuCau.MaChucNang, yeuCau.HoatDong,
            nguCanh.HttpContext?.RequestAborted ?? CancellationToken.None))
            nguCanhQuyen.Succeed(yeuCau);
    }
}

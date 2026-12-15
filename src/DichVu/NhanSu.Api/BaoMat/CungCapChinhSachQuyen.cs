using System.Globalization;
using HRM.Application.Constants;
using HRM.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace HRM.Api.BaoMat;

public sealed class CungCapChinhSachQuyen(IOptions<AuthorizationOptions> cauHinh)
    : DefaultAuthorizationPolicyProvider(cauHinh)
{
    public override Task<AuthorizationPolicy?> GetPolicyAsync(string tenChinhSach)
    {
        if (!tenChinhSach.StartsWith(YeuCauQuyenAttribute.TIEN_TO, StringComparison.Ordinal))
            return base.GetPolicyAsync(tenChinhSach);

        var cacPhan = tenChinhSach[YeuCauQuyenAttribute.TIEN_TO.Length..].Split(':');
        var chinhSach = new AuthorizationPolicyBuilder().RequireAuthenticatedUser();
        if (cacPhan.Length == 2 && int.TryParse(cacPhan[1], NumberStyles.None, CultureInfo.InvariantCulture, out var maHoatDong) &&
            DanhMucChucNang.HoTro(cacPhan[0], (HoatDong)maHoatDong))
            chinhSach.AddRequirements(new YeuCauQuyen(cacPhan[0], (HoatDong)maHoatDong));
        else
            chinhSach.RequireAssertion(_ => false);

        return Task.FromResult<AuthorizationPolicy?>(chinhSach.Build());
    }
}

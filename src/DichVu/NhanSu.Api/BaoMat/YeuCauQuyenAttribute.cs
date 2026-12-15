using System.Globalization;
using HRM.Domain.Enums;
using Microsoft.AspNetCore.Authorization;

namespace HRM.Api.BaoMat;

public sealed class YeuCauQuyenAttribute : AuthorizeAttribute
{
    public const string TIEN_TO = "Quyen:";

    public YeuCauQuyenAttribute(string maChucNang, HoatDong hoatDong)
    {
        Policy = $"{TIEN_TO}{maChucNang}:{((int)hoatDong).ToString(CultureInfo.InvariantCulture)}";
    }
}

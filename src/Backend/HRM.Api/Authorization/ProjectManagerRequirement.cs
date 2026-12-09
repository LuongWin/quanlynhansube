using Microsoft.AspNetCore.Authorization;

/// <summary>
/// Nhiệm vụ: Bộ kiểm tra phân quyền truy cập tùy chỉnh cho ProjectManagerRequirement.
/// </summary>
namespace HRM.Api.Authorization
{
    public class ProjectManagerRequirement : IAuthorizationRequirement
    {
    }
}


using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using HRM.Api.Authorization;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn AuthorizationExtensions trong hệ thống HRM.
/// </summary>
namespace HRM.Api.Extensions
{
    /// <summary>
    /// Extension methods để register custom authorization handlers
    /// </summary>
    public static class AuthorizationExtensions
    {
        public static IServiceCollection AddCustomAuthorization(this IServiceCollection services)
        {
            // Đăng ký các bộ xử lý phân quyền tùy chỉnh
            services.AddScoped<IAuthorizationHandler, ProjectManagerAuthorizationHandler>();
            services.AddScoped<IAuthorizationHandler, DuAnAccessAuthorizationHandler>();
            services.AddScoped<IAuthorizationHandler, DuAnPMAuthorizationHandler>();

            // Add authorization policies
            services.AddAuthorization(options =>
            {
                options.AddPolicy("ProjectManager", policy =>
                    policy.Requirements.Add(new ProjectManagerRequirement()));

                options.AddPolicy("DuAnMember", policy =>
                    policy.Requirements.Add(new RequireDuAnMemberRequirement()));

                options.AddPolicy("DuAnPM", policy =>
                    policy.Requirements.Add(new RequireDuAnPMRequirement()));
            });

            return services;
        }
    }
}



using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using HRM.Application.Interfaces;
using HRM.Domain.Entities;
using HRM.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

/// <summary>
/// Nhiệm vụ: Bộ kiểm tra phân quyền truy cập tùy chỉnh cho ProjectManagerAuthorizationHandler.
/// </summary>
namespace HRM.Api.Authorization
{
    public class ProjectManagerAuthorizationHandler : AuthorizationHandler<ProjectManagerRequirement, Guid>
    {
        private readonly IDonViCongViec _donViCongViec;

        public ProjectManagerAuthorizationHandler(IDonViCongViec donViCongViec)
        {
            _donViCongViec = donViCongViec;
        }

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, ProjectManagerRequirement requirement, Guid duAnId)
        {
            var user = context.User;
            if (user == null || !user.Identity!.IsAuthenticated)
            {
                return;
            }

            // Chỉ Quản trị viên tối cao (Admin) hoặc Giám đốc (Director) mới có quyền bypass toàn bộ dự án
            var isSystemAdmin = user.Claims.Any(c => c.Type == ClaimTypes.Role && 
                (c.Value.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                 c.Value.Equals("ADMIN", StringComparison.OrdinalIgnoreCase) ||
                 c.Value.Equals("Director", StringComparison.OrdinalIgnoreCase) ||
                 c.Value.Equals("DIRECTOR", StringComparison.OrdinalIgnoreCase) ||
                 c.Value.Contains("Quản trị", StringComparison.OrdinalIgnoreCase) ||
                 c.Value.Contains("Giám đốc", StringComparison.OrdinalIgnoreCase)));

            if (isSystemAdmin)
            {
                context.Succeed(requirement);
                return;
            }

            var userIdStr = user.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier || c.Type == "sub")?.Value;
            if (!string.IsNullOrEmpty(userIdStr) && Guid.TryParse(userIdStr, out var userId))
            {
                var duAn = await _donViCongViec.Repository<DuAn>().GetByIdAsync(duAnId);
                if (duAn != null && duAn.NguoiTaoId == userId)
                {
                    context.Succeed(requirement);
                    return;
                }
            }

            var empIdClaim = user.Claims.FirstOrDefault(c => c.Type == "NhanVienId" || c.Type == "EmployeeId")?.Value;
            if (string.IsNullOrEmpty(empIdClaim) || !Guid.TryParse(empIdClaim, out var empId))
            {
                return;
            }

            var tvRepo = _donViCongViec.Repository<ThanhVienDuAn>();
            // Verify if user is PM or TeamLead of this project
            var tvs = await tvRepo.GetAsync(x => x.DuAnId == duAnId && x.NhanVienId == empId && !x.DaXoa);
            var thanhVien = tvs.FirstOrDefault();

            if (thanhVien != null && (thanhVien.VaiTro == VaiTroDuAn.PM || thanhVien.VaiTro == VaiTroDuAn.TeamLead))
            {
                context.Succeed(requirement);
            }
        }
    }
}


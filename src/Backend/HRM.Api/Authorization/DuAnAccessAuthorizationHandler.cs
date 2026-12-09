using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using HRM.Application.Interfaces;
using HRM.Domain.Entities;
using HRM.Domain.Enums;
using System.Security.Claims;

/// <summary>
/// Nhiệm vụ: Bộ kiểm tra phân quyền truy cập tùy chỉnh cho DuAnAccessAuthorizationHandler.
/// </summary>
namespace HRM.Api.Authorization
{
    /// <summary>
    /// Handler để check quyền truy cập dự án (DuAn)
    /// - Private: Chỉ thành viên + Trưởng phòng
    /// - Public: Mọi người (nhưng quyền khác)
    /// </summary>
    public class RequireDuAnMemberRequirement : IAuthorizationRequirement
    {
    }

    public class RequireDuAnPMRequirement : IAuthorizationRequirement
    {
    }

    public class DuAnAccessAuthorizationHandler : AuthorizationHandler<RequireDuAnMemberRequirement>
    {
        private readonly IServiceProvider _serviceProvider;

        public DuAnAccessAuthorizationHandler(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            RequireDuAnMemberRequirement requirement)
        {
            // Lấy DuAnId từ route parameter
            var duAnIdClaim = context.Resource as string;
            if (duAnIdClaim == null || !Guid.TryParse(duAnIdClaim, out var duAnId))
            {
                context.Fail();
                return;
            }

            var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null || !Guid.TryParse(userIdClaim, out var userId))
            {
                context.Fail();
                return;
            }

            using (var scope = _serviceProvider.CreateScope())
            {
                var unitOfWork = scope.ServiceProvider.GetRequiredService<IDonViCongViec>();

                // Lấy dự án
                var duAn = await unitOfWork.Repository<DuAn>().GetByIdAsync(duAnId);
                if (duAn == null || duAn.DaXoa)
                {
                    context.Fail();
                    return;
                }

                // Public dự án: cho phép truy cập
                if (duAn.LoaiDuAn == LoaiDuAn.Public)
                {
                    context.Succeed(requirement);
                    return;
                }

                // Private dự án: check thành viên
                var members = await unitOfWork.Repository<ThanhVienDuAn>()
                    .GetAsync(m => m.DuAnId == duAnId && !m.DaXoa);

                bool isMember = members.Any(m => m.NhanVienId == userId);

                // Hoặc check nếu user là Trưởng phòng của dự án
                var nhanVien = await unitOfWork.Repository<NhanVien>().GetByIdAsync(userId);
                bool isTruongPhong = false;
                if (nhanVien?.PhongBanId != null)
                {
                    var phongBan = await unitOfWork.Repository<PhongBan>().GetByIdAsync(nhanVien.PhongBanId.Value);
                    isTruongPhong = phongBan?.TruongPhongId == userId;
                }

                if (isMember || isTruongPhong)
                {
                    context.Succeed(requirement);
                }
                else
                {
                    context.Fail();
                }
            }
        }
    }

    public class DuAnPMAuthorizationHandler : AuthorizationHandler<RequireDuAnPMRequirement>
    {
        private readonly IServiceProvider _serviceProvider;

        public DuAnPMAuthorizationHandler(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            RequireDuAnPMRequirement requirement)
        {
            // Lấy DuAnId từ route parameter
            var duAnIdClaim = context.Resource as string;
            if (duAnIdClaim == null || !Guid.TryParse(duAnIdClaim, out var duAnId))
            {
                context.Fail();
                return;
            }

            var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null || !Guid.TryParse(userIdClaim, out var userId))
            {
                context.Fail();
                return;
            }

            using (var scope = _serviceProvider.CreateScope())
            {
                var unitOfWork = scope.ServiceProvider.GetRequiredService<IDonViCongViec>();

                // Check: User có phải PM của dự án không?
                var pmMember = await unitOfWork.Repository<ThanhVienDuAn>()
                    .GetAsync(m => m.DuAnId == duAnId
                        && m.NhanVienId == userId
                        && m.VaiTro == VaiTroDuAn.PM
                        && !m.DaXoa);

                if (pmMember.Any())
                {
                    context.Succeed(requirement);
                }
                else
                {
                    context.Fail();
                }
            }
        }
    }
}


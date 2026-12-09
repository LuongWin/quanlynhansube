using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using HRM.Application.DTOs.Chung;
using HRM.Application.DTOs.DuAn;

/// <summary>
/// Nhiệm vụ: Định nghĩa giao diện hợp đồng (Interface) cho IDuAnService.
/// </summary>
namespace HRM.Application.Interfaces.Services
{
    public interface IDuAnService
    {
        Task<IEnumerable<DuAnDto>> LayDanhSachDuAnAsync(ClaimsPrincipal user);
        Task<DuAnDto> LayChiTietDuAnAsync(Guid id, ClaimsPrincipal user);
        Task<DuAnDto> TaoDuAnAsync(TaoDuAnRequest request, ClaimsPrincipal user);
        Task<DuAnDto> CapNhatDuAnAsync(Guid id, CapNhatDuAnRequest request, ClaimsPrincipal user);
        Task XoaDuAnAsync(Guid id, ClaimsPrincipal user);
        Task ThemThanhVienAsync(Guid duAnId, ThemThanhVienRequest request, ClaimsPrincipal user);
        Task XoaThanhVienAsync(Guid duAnId, Guid nhanVienId, ClaimsPrincipal user);
        Task<IEnumerable<ThanhVienDuAnDto>> LayDanhSachThanhVienAsync(Guid duAnId);
        Task CapNhatVaiTroThanhVienAsync(Guid duAnId, Guid nhanVienId, int vaiTroDuAn, ClaimsPrincipal user);
        Task<PhanTrangResponse<NhanVienCoTheThemDto>> LayDanhSachNhanVienCoTheThemAsync(Guid duAnId, string? search, int page, int pageSize);
    }
}


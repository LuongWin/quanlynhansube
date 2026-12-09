using System.Security.Claims;
using HRM.Application.Interfaces.Services;
using Microsoft.AspNetCore.Http;

/// <summary>
/// Nhiệm vụ: Thực thi logic nghiệp vụ xử lý cho phân hệ NguoiDungHienTaiService.
/// </summary>
namespace HRM.Infrastructure.Services;

public class NguoiDungHienTaiService : INguoiDungHienTaiService, ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public NguoiDungHienTaiService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? TaiKhoanId
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? _httpContextAccessor.HttpContext?.User?.FindFirst("sub")?.Value
                ?? _httpContextAccessor.HttpContext?.User?.FindFirst("TaiKhoanId")?.Value;
            return Guid.TryParse(value, out var id) ? id : null;
        }
    }

    public string? Email =>
        _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.Email)?.Value;

    public Guid? NhanVienId
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.User?.FindFirst("NhanVienId")?.Value;
            return Guid.TryParse(value, out var id) ? id : null;
        }
    }

    public string? TenDangNhap =>
        _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.Name)?.Value;

    public string? VaiTro =>
        _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.Role)?.Value;

    public List<string> DanhSachVaiTro =>
        _httpContextAccessor.HttpContext?.User?.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList() ?? new List<string>();

    public bool DaDangNhap =>
        _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated ?? false;

    public Guid? UserId => TaiKhoanId;
    public string? Username => TenDangNhap;
    public string? Role => VaiTro;
    public List<string> Roles => DanhSachVaiTro;
    public bool IsAuthenticated => DaDangNhap;
}

public class CurrentUserService : NguoiDungHienTaiService
{
    public CurrentUserService(IHttpContextAccessor httpContextAccessor) : base(httpContextAccessor) { }
}


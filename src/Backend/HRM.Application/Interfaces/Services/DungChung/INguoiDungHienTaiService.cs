/// <summary>
/// Nhiệm vụ: Định nghĩa giao diện hợp đồng (Interface) cho INguoiDungHienTaiService.
/// </summary>
namespace HRM.Application.Interfaces.Services;

public interface INguoiDungHienTaiService
{
    Guid? TaiKhoanId { get; }
    string? Email { get; }
    Guid? NhanVienId { get; }
    string? TenDangNhap { get; }
    string? VaiTro { get; }
    List<string> DanhSachVaiTro { get; }
    bool DaDangNhap { get; }
}

public interface ICurrentUserService : INguoiDungHienTaiService
{
    Guid? UserId => TaiKhoanId;
    string? Username => TenDangNhap;
    string? Role => VaiTro;
    List<string> Roles => DanhSachVaiTro;
    bool IsAuthenticated => DaDangNhap;
}


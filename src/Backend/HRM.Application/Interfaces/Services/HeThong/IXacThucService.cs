using HRM.Application.DTOs.XacThuc;

/// <summary>
/// Nhiệm vụ: Định nghĩa giao diện hợp đồng (Interface) cho IXacThucService.
/// </summary>
namespace HRM.Application.Interfaces.Services
{
    public interface IXacThucService
    {
        Task<DangNhapResponse> DangNhapAsync(DangNhapRequest request);
        Task<DangNhapResponse> DangNhapGoogleAsync(GoogleLoginRequest request);
        Task<DangNhapResponse> LamMoiTokenAsync(string refreshToken);
        Task DangXuatAsync(string accessToken, string refreshToken);
        Task QuenMatKhauAsync(QuenMatKhauRequest request);
        Task DatLaiMatKhauAsync(DatLaiMatKhauRequest request);
        Task DoiMatKhauAsync(Guid userId, HRM.Application.DTOs.TaiKhoan.DoiMatKhauRequest request);
    }
}


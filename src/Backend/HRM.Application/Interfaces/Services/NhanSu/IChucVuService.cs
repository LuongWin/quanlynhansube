using System;
using System.Threading.Tasks;
using HRM.Application.DTOs.ChucVu;
using HRM.Application.DTOs.Chung;

/// <summary>
/// Nhiệm vụ: Định nghĩa giao diện hợp đồng (Interface) cho IChucVuService.
/// </summary>
namespace HRM.Application.Interfaces.Services
{
    public interface IChucVuService
    {
        Task<PhanTrangResponse<ChucVuResponse>> LayDanhSachChucVuAsync(int trang = 1, int soLuong = 10, string? tuKhoa = null);
        Task<ChucVuResponse?> LayChucVuTheoIdAsync(Guid id);
        Task<ChucVuResponse> TaoChucVuAsync(TaoChucVuRequest request);
        Task<ChucVuResponse> CapNhatChucVuAsync(Guid id, CapNhatChucVuRequest request);
        Task<bool> XoaChucVuAsync(Guid id);
    }
}


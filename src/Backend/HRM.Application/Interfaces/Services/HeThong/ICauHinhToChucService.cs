using System.Collections.Generic;
using System.Threading.Tasks;
using HRM.Application.DTOs.HeThong;

/// <summary>
/// Nhiệm vụ: Định nghĩa giao diện hợp đồng (Interface) cho ICauHinhToChucService.
/// </summary>
namespace HRM.Application.Interfaces.Services
{
    public interface ICauHinhToChucService
    {
        Task<bool> DongBoQuanLyTrucTiepAsync();
        Task<List<LoiLogicToChucDto>> PhanTichLogicVaiTroAsync();
        Task<bool> DongBoVaiTroAsync(List<System.Guid> nhanVienIds);
    }
}


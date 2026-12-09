using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HRM.Application.DTOs.DonTu;

/// <summary>
/// Nhiệm vụ: Định nghĩa giao diện hợp đồng (Interface) cho IDonTuService.
/// </summary>
namespace HRM.Application.Interfaces.Services
{
    public interface IDonTuService
    {
        Task<DonTuResponse> TaoDonTuAsync(Guid nhanVienId, TaoDonTuRequest request);
        Task<DonTuResponse> DuyetDonTuAsync(Guid id, Guid nguoiDuyetId, DuyetDonTuRequest request);
        Task<bool> HuyDonTuAsync(Guid id, Guid nhanVienId);
        
        Task<IEnumerable<DonTuResponse>> LayDanhSachCuaToiAsync(Guid nhanVienId, int trang, int soLuong);
        Task<IEnumerable<DonTuResponse>> LayDanhSachChoToiDuyetAsync(Guid nguoiDuyetId, int trang, int soLuong);
    }
}


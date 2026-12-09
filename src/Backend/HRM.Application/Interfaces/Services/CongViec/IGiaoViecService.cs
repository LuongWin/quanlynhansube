using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HRM.Application.DTOs.GiaoViec;

/// <summary>
/// Nhiệm vụ: Định nghĩa giao diện hợp đồng (Interface) cho IGiaoViecService.
/// </summary>
namespace HRM.Application.Interfaces.Services
{
    public interface IGiaoViecService
    {
        Task<GiaoViecResponse> TaoGiaoViecAsync(Guid duAnId, Guid nguoiGiaoViecId, TaoGiaoViecRequest request);
        Task<IEnumerable<GiaoViecResponse>> LayDanhSachGiaoViecCuaToiAsync(Guid nhanVienId, int trang, int soLuong);
        Task<IEnumerable<GiaoViecResponse>> LayDanhSachGiaoViecDuAnAsync(Guid duAnId, int trang, int soLuong);
        Task<GiaoViecResponse> LayChiTietGiaoViecAsync(Guid giaoViecId);
        Task<GiaoViecResponse> CapNhatTrangThaiAsync(Guid giaoViecId, Guid nhanVienId, CapNhatTrangThaiRequest request);
        Task<GiaoViecResponse> DuyetVaDongTaskAsync(Guid giaoViecId, Guid pmId, DuyetVaDongTaskRequest request);
    }
}


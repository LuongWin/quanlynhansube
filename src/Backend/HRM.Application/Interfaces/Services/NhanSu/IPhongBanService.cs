using System;
using System.Threading.Tasks;
using HRM.Application.DTOs.Chung;
using HRM.Application.DTOs.PhongBan;
using HRM.Application.DTOs.NhanVien;

/// <summary>
/// Nhiệm vụ: Định nghĩa giao diện hợp đồng (Interface) cho IPhongBanService.
/// </summary>
namespace HRM.Application.Interfaces.Services
{
    public interface IPhongBanService
    {
        Task<PhanTrangResponse<PhongBanResponse>> LayDanhSachPhongBanAsync(int trang = 1, int soLuong = 10, string? tuKhoa = null);
        Task<PhongBanResponse?> LayPhongBanTheoIdAsync(Guid id);
        Task<PhanTrangResponse<NhanVienDto>> LayDanhSachNhanVienCuaPhongBanAsync(Guid phongBanId, int trang = 1, int soLuong = 10, string? tuKhoa = null);
        Task<PhongBanResponse> TaoPhongBanAsync(TaoPhongBanRequest request);
        Task<PhongBanResponse> CapNhatPhongBanAsync(Guid id, CapNhatPhongBanRequest request);
        Task<bool> XoaPhongBanAsync(Guid id);
    }
}


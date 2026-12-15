using System;
using System.Threading.Tasks;
using HRM.Application.DTOs.Chung;
using HRM.Application.DTOs.PhongBan;
using HRM.Application.DTOs.NhanVien;

namespace HRM.Application.Interfaces.Services
{
    public interface IPhongBanService
    {
        Task<IReadOnlyList<DanhMucPhongBanResponse>> LayDanhMucAsync(CancellationToken huy);
        Task<IReadOnlyList<UngVienTruongPhongResponse>> LayUngVienTruongPhongAsync(Guid? phongBanId, CancellationToken huy);
        Task<PhanTrangResponse<PhongBanResponse>> LayDanhSachPhongBanAsync(int trang = 1, int soLuong = 10, string? tuKhoa = null);
        Task<PhongBanResponse?> LayPhongBanTheoIdAsync(Guid id);
        Task<PhanTrangResponse<NhanVienDto>> LayDanhSachNhanVienCuaPhongBanAsync(Guid phongBanId, int trang = 1, int soLuong = 10, string? tuKhoa = null);
        Task<PhongBanResponse> TaoPhongBanAsync(TaoPhongBanRequest request);
        Task<PhongBanResponse> CapNhatPhongBanAsync(Guid id, CapNhatPhongBanRequest request);
        Task<bool> XoaPhongBanAsync(Guid id);
    }
}

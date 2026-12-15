using HRM.Application.DTOs.PhanQuyen;
using HRM.Domain.Enums;

namespace HRM.Application.Interfaces.Services;

public interface IPhanQuyenService
{
    Task<IReadOnlyList<QuyenHieuLuc>> LayQuyenHienTaiAsync(CancellationToken huy = default);
    Task<bool> CoQuyenAsync(string maChucNang, HoatDong hoatDong, CancellationToken huy = default);
    Task<PhamViNhanSuResponse> LayPhamViNhanSuAsync(CancellationToken huy = default);
    Task<bool> TaiKhoanHoatDongAsync(CancellationToken huy = default);
    Task<bool> LaQuanTriPhanQuyenAsync(CancellationToken huy = default);
}

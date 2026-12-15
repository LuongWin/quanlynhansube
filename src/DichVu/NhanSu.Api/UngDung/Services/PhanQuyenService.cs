using System.Data.Common;
using HRM.Application.Constants;
using HRM.Application.DTOs.PhanQuyen;
using HRM.Application.Exceptions;
using HRM.Application.Interfaces.Services;
using HRM.Domain.Enums;
using HRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HRM.Application.Services;

public sealed class PhanQuyenService(ApplicationDbContext duLieu, ICurrentUserService nguoiDung,
    ILogger<PhanQuyenService> nhatKy) : IPhanQuyenService
{
    public async Task<IReadOnlyList<QuyenHieuLuc>> LayQuyenHienTaiAsync(CancellationToken huy = default)
    {
        if (!nguoiDung.DaDangNhap || nguoiDung.TaiKhoanId is not Guid taiKhoanId || taiKhoanId == Guid.Empty)
            return Array.Empty<QuyenHieuLuc>();

        try
        {
            if (await duLieu.TaiKhoan.AsNoTracking().AnyAsync(t => t.Id == taiKhoanId &&
                t.LaAdminGoc && t.TrangThai && !t.DaXoa, huy))
            {
                // Tài khoản gốc không phụ thuộc ma trận của vai trò ADMIN.
                return DanhMucChucNang.HoatDongPhongBan.Select(h =>
                    new QuyenHieuLuc(DanhMucChucNang.PHONG_BAN, h)).ToArray();
            }
            var quyen = await (
                from taiKhoan in duLieu.TaiKhoan.AsNoTracking()
                join ganVaiTro in duLieu.TaiKhoan_VaiTro.AsNoTracking() on taiKhoan.Id equals ganVaiTro.TaiKhoanId
                join vaiTro in duLieu.VaiTro.AsNoTracking() on ganVaiTro.VaiTroId equals vaiTro.Id
                join capQuyen in duLieu.VaiTro_Quyen.AsNoTracking() on vaiTro.Id equals capQuyen.VaiTroId
                join chucNang in duLieu.ChucNang.AsNoTracking() on capQuyen.ChucNangId equals chucNang.Id
                where taiKhoan.Id == taiKhoanId && taiKhoan.TrangThai && !taiKhoan.DaXoa &&
                    !vaiTro.DaXoa && !chucNang.DaXoa
                select new QuyenHieuLuc(chucNang.MaChucNang, capQuyen.HoatDong)
            ).Distinct().ToListAsync(huy);

            // Hợp grant trước khi kiểm điều kiện Xem: hai vai trò có thể bổ sung quyền cho nhau.
            var hoTro = quyen.Where(q => DanhMucChucNang.HoTro(q.MaChucNang, q.HoatDong)).ToArray();
            var duocXem = hoTro.Where(q => q.HoatDong == HoatDong.Xem).Select(q => q.MaChucNang).ToHashSet();
            return hoTro.Where(q => duocXem.Contains(q.MaChucNang))
                .OrderBy(q => q.MaChucNang).ThenBy(q => q.HoatDong).ToArray();
        }
        catch (Exception loi) when (loi is DbException or TimeoutException)
        {
            nhatKy.LogError(loi, "Không đọc được quyền hiện tại từ database Nhân sự.");
            throw new LoiNghiepVuException(503, "Không thể xác nhận quyền truy cập. Vui lòng thử lại sau.");
        }
    }

    public async Task<bool> CoQuyenAsync(string maChucNang, HoatDong hoatDong, CancellationToken huy = default)
    {
        if (!DanhMucChucNang.HoTro(maChucNang, hoatDong)) return false;
        var quyen = await LayQuyenHienTaiAsync(huy);
        return quyen.Contains(new QuyenHieuLuc(maChucNang, hoatDong));
    }

    public async Task<PhamViNhanSuResponse> LayPhamViNhanSuAsync(CancellationToken huy = default)
    {
        if (!nguoiDung.DaDangNhap || nguoiDung.TaiKhoanId is not Guid id || id == Guid.Empty)
            return new(false, []);
        if (await duLieu.TaiKhoan.AsNoTracking().AnyAsync(t => t.Id == id && t.LaAdminGoc && t.TrangThai && !t.DaXoa, huy))
            return new(true, []);

        var vaiTro = await duLieu.TaiKhoan_VaiTro.AsNoTracking()
            .Where(g => g.TaiKhoanId == id && !g.TaiKhoan!.DaXoa && g.TaiKhoan.TrangThai && !g.VaiTro!.DaXoa)
            .Select(g => g.VaiTro!.MaVaiTro).ToListAsync(huy);
        if (vaiTro.Any(HangSoVaiTro.IsAdmin)) return new(true, []);
        if (!vaiTro.Contains(HangSoVaiTro.MANAGER)) return new(false, []);

        // Cùng phòng chưa đủ, quản lý phải đang phụ trách phòng này.
        var phong = await duLieu.PhongBan.AsNoTracking().Where(p => !p.DaXoa && p.TruongPhong != null &&
            !p.TruongPhong.DaXoa && p.TruongPhong.TrangThaiLamViec != TrangThaiLamViec.DaNghi &&
            p.TruongPhong.TaiKhoanId == id).Select(p => p.Id).ToArrayAsync(huy);
        return new(false, phong);
    }

    public Task<bool> TaiKhoanHoatDongAsync(CancellationToken huy = default) =>
        KiemTraTaiKhoanAsync(false, huy);

    public Task<bool> LaQuanTriPhanQuyenAsync(CancellationToken huy = default) =>
        KiemTraTaiKhoanAsync(true, huy);

    private async Task<bool> KiemTraTaiKhoanAsync(bool canQuanTri, CancellationToken huy)
    {
        if (!nguoiDung.DaDangNhap || nguoiDung.TaiKhoanId is not Guid taiKhoanId || taiKhoanId == Guid.Empty)
            return false;

        try
        {
            var taiKhoan = duLieu.TaiKhoan.AsNoTracking()
                .Where(t => t.Id == taiKhoanId && !t.DaXoa && t.TrangThai);
            if (canQuanTri)
                taiKhoan = taiKhoan.Where(t => t.LaAdminGoc || t.TaiKhoan_VaiTros.Any(g =>
                    !g.VaiTro!.DaXoa && g.VaiTro.MaVaiTro == HangSoVaiTro.ADMIN));
            return await taiKhoan.AnyAsync(huy);
        }
        catch (Exception loi) when (loi is DbException or TimeoutException)
        {
            nhatKy.LogError(loi, "Không xác minh được tài khoản từ database Nhân sự.");
            throw new LoiNghiepVuException(503, "Không thể xác nhận tài khoản. Vui lòng thử lại sau.");
        }
    }
}

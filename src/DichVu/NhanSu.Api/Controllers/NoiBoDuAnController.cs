using System.Security.Cryptography;
using System.Text;
using HRM.Application.Services;
using HRM.Domain.Enums;
using HRM.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NhanSuMoi.HopDong;

namespace NhanSu.Api.Controllers;

[ApiController, Authorize, Route("noi-bo/du-an")]
public sealed class NoiBoDuAnController(
    ApplicationDbContext duLieu,
    IConfiguration cauHinh,
    DongBoQuyenDuAnService dongBoQuyen) : ControllerBase
{
    private bool CoKhoaHopLe()
    {
        var khoa = cauHinh["LienService:KhoaDuAn"];
        return !string.IsNullOrEmpty(khoa) && CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(khoa)),
            SHA256.HashData(Encoding.UTF8.GetBytes(Request.Headers["X-Khoa-Dich-Vu"].ToString())));
    }

    private IQueryable<HRM.Domain.Entities.NhanVien> LayHoSo() => duLieu.NhanVien.AsNoTracking()
        .Where(n => !n.DaXoa && n.TrangThaiLamViec == TrangThaiLamViec.DangLamViec && n.TaiKhoan != null &&
            !n.TaiKhoan.DaXoa && n.TaiKhoan.TrangThai);

    private static IQueryable<NhanSuDuAnResponse> ChieuHoSo(IQueryable<HRM.Domain.Entities.NhanVien> danhSach) =>
        danhSach.Select(n => new NhanSuDuAnResponse(n.Id, n.MaNhanVien, n.HoTen,
            n.ChucVu == null ? "" : n.ChucVu.TenChucVu, n.PhongBan == null ? "" : n.PhongBan.TenPhongBan, n.AnhDaiDien));

    [HttpGet("dong-bo-quyen"), AllowAnonymous]
    public async Task<IActionResult> LaySnapshotQuyenAsync(CancellationToken huy)
    {
        if (!CoKhoaHopLe()) return Forbid();
        return Ok(await dongBoQuyen.TaoSnapshotAsync(huy));
    }

    [HttpGet("phong-ban/{id:guid}")]
    public async Task<IActionResult> LayPhongBanAsync(Guid id, CancellationToken huy)
    {
        if (!CoKhoaHopLe()) return Forbid();
        var pb = await duLieu.PhongBan.AsNoTracking()
            .Where(p => p.Id == id && !p.DaXoa)
            .Select(p => new PhongBanNoiBoResponse(p.Id, p.MaPhongBan, p.TenPhongBan, p.TruongPhongId))
            .SingleOrDefaultAsync(huy);
        return pb == null ? NotFound() : Ok(pb);
    }

    [HttpPost("tra-cuu")]
    public async Task<IActionResult> TraCuuAsync([FromBody] Guid[] nhanVienIds, CancellationToken huy)
    {
        if (!CoKhoaHopLe()) return Forbid();
        if (nhanVienIds.Length is < 1 or > 200 || nhanVienIds.Contains(Guid.Empty)) return BadRequest();
        return Ok(await ChieuHoSo(LayHoSo().Where(n => nhanVienIds.Contains(n.Id))).ToArrayAsync(huy));
    }

    [HttpPost("tim-kiem")]
    public async Task<IActionResult> TimKiemAsync(TimNhanSuDuAnRequest yeuCau, CancellationToken huy)
    {
        if (!CoKhoaHopLe()) return Forbid();
        if (yeuCau.Trang < 1 || yeuCau.Trang > 10000 || yeuCau.SoLuong is < 1 or > 100 ||
            yeuCau.LoaiTruIds == null || yeuCau.LoaiTruIds.Length > 1000 || yeuCau.TuKhoa?.Length > 250) return BadRequest();
        var danhSach = LayHoSo().Where(n => !yeuCau.LoaiTruIds.Contains(n.Id));
        var tuKhoa = yeuCau.TuKhoa?.Trim();
        if (!string.IsNullOrEmpty(tuKhoa)) danhSach = danhSach.Where(n => n.HoTen.Contains(tuKhoa) || n.MaNhanVien.Contains(tuKhoa));
        var tong = await danhSach.CountAsync(huy);
        return Ok(new TimNhanSuDuAnResponse(tong, yeuCau.Trang, yeuCau.SoLuong, (int)Math.Ceiling((double)tong / yeuCau.SoLuong),
            await ChieuHoSo(danhSach.OrderBy(n => n.HoTen).ThenBy(n => n.Id).Skip((yeuCau.Trang - 1) * yeuCau.SoLuong).Take(yeuCau.SoLuong)).ToArrayAsync(huy)));
    }
}

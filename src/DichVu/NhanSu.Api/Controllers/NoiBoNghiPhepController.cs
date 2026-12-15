using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using HRM.Domain.Enums;
using HRM.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NhanSuMoi.HopDong;

namespace NhanSu.Api.Controllers;

[ApiController, Authorize, Route("noi-bo/nghi-phep")]
public sealed class NoiBoNghiPhepController(ApplicationDbContext duLieu, IConfiguration cauHinh) : ControllerBase
{
    [HttpGet("nguoi-nop")]
    public async Task<IActionResult> LayNguoiNopAsync(CancellationToken huy)
    {
        var khoa = cauHinh["LienService:KhoaNghiPhep"];
        var khoaGui = Request.Headers["X-Khoa-Dich-Vu"].ToString();
        if (string.IsNullOrEmpty(khoa) || !CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(khoa)), SHA256.HashData(Encoding.UTF8.GetBytes(khoaGui))))
            return Forbid();
        if (!Guid.TryParse(User.FindFirstValue("NhanVienId"), out var nhanVienId) ||
            !Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var taiKhoanId))
            return Unauthorized();
        var nhanVien = await duLieu.NhanVien.AsNoTracking().Include(n => n.PhongBan)
            .Include(n => n.ChucVu).Include(n => n.TaiKhoan)
            .SingleOrDefaultAsync(n => n.Id == nhanVienId && n.TaiKhoanId == taiKhoanId, huy);
        if (nhanVien == null || nhanVien.DaXoa || nhanVien.TrangThaiLamViec != TrangThaiLamViec.DangLamViec ||
            nhanVien.TaiKhoan == null || nhanVien.TaiKhoan.DaXoa || !nhanVien.TaiKhoan.TrangThai)
            return StatusCode(422, new { message = "Hồ sơ nhân viên không còn hoạt động." });
        var nguoiDuyetId = nhanVien.QuanLyTrucTiepId ?? nhanVien.PhongBan?.TruongPhongId;
        if (!nguoiDuyetId.HasValue || nguoiDuyetId == nhanVienId)
            return StatusCode(422, new { message = "Chưa có người duyệt hợp lệ cho nhân viên." });
        var nguoiDuyet = await duLieu.NhanVien.AsNoTracking().Include(n => n.TaiKhoan)
            .SingleOrDefaultAsync(n => n.Id == nguoiDuyetId && !n.DaXoa && n.TrangThaiLamViec == TrangThaiLamViec.DangLamViec, huy);
        if (nguoiDuyet?.TaiKhoan == null || nguoiDuyet.TaiKhoan.DaXoa || !nguoiDuyet.TaiKhoan.TrangThai)
            return StatusCode(422, new { message = "Người duyệt không có tài khoản đang hoạt động." });
        var laTruongPhong = nhanVien.PhongBan?.TruongPhongId == nhanVien.Id ||
            await duLieu.PhongBan.AsNoTracking().AnyAsync(p => !p.DaXoa && p.TruongPhongId == nhanVien.Id, huy);
        var tenChucVu = nhanVien.ChucVu?.TenChucVu ?? "";
        var chucVuQuanLy = tenChucVu.Contains("Trưởng", StringComparison.OrdinalIgnoreCase) ||
            tenChucVu.Contains("Quản lý", StringComparison.OrdinalIgnoreCase) ||
            tenChucVu.Contains("Giám đốc", StringComparison.OrdinalIgnoreCase) ||
            tenChucVu.Contains("Leader", StringComparison.OrdinalIgnoreCase) ||
            tenChucVu.Contains("Manager", StringComparison.OrdinalIgnoreCase);
        var vaiTroQuanLy = User.IsInRole("MANAGER") || User.IsInRole("DIRECTOR") || User.IsInRole("ADMIN") ||
            User.FindAll(ClaimTypes.Role).Any(c =>
                c.Value.Contains("Quản lý", StringComparison.OrdinalIgnoreCase) ||
                c.Value.Contains("Trưởng phòng", StringComparison.OrdinalIgnoreCase) ||
                c.Value.Contains("Giám đốc", StringComparison.OrdinalIgnoreCase));
        var laQuanLy = laTruongPhong || chucVuQuanLy || vaiTroQuanLy;
        return Ok(new NguoiNopDonResponse(nhanVien.Id, taiKhoanId, nhanVien.MaNhanVien, nhanVien.HoTen,
            nhanVien.PhongBan?.TenPhongBan ?? "", nhanVien.ChucVu?.TenChucVu, laQuanLy,
            nguoiDuyet.Id, nguoiDuyet.TaiKhoanId, nguoiDuyet.HoTen));
    }
}

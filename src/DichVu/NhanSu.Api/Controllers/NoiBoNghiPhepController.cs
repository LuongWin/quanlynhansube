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

/// <summary>Cung cấp danh tính tối thiểu cho Nghỉ phép; route này không được mở qua Gateway.</summary>
[ApiController, Authorize, Route("noi-bo/nghi-phep")]
public sealed class NoiBoNghiPhepController(ApplicationDbContext duLieu, IConfiguration cauHinh) : ControllerBase
{
    /// <summary>Xác nhận hồ sơ đang hoạt động và người duyệt theo cơ cấu hiện tại cho chính người đăng nhập.</summary>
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
        var laQuanLy = User.IsInRole("MANAGER") || User.IsInRole("DIRECTOR") || User.IsInRole("ADMIN");
        return Ok(new NguoiNopDonResponse(nhanVien.Id, taiKhoanId, nhanVien.MaNhanVien, nhanVien.HoTen,
            nhanVien.PhongBan?.TenPhongBan ?? "", nhanVien.ChucVu?.TenChucVu, laQuanLy,
            nguoiDuyet.Id, nguoiDuyet.TaiKhoanId, nguoiDuyet.HoTen));
    }
}

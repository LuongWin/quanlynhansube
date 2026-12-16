using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using HRM.Infrastructure.Data;
using HRM.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NhanSuMoi.HopDong;

namespace NhanSu.Api.Controllers;

[ApiController, Authorize, Route("noi-bo/chat")]
public sealed class NoiBoChatController(ApplicationDbContext db, IConfiguration config) : ControllerBase
{
    [HttpGet("danh-ba")]
    public async Task<IActionResult> DanhBa(CancellationToken ct, string? q = null)
    {
        var kiemTra = await XacNhan(new XacNhanChatRequest([]), ct);
        if (kiemTra is not OkObjectResult) return kiemTra;
        q = q?.Trim();
        if (q?.Length > 100) return BadRequest();
        var query = db.TaiKhoan.AsNoTracking().Where(t => !t.DaXoa && t.TrangThai &&
            (t.LaAdminGoc || t.NhanVien != null && !t.NhanVien.DaXoa && t.NhanVien.TrangThaiLamViec == TrangThaiLamViec.DangLamViec));
        if (!string.IsNullOrEmpty(q)) query = query.Where(t => t.TenDangNhap.Contains(q) || t.NhanVien != null && t.NhanVien.HoTen.Contains(q));
        return Ok(await query.OrderBy(t => t.TenDangNhap).Take(30).Select(t => new TaiKhoanChatDto(t.Id,
            t.NhanVien == null ? null : t.NhanVien.Id, t.NhanVien == null ? t.TenDangNhap : t.NhanVien.HoTen,
            t.NhanVien == null ? null : t.NhanVien.AnhDaiDien, t.NhanVien == null ? null : t.NhanVien.PhongBanId)).ToArrayAsync(ct));
    }
    [HttpPost("tai-khoan")]
    public async Task<IActionResult> XacNhan(XacNhanChatRequest request, CancellationToken ct)
    {
        var khoa = config["LienService:KhoaThongBao"];
        if (string.IsNullOrWhiteSpace(khoa) || !CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(khoa)),
            SHA256.HashData(Encoding.UTF8.GetBytes(Request.Headers["X-Khoa-Dich-Vu"].ToString())))) return Forbid();
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return Unauthorized();
        if (request.TaiKhoanIds == null || request.TaiKhoanIds.Length > 200 || request.TaiKhoanIds.Contains(Guid.Empty)) return BadRequest();
        var ids = request.TaiKhoanIds.Append(id).Distinct().ToArray();
        var ds = await db.TaiKhoan.AsNoTracking().Where(t => ids.Contains(t.Id) && !t.DaXoa && t.TrangThai &&
            (t.LaAdminGoc || t.NhanVien != null && !t.NhanVien.DaXoa && t.NhanVien.TrangThaiLamViec == TrangThaiLamViec.DangLamViec))
            .Select(t => new TaiKhoanChatDto(t.Id, t.NhanVien == null ? null : t.NhanVien.Id,
                t.NhanVien == null ? t.TenDangNhap : t.NhanVien.HoTen,
                t.NhanVien == null ? null : t.NhanVien.AnhDaiDien, t.NhanVien == null ? null : t.NhanVien.PhongBanId))
            .ToArrayAsync(ct);
        var goi = ds.SingleOrDefault(t => t.TaiKhoanId == id);
        if (goi == null) return Unauthorized();
        if (ds.Length != ids.Length) return UnprocessableEntity(new { message = "Có tài khoản không tồn tại hoặc đã ngừng hoạt động." });
        return Ok(new XacNhanChatResponse(goi, ds));
    }
}

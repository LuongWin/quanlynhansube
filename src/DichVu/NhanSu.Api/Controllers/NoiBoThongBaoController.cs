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

/// <summary>Xác nhận danh tính/phạm vi thông báo; chỉ gọi nội bộ bằng JWT và khóa Thông báo.</summary>
[ApiController, Authorize, Route("noi-bo/thong-bao")]
public sealed class NoiBoThongBaoController(ApplicationDbContext duLieu, IConfiguration cauHinh) : ControllerBase
{
    /// <summary>Phân giải người nhận đang hoạt động theo quyền và cơ cấu hiện tại.</summary>
    [HttpPost("nguoi-nhan")]
    public async Task<IActionResult> LayNguoiNhanAsync(PhanGiaiThongBaoRequest yeuCau, CancellationToken huy)
    {
        var khoa = cauHinh["LienService:KhoaThongBao"];
        if (string.IsNullOrEmpty(khoa) || !CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(khoa)),
            SHA256.HashData(Encoding.UTF8.GetBytes(Request.Headers["X-Khoa-Dich-Vu"].ToString())))) return Forbid();
        if (!Guid.TryParse(User.FindFirstValue("NhanVienId"), out var id) ||
            !Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var taiKhoanId)) return Unauthorized();
        var hoSo = duLieu.NhanVien.AsNoTracking().Where(n => !n.DaXoa && n.TrangThaiLamViec == TrangThaiLamViec.DangLamViec &&
            n.TaiKhoan != null && !n.TaiKhoan.DaXoa && n.TaiKhoan.TrangThai);
        var nguoiGui = await hoSo.SingleOrDefaultAsync(n => n.Id == id && n.TaiKhoanId == taiKhoanId, huy);
        if (nguoiGui == null) return UnprocessableEntity(new { message = "Hồ sơ người gửi không còn hoạt động." });
        var ids = yeuCau.DoiTuongIds;
        if (ids == null || ids.Length > 200 || ids.Contains(Guid.Empty) || ids.Distinct().Count() != ids.Length)
            return BadRequest(new { message = "Danh sách đối tượng không hợp lệ." });
        var quanTri = User.IsInRole("ADMIN") || User.IsInRole("DIRECTOR");
        // Loại 0 chỉ xác nhận danh tính cho tin dự án; Dự án tự quyết định quyền và người nhận.
        if (yeuCau.LoaiDoiTuong == 0) return Ok(new NguoiNhanThongBaoResponse(id, nguoiGui.HoTen, []));
        if (yeuCau.LoaiDoiTuong == 1)
        {
            if (!quanTri) return Forbid();
            if (ids.Length != 0) return BadRequest();
        }
        else if (yeuCau.LoaiDoiTuong == 2)
        {
            if (ids.Length == 0) return BadRequest();
            var phongBan = await duLieu.PhongBan.AsNoTracking().Where(p => !p.DaXoa && ids.Contains(p.Id)).ToListAsync(huy);
            if (phongBan.Count != ids.Length) return UnprocessableEntity(new { message = "Có phòng ban không tồn tại." });
            if (!quanTri && phongBan.Any(p => p.TruongPhongId != id)) return Forbid();
            hoSo = hoSo.Where(n => n.PhongBanId.HasValue && ids.Contains(n.PhongBanId.Value));
        }
        else if (yeuCau.LoaiDoiTuong == 4)
        {
            if (ids.Length == 0) return BadRequest();
            var nhanVien = await hoSo.Where(n => ids.Contains(n.Id)).ToListAsync(huy);
            if (nhanVien.Count != ids.Length) return UnprocessableEntity(new { message = "Có nhân viên không còn hoạt động." });
            var cacPhongDuocGui = await duLieu.PhongBan.Where(p => !p.DaXoa && p.TruongPhongId == id).Select(p => p.Id).ToArrayAsync(huy);
            if (!quanTri && nhanVien.Any(n => !n.PhongBanId.HasValue || !cacPhongDuocGui.Contains(n.PhongBanId.Value))) return Forbid();
            hoSo = hoSo.Where(n => ids.Contains(n.Id));
        }
        else return BadRequest();
        var nguoiNhan = await hoSo.Select(n => n.Id).Take(10001).ToArrayAsync(huy);
        if (nguoiNhan.Length > 10000) return UnprocessableEntity(new { message = "Một tin hỗ trợ tối đa 10000 người nhận." });
        return Ok(new NguoiNhanThongBaoResponse(id, nguoiGui.HoTen, nguoiNhan));
    }
}

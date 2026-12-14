using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using DuAn.Api.Mien;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NhanSuMoi.HopDong;
namespace DuAn.Api.Controllers;

/// <summary>Chỉ Dự án quyết định ai được gửi và ai nhận tin của dự án.</summary>
[ApiController, Authorize, Route("noi-bo/thong-bao")]
public sealed class NoiBoThongBaoController(DuLieuDichVu duLieu, IConfiguration cauHinh) : ControllerBase
{
    /// <summary>Trả người nhận snapshot sau khi kiểm tra PM/Lead hoặc quản trị ở mọi dự án được chọn.</summary>
    [HttpPost("nguoi-nhan")]
    public async Task<IActionResult> LayNguoiNhanAsync(PhanGiaiThongBaoRequest yeuCau, CancellationToken huy)
    {
        var khoa = cauHinh["LienService:KhoaThongBao"];
        if (string.IsNullOrEmpty(khoa) || !CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(khoa)),
            SHA256.HashData(Encoding.UTF8.GetBytes(Request.Headers["X-Khoa-Dich-Vu"].ToString())))) return Forbid();
        if (!Guid.TryParse(User.FindFirstValue("NhanVienId"), out var id)) return Unauthorized();
        var ids = yeuCau.DoiTuongIds;
        if (yeuCau.LoaiDoiTuong != 3 || ids == null || ids.Length is < 1 or > 200 || ids.Contains(Guid.Empty) || ids.Distinct().Count() != ids.Length) return BadRequest();
        var duAn = await duLieu.DuAn.AsNoTracking().Include(d => d.DanhSachThanhVien).Where(d => !d.DaXoa && ids.Contains(d.Id)).ToListAsync(huy);
        if (duAn.Count != ids.Length) return UnprocessableEntity(new { message = "Có dự án không tồn tại hoặc đã xóa." });
        var quanTri = User.IsInRole("ADMIN") || User.IsInRole("DIRECTOR");
        if (!quanTri && duAn.Any(d => d.NguoiTaoId != id && !d.DanhSachThanhVien.Any(t => !t.DaXoa && t.NhanVienId == id && t.VaiTro is VaiTroDuAn.PM or VaiTroDuAn.TeamLead))) return Forbid();
        var nguoiNhan = duAn.SelectMany(d => d.DanhSachThanhVien).Where(t => !t.DaXoa).Select(t => t.NhanVienId).Distinct().ToArray();
        if (nguoiNhan.Length > 10000) return UnprocessableEntity(new { message = "Một tin hỗ trợ tối đa 10000 người nhận." });
        return Ok(new NguoiNhanThongBaoResponse(id, "", nguoiNhan));
    }
}

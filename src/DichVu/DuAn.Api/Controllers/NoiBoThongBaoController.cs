using DuAn.Api.UngDung;
using DuAn.Api.UngDung.Interfaces;
using System.Security.Cryptography;
using System.Text;
using DuAn.Api.Mien;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhanSuMoi.HopDong;
namespace DuAn.Api.Controllers;

[ApiController, Authorize, Route("noi-bo/thong-bao")]
public sealed class NoiBoThongBaoController(IDuAnRepository khoDuAn, BoKiemQuyenDuAn kiemQuyen, IConfiguration cauHinh) : ControllerBase
{
    [HttpPost("nguoi-nhan")]
    public async Task<IActionResult> LayNguoiNhanAsync(PhanGiaiThongBaoRequest yeuCau, CancellationToken huy)
    {
        var khoa = cauHinh["LienService:KhoaThongBao"];
        if (string.IsNullOrEmpty(khoa) || !CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(khoa)),
            SHA256.HashData(Encoding.UTF8.GetBytes(Request.Headers["X-Khoa-Dich-Vu"].ToString())))) return Forbid();
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var ids = yeuCau.DoiTuongIds;
        if (yeuCau.LoaiDoiTuong != 3 || ids == null || ids.Length is < 1 or > 200 || ids.Contains(Guid.Empty) || ids.Distinct().Count() != ids.Length) return BadRequest();
        var duAn = await khoDuAn.LayCacDuAnAsync(ids, huy);
        if (duAn.Length != ids.Length) return UnprocessableEntity(new { message = "Có dự án không tồn tại hoặc đã xóa." });
        if (duAn.Any(d => !BoKiemQuyenDuAn.CoQuyenTrenDuAn(bo, d, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.GuiThongBao)))
            return Forbid();
        var nguoiNhan = duAn.SelectMany(d => d.DanhSachThanhVien).Where(t => !t.DaXoa).Select(t => t.NhanVienId).Distinct().ToArray();
        if (nguoiNhan.Length > 10000) return UnprocessableEntity(new { message = "Một tin hỗ trợ tối đa 10000 người nhận." });
        return Ok(new NguoiNhanThongBaoResponse(bo.NhanVienId, "", nguoiNhan));
    }
}

using NghiPhep.Api.UngDung.Interfaces;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NghiPhep.Api.Mien;
using NghiPhep.Api.UngDung;
namespace NghiPhep.Api.Controllers;

[ApiController, Authorize, Route("api/don-tu")]
public sealed class DonTuController(IDonTuService donTu, ITienTrinhThongBaoService tienTrinh) : ControllerBase
{
    private Guid NhanVienId => Guid.TryParse(User.FindFirstValue("NhanVienId"), out var id) && id != Guid.Empty
        ? id : throw new LoiNghiepVuException(403, "Tài khoản chưa gắn hồ sơ nhân viên.");
    private bool LaQuanTri => User.IsInRole("ADMIN") || User.IsInRole("DIRECTOR");

    [HttpGet("danh-muc")]
    public IActionResult LayDanhMuc() => Ok(new
    {
        loaiDon = new[]
        {
            new { ma = "NghiPhep", ten = "Nghỉ phép năm" },
            new { ma = "NghiOm", ten = "Nghỉ ốm" },
            new { ma = "NghiKhongLuong", ten = "Nghỉ không lương" },
            new { ma = "CongTac", ten = "Công tác" },
            new { ma = "NghiCheDo", ten = "Nghỉ chế độ" },
            new { ma = "Khac", ten = "Khác" }
        },
        trangThaiDon = new[]
        {
            new { ma = "ChoXetDuyet", ten = "Chờ xét duyệt" },
            new { ma = "DaDuyet", ten = "Đã duyệt" },
            new { ma = "TuChoi", ten = "Từ chối" },
            new { ma = "DaHuy", ten = "Đã hủy" }
        }
    });

    [HttpPost("tao-moi")]
    public async Task<IActionResult> TaoAsync(TaoDonTuRequest yeuCau, CancellationToken huy) =>
        Ok(await donTu.TaoAsync(NhanVienId, yeuCau, Request.Headers["Idempotency-Key"].FirstOrDefault(), huy));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(DonTuResponse), 200)]
    public async Task<IActionResult> LayChiTietAsync(Guid id, CancellationToken huy) =>
        Ok(await donTu.LayChiTietAsync(id, NhanVienId, LaQuanTri, huy));

    [HttpGet("cua-toi")]
    public async Task<IActionResult> LayCuaToiAsync(TrangThaiDon? trangThai = null, int trang = 1, int soLuong = 10, CancellationToken huy = default) =>
        Ok(await donTu.LayCuaToiAsync(NhanVienId, trangThai, trang, soLuong, huy));

    [HttpGet("cho-duyet")]
    public async Task<IActionResult> LayChoDuyetAsync(TrangThaiDon? trangThai = null, int trang = 1, int soLuong = 10, CancellationToken huy = default) =>
        Ok(await donTu.LayChoDuyetAsync(NhanVienId, LaQuanTri, trangThai, trang, soLuong, huy));

    [HttpPut("{id:guid}/duyet")]
    public async Task<IActionResult> DuyetAsync(Guid id, DuyetDonTuRequest yeuCau, CancellationToken huy) =>
        Ok(await donTu.DuyetAsync(id, NhanVienId, LaQuanTri, yeuCau, Request.Headers.IfMatch.FirstOrDefault(), huy));

    [HttpPut("{id:guid}/tu-choi")]
    public async Task<IActionResult> TuChoiAsync(Guid id, TuChoiDonTuRequest yeuCau, CancellationToken huy) =>
        Ok(await donTu.DuyetAsync(
            id,
            NhanVienId,
            LaQuanTri,
            new DuyetDonTuRequest(TrangThaiDon.TuChoi, yeuCau.GhiChu),
            Request.Headers.IfMatch.FirstOrDefault(),
            huy));

    [HttpPut("{id:guid}/huy")]
    public async Task<IActionResult> HuyAsync(Guid id, CancellationToken huy)
    {
        await donTu.HuyAsync(id, NhanVienId, Request.Headers.IfMatch.FirstOrDefault(), huy);
        return Ok(new { message = "Hủy đơn thành công." });
    }

    [HttpGet("{id:guid}/lich-su")]
    [ProducesResponseType(typeof(LichSuDonTuResponse[]), 200)]
    public async Task<IActionResult> LayLichSuAsync(Guid id, CancellationToken huy) =>
        Ok(await donTu.LayLichSuAsync(id, NhanVienId, LaQuanTri, huy));

    [HttpGet("{id:guid}/tien-trinh-thong-bao")]
    [ProducesResponseType(typeof(TienTrinhThongBaoResponse[]), 200)]
    public async Task<IActionResult> LayTienTrinhAsync(Guid id, CancellationToken huy) =>
        Ok(await tienTrinh.LayAsync(id, NhanVienId, LaQuanTri, huy));

    [HttpPost("{id:guid}/tien-trinh-thong-bao/{maSuKien:guid}/thu-lai")]
    [ProducesResponseType(typeof(TienTrinhThongBaoResponse), 202)]
    [ProducesResponseType(typeof(TienTrinhThongBaoResponse), 200)]
    public async Task<IActionResult> ThuLaiThongBaoAsync(Guid id, Guid maSuKien, CancellationToken huy)
    {
        var kq = await tienTrinh.ThuLaiAsync(id, maSuKien, NhanVienId, LaQuanTri, huy);
        return kq.TrangThai == "COMPLETED" ? Ok(kq) : AcceptedAtAction(nameof(LayTienTrinhAsync).Replace("Async", ""), new { id }, kq);
    }
}

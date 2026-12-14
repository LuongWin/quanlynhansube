using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NghiPhep.Api.UngDung;
namespace NghiPhep.Api.Controllers;

/// <summary>API đơn từ tương thích FE; định danh lấy từ JWT, không nhận người nộp từ body.</summary>
[ApiController, Authorize, Route("api/don-tu")]
public sealed class DonTuController(DonTuService donTu) : ControllerBase
{
    private Guid NhanVienId => Guid.TryParse(User.FindFirstValue("NhanVienId"), out var id) && id != Guid.Empty
        ? id : throw new LoiNghiepVuException(403, "Tài khoản chưa gắn hồ sơ nhân viên.");
    private bool LaQuanTri => User.IsInRole("ADMIN") || User.IsInRole("DIRECTOR");

    /// <summary>Nộp đơn hoặc trả lại kết quả trước đó với Idempotency-Key tương ứng.</summary>
    [HttpPost("tao-moi")]
    public async Task<IActionResult> TaoAsync(TaoDonTuRequest yeuCau, CancellationToken huy) =>
        Ok(await donTu.TaoAsync(NhanVienId, yeuCau, Request.Headers["Idempotency-Key"].FirstOrDefault(), huy));

    /// <summary>Đọc lịch sử đơn của chính người đăng nhập.</summary>
    [HttpGet("cua-toi")]
    public async Task<IActionResult> LayCuaToiAsync(int trang = 1, int soLuong = 10, CancellationToken huy = default) =>
        Ok(await donTu.LayCuaToiAsync(NhanVienId, trang, soLuong, huy));

    /// <summary>Đọc đơn đang chờ thuộc phạm vi duyệt.</summary>
    [HttpGet("cho-duyet")]
    public async Task<IActionResult> LayChoDuyetAsync(int trang = 1, int soLuong = 10, CancellationToken huy = default) =>
        Ok(await donTu.LayChoDuyetAsync(NhanVienId, LaQuanTri, trang, soLuong, huy));

    /// <summary>Duyệt hoặc từ chối; If-Match tùy chọn để chặn thao tác từ màn hình cũ.</summary>
    [HttpPut("{id:guid}/duyet")]
    public async Task<IActionResult> DuyetAsync(Guid id, DuyetDonTuRequest yeuCau, CancellationToken huy) =>
        Ok(await donTu.DuyetAsync(id, NhanVienId, LaQuanTri, yeuCau, Request.Headers.IfMatch.FirstOrDefault(), huy));

    /// <summary>Hủy đơn đang chờ của người nộp.</summary>
    [HttpPut("{id:guid}/huy")]
    public async Task<IActionResult> HuyAsync(Guid id, CancellationToken huy)
    {
        await donTu.HuyAsync(id, NhanVienId, Request.Headers.IfMatch.FirstOrDefault(), huy);
        return Ok(new { message = "Hủy đơn thành công." });
    }

    /// <summary>Tra cứu quyết định và lịch sử thao tác với đơn theo phạm vi quyền.</summary>
    [HttpGet("{id:guid}/lich-su")]
    public async Task<IActionResult> LayLichSuAsync(Guid id, CancellationToken huy) =>
        Ok(await donTu.LayLichSuAsync(id, NhanVienId, LaQuanTri, huy));
}

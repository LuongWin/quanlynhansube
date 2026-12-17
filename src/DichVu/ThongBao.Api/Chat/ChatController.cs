using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ThongBao.Api.Chat;

[ApiController, Authorize, Route("api/chat")]
public sealed class ChatController(ChatService chat, IDanhBaChatClient danhBa) : ControllerBase
{
    [HttpGet("danh-ba")] public Task<NhanSuMoi.HopDong.TaiKhoanChatDto[]> DanhBa(CancellationToken ct, string? q = null) => danhBa.TimAsync(q, ct);
    [HttpGet("cuoc-tro-chuyen")] public Task<HoiThoaiChatDto[]> DanhSach(CancellationToken ct) => chat.DanhSachAsync(ct);
    [HttpGet("cuoc-tro-chuyen/phan-trang")] public Task<DanhSachHoiThoaiChatResponse> DanhSachTrangAsync(CancellationToken ct, int boQua = 0, int soLuong = 30, string? q = null,Guid? nhanId=null) => chat.DanhSachTrangAsync(boQua, soLuong, q, ct,nhanId);
    [HttpGet("cuoc-tro-chuyen/{id:guid}")] public Task<HoiThoaiChatDto> ChiTiet(Guid id, CancellationToken ct) => chat.ChiTietAsync(id, ct);
    [HttpPost("cuoc-tro-chuyen/truc-tiep")] public Task<HoiThoaiChatDto> TrucTiep(TaoChatRieng req, CancellationToken ct) => chat.TrucTiepAsync(req.ReceiverId, ct);
    [HttpPost("cuoc-tro-chuyen/nhom")] public Task<HoiThoaiChatDto> Nhom(TaoNhomChat req, CancellationToken ct) => chat.TaoNhomAsync(req, ct);
    [HttpPut("cuoc-tro-chuyen/{id:guid}")] public Task<HoiThoaiChatDto> SuaNhom(Guid id, SuaNhomChat req, CancellationToken ct) => chat.SuaNhomAsync(id, req, ct);
    [HttpPost("cuoc-tro-chuyen/{id:guid}/thanh-vien")] public Task<HoiThoaiChatDto> Them(Guid id, ThemNguoiChat req, CancellationToken ct) => chat.ThemAsync(id, req, ct);
    [HttpDelete("cuoc-tro-chuyen/{id:guid}/thanh-vien/{target:guid}")] public Task<HoiThoaiChatDto> Xoa(Guid id, Guid target, CancellationToken ct) => chat.XoaAsync(id, target, ct);
    [HttpPut("cuoc-tro-chuyen/{id:guid}/thanh-vien/{target:guid}/vai-tro")] public Task<HoiThoaiChatDto> VaiTro(Guid id, Guid target, DoiVaiTroChat req, CancellationToken ct) => chat.DoiVaiTroAsync(id, target, req.VaiTro, ct);
    [HttpPost("cuoc-tro-chuyen/{id:guid}/roi-nhom")] public async Task<IActionResult> Roi(Guid id, RoiNhomChat req, CancellationToken ct) { await chat.RoiAsync(id, req.NguoiKeNhiemId, ct); return NoContent(); }
    [HttpPut("cuoc-tro-chuyen/{id:guid}/luu-tru")] public Task<HoiThoaiChatDto> Luu(Guid id, TrangThaiNhomChat req, CancellationToken ct) => chat.CaiDatAsync(id, "luu-tru", req.Bat, ct);
    [HttpPut("cuoc-tro-chuyen/{id:guid}/chi-quan-tri-nhan-tin")] public Task<HoiThoaiChatDto> CheDo(Guid id, TrangThaiNhomChat req, CancellationToken ct) => chat.CaiDatAsync(id, "chi-quan-tri", req.Bat, ct);
    [HttpDelete("cuoc-tro-chuyen/{id:guid}")] public async Task<IActionResult> GiaiTan(Guid id, CancellationToken ct) { await chat.GiaiTanAsync(id, ct); return NoContent(); }
    [HttpGet("cuoc-tro-chuyen/{id:guid}/tin-nhan")] public Task<TinChatDto[]> LichSu(Guid id, CancellationToken ct, int skip = 0, int take = 50, long? truoc = null) => chat.LichSuAsync(id, skip, take, truoc, ct);
    [HttpGet("cuoc-tro-chuyen/{id:guid}/dong-bo")] public Task<DongBoTinChatResponse> DongBoAsync(Guid id, CancellationToken ct, long? tu = null, long? sau = null, string? phienBan = null, int soLuong = 100,long? den=null) => chat.DongBoAsync(id, tu, sau, phienBan, soLuong, ct,den);
    [HttpPost("tin-nhan")] public Task<TinChatDto> Gui(GuiChat req, CancellationToken ct) => chat.GuiAsync(req, Request.Headers["Idempotency-Key"].FirstOrDefault(), ct);
    [HttpGet("tin-nhan/{id:guid}")] public Task<TinChatDto> LayTin(Guid id, CancellationToken ct) => chat.LayTinAsync(id, ct);
    [HttpPut("tin-nhan/{id:guid}")] public Task<TinChatDto> Sua(Guid id, SuaChat req, CancellationToken ct) => chat.SuaAsync(id, req.NoiDung, false, ct);
    [HttpDelete("tin-nhan/{id:guid}")] public Task<TinChatDto> ThuHoi(Guid id, CancellationToken ct) => chat.SuaAsync(id, null, true, ct);
    [HttpPost("cuoc-tro-chuyen/{id:guid}/danh-dau-da-doc")] public async Task<IActionResult> Doc(Guid id, CancellationToken ct, long? den = null) { await chat.DaDocAsync(id, den, ct); return NoContent(); }
}

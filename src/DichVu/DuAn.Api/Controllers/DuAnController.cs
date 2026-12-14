using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DuAn.Api.UngDung;
namespace DuAn.Api.Controllers;

/// <summary>API dự án giữ route tương thích FE; mọi quyền được kiểm tra tại service.</summary>
[ApiController, Authorize, Route("api/du-an")]
public sealed class DuAnController(DuAnService dichVu) : ControllerBase
{
    /// <summary>Danh sách dự án trong phạm vi được xem.</summary>
    [HttpGet] public async Task<IActionResult> LayDanhSachAsync(CancellationToken huy) => Ok(await dichVu.LayDanhSachAsync(huy));
    /// <summary>Đọc chi tiết dự án.</summary>
    [HttpGet("{id:guid}")] public async Task<IActionResult> LayChiTietAsync(Guid id, CancellationToken huy) => Ok(await dichVu.LayChiTietAsync(id, huy));
    /// <summary>Tạo dự án và thành viên PM.</summary>
    [HttpPost] public async Task<IActionResult> TaoAsync(TaoDuAnRequest yeuCau, CancellationToken huy) => StatusCode(201, await dichVu.TaoAsync(yeuCau, huy));
    /// <summary>Cập nhật dự án.</summary>
    [HttpPut("{id:guid}")] public async Task<IActionResult> CapNhatAsync(Guid id, CapNhatDuAnRequest yeuCau, CancellationToken huy) => Ok(await dichVu.CapNhatAsync(id, yeuCau, huy));
    /// <summary>Xóa mềm dự án.</summary>
    [HttpDelete("{id:guid}")] public async Task<IActionResult> XoaAsync(Guid id, CancellationToken huy) { await dichVu.XoaAsync(id, huy); return NoContent(); }
    /// <summary>Danh sách thành viên được phép đọc.</summary>
    [HttpGet("{id:guid}/thanh-vien")] public async Task<IActionResult> LayThanhVienAsync(Guid id, CancellationToken huy) => Ok(await dichVu.LayThanhVienAsync(id, huy));
    /// <summary>Thêm nhiều thành viên cùng một transaction.</summary>
    [HttpPost("{id:guid}/thanh-vien")] public async Task<IActionResult> ThemThanhVienAsync(Guid id, ThemThanhVienRequest yeuCau, CancellationToken huy) { await dichVu.ThemThanhVienAsync(id, yeuCau, huy); return Ok(new { message = "Đã thêm thành viên." }); }
    /// <summary>Gỡ thành viên đã hoàn tất công việc.</summary>
    [HttpDelete("{id:guid}/thanh-vien/{nhanVienId:guid}")] public async Task<IActionResult> XoaThanhVienAsync(Guid id, Guid nhanVienId, CancellationToken huy) { await dichVu.XoaThanhVienAsync(id, nhanVienId, huy); return NoContent(); }
    /// <summary>Đổi vai trò nội bộ dự án.</summary>
    [HttpPatch("{id:guid}/thanh-vien/{nhanVienId:guid}/vai-tro")] public async Task<IActionResult> DoiVaiTroAsync(Guid id, Guid nhanVienId, CapNhatVaiTroRequest yeuCau, CancellationToken huy) { await dichVu.DoiVaiTroAsync(id, nhanVienId, yeuCau, huy); return Ok(new { message = "Đã đổi vai trò." }); }
    /// <summary>Tìm nhân viên hợp lệ chưa tham gia.</summary>
    [HttpGet("{id:guid}/nhan-vien-co-the-them")] public async Task<IActionResult> TimNhanVienAsync(Guid id, [FromQuery(Name = "search")] string? tuKhoa, CancellationToken huy, [FromQuery(Name = "page")] int trang = 1, [FromQuery(Name = "pageSize")] int soLuong = 20) => Ok(await dichVu.TimNhanVienAsync(id, tuKhoa, trang, soLuong, huy));
    /// <summary>Xem lịch sử thao tác dự án.</summary>
    [HttpGet("{id:guid}/lich-su")] public async Task<IActionResult> LayLichSuAsync(Guid id, CancellationToken huy) => Ok(await dichVu.LayLichSuAsync(id, huy));
}

/// <summary>API công việc với xác thực JWT độc lập.</summary>
[ApiController, Authorize, Route("api/giaoviec")]
public sealed class GiaoViecController(DuAnService dichVu) : ControllerBase
{
    /// <summary>Tạo công việc cho thành viên dự án.</summary>
    [HttpPost("tao-giao-viec/{duAnId:guid}")] public async Task<IActionResult> TaoAsync(Guid duAnId, TaoGiaoViecRequest yeuCau, CancellationToken huy) => Ok(await dichVu.TaoGiaoViecAsync(duAnId, yeuCau, huy));
    /// <summary>Đọc danh sách việc của chính người dùng.</summary>
    [HttpGet("danh-sach-cua-toi")] public async Task<IActionResult> LayCuaToiAsync(CancellationToken huy, [FromQuery] int trang = 1, [FromQuery] int soLuong = 10) => Ok(await dichVu.LayViecCuaToiAsync(trang, soLuong, huy));
    /// <summary>Đọc danh sách việc thuộc dự án được xem.</summary>
    [HttpGet("danh-sach-du-an/{duAnId:guid}")] public async Task<IActionResult> LayDuAnAsync(Guid duAnId, CancellationToken huy, [FromQuery] int trang = 1, [FromQuery] int soLuong = 10) => Ok(await dichVu.LayViecDuAnAsync(duAnId, trang, soLuong, huy));
    /// <summary>Đọc chi tiết và báo cáo công việc.</summary>
    [HttpGet("{id:guid}/chi-tiet")] public async Task<IActionResult> LayChiTietAsync(Guid id, CancellationToken huy) => Ok(await dichVu.LayChiTietViecAsync(id, huy));
    /// <summary>Nhận việc, gửi duyệt hoặc yêu cầu làm lại.</summary>
    [HttpPut("cap-nhat-trang-thai/{id:guid}")] public async Task<IActionResult> DoiTrangThaiAsync(Guid id, CapNhatTrangThaiRequest yeuCau, CancellationToken huy) => Ok(await dichVu.CapNhatTrangThaiAsync(id, yeuCau, huy));
    /// <summary>Đánh giá và đóng công việc.</summary>
    [HttpPost("duyet-va-dong-task/{id:guid}")] public async Task<IActionResult> DuyetDongAsync(Guid id, DuyetVaDongTaskRequest yeuCau, CancellationToken huy) => Ok(await dichVu.DuyetDongAsync(id, yeuCau, huy));
}

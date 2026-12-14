using System.Security.Cryptography;
using System.Text;
using HRM.Domain.Enums;
using HRM.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NhanSuMoi.HopDong;

namespace NhanSu.Api.Controllers;

/// <summary>Tra cứu hồ sơ tối thiểu qua JWT và khóa riêng Dự án; không mở qua Gateway.</summary>
[ApiController, Authorize, Route("noi-bo/du-an")]
public sealed class NoiBoDuAnController(ApplicationDbContext duLieu, IConfiguration cauHinh) : ControllerBase
{
    /// <summary>Kiểm tra khóa giữa service theo thời gian cố định.</summary>
    private bool CoKhoaHopLe()
    {
        var khoa = cauHinh["LienService:KhoaDuAn"];
        return !string.IsNullOrEmpty(khoa) && CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(khoa)),
            SHA256.HashData(Encoding.UTF8.GetBytes(Request.Headers["X-Khoa-Dich-Vu"].ToString())));
    }

    /// <summary>Chỉ trả các hồ sơ đang làm việc có tài khoản hoạt động.</summary>
    private IQueryable<HRM.Domain.Entities.NhanVien> LayHoSo() => duLieu.NhanVien.AsNoTracking()
        .Where(n => !n.DaXoa && n.TrangThaiLamViec == TrangThaiLamViec.DangLamViec && n.TaiKhoan != null &&
            !n.TaiKhoan.DaXoa && n.TaiKhoan.TrangThai);

    /// <summary>Chỉ chiếu các trường cần thiết sau khi đã lọc và phân trang trên SQL.</summary>
    private static IQueryable<NhanSuDuAnResponse> ChieuHoSo(IQueryable<HRM.Domain.Entities.NhanVien> danhSach) =>
        danhSach.Select(n => new NhanSuDuAnResponse(n.Id, n.MaNhanVien, n.HoTen,
            n.ChucVu == null ? "" : n.ChucVu.TenChucVu, n.PhongBan == null ? "" : n.PhongBan.TenPhongBan, n.AnhDaiDien));

    /// <summary>Xác nhận tối đa 200 nhân viên cho thao tác tạo hoặc thêm thành viên.</summary>
    [HttpPost("tra-cuu")]
    public async Task<IActionResult> TraCuuAsync([FromBody] Guid[] nhanVienIds, CancellationToken huy)
    {
        if (!CoKhoaHopLe()) return Forbid();
        if (nhanVienIds.Length is < 1 or > 200 || nhanVienIds.Contains(Guid.Empty)) return BadRequest();
        return Ok(await ChieuHoSo(LayHoSo().Where(n => nhanVienIds.Contains(n.Id))).ToArrayAsync(huy));
    }

    /// <summary>Tìm nhân viên để quản lý dự án chọn, lọc trước khi phân trang.</summary>
    [HttpPost("tim-kiem")]
    public async Task<IActionResult> TimKiemAsync(TimNhanSuDuAnRequest yeuCau, CancellationToken huy)
    {
        if (!CoKhoaHopLe()) return Forbid();
        if (yeuCau.Trang < 1 || yeuCau.Trang > 10000 || yeuCau.SoLuong is < 1 or > 100 ||
            yeuCau.LoaiTruIds == null || yeuCau.LoaiTruIds.Length > 1000 || yeuCau.TuKhoa?.Length > 250) return BadRequest();
        var danhSach = LayHoSo().Where(n => !yeuCau.LoaiTruIds.Contains(n.Id));
        var tuKhoa = yeuCau.TuKhoa?.Trim();
        if (!string.IsNullOrEmpty(tuKhoa)) danhSach = danhSach.Where(n => n.HoTen.Contains(tuKhoa) || n.MaNhanVien.Contains(tuKhoa));
        var tong = await danhSach.CountAsync(huy);
        return Ok(new TimNhanSuDuAnResponse(tong, yeuCau.Trang, yeuCau.SoLuong, (int)Math.Ceiling((double)tong / yeuCau.SoLuong),
            await ChieuHoSo(danhSach.OrderBy(n => n.HoTen).ThenBy(n => n.Id).Skip((yeuCau.Trang - 1) * yeuCau.SoLuong).Take(yeuCau.SoLuong)).ToArrayAsync(huy)));
    }
}

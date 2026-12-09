using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using HRM.Application.DTOs.HeThong;
using HRM.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

using Microsoft.AspNetCore.Authorization;

/// <summary>
/// Nhiệm vụ: Tiếp nhận và điều hướng các yêu cầu HTTP API cho phân hệ HeThongController.
/// </summary>
namespace HRM.Api.Controllers
{
    [ApiController]
    [Route("api/he-thong")]
    [Authorize(Roles = "Admin,ADMIN,Quản trị viên")]
    public class HeThongController : ControllerBase
    {
        private readonly ICauHinhToChucService _cauHinhToChucService;

        public HeThongController(ICauHinhToChucService cauHinhToChucService)
        {
            _cauHinhToChucService = cauHinhToChucService;
        }

        /// <summary>
        /// Đồng bộ cấu hình quản lý trực tiếp cho tất cả nhân viên
        /// </summary>
        [HttpPost("dong-bo-to-chuc")]
        public async Task<IActionResult> DongBoToChuc()
        {
            try
            {
                var result = await _cauHinhToChucService.DongBoQuanLyTrucTiepAsync();
                return Ok(new { message = "Đồng bộ Quản lý trực tiếp thành công.", success = result });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Lấy thông tin cấu hình phần cứng và trạng thái máy chủ Server thực tế
        /// </summary>
        [HttpGet("thong-tin-server")]
        public IActionResult LayThongTinServer()
        {
            try
            {
                // 1. Hệ điều hành & Kiến trúc
                var osDescription = RuntimeInformation.OSDescription;
                var osArch = RuntimeInformation.OSArchitecture.ToString();

                // 2. CPU
                var cpuCount = Environment.ProcessorCount;

                // 3. Ổ cứng (Drive chứa ứng dụng)
                double totalDiskGb = 0;
                double freeDiskGb = 0;
                try
                {
                    var drivePath = Path.GetPathRoot(AppContext.BaseDirectory);
                    if (string.IsNullOrEmpty(drivePath)) drivePath = "C:\\";
                    
                    var currentDrive = new DriveInfo(drivePath);
                    totalDiskGb = Math.Round((double)currentDrive.TotalSize / (1024 * 1024 * 1024), 2);
                    freeDiskGb = Math.Round((double)currentDrive.AvailableFreeSpace / (1024 * 1024 * 1024), 2);
                }
                catch
                {
                    // Fallback nếu chạy ở môi trường container hạn chế
                }

                double usedDiskGb = Math.Round(totalDiskGb - freeDiskGb, 2);
                double diskPercent = totalDiskGb > 0 ? Math.Round((usedDiskGb / totalDiskGb) * 100, 1) : 0;

                // 4. Bộ nhớ RAM
                double totalRamGb = 0;
                double usedRamGb = 0;
                try
                {
                    var gcInfo = GC.GetGCMemoryInfo();
                    totalRamGb = Math.Round((double)gcInfo.TotalAvailableMemoryBytes / (1024 * 1024 * 1024), 2);
                    
                    var proc = Process.GetCurrentProcess();
                    usedRamGb = Math.Round((double)proc.WorkingSet64 / (1024 * 1024 * 1024), 2);
                }
                catch
                {
                }

                double ramPercent = totalRamGb > 0 ? Math.Round((usedRamGb / totalRamGb) * 100, 1) : 0;

                // 5. Uptime (Thời gian máy chạy)
                var uptimeSpan = TimeSpan.FromMilliseconds(Environment.TickCount64);
                string uptimeStr = $"{uptimeSpan.Days} ngày {uptimeSpan.Hours} giờ {uptimeSpan.Minutes} phút";

                var result = new ThongTinServerDto
                {
                    TenHeDieuHanh = osDescription,
                    KienTrucHeThong = osArch,
                    SoLoiCpu = cpuCount,
                    TongDungLuongRamGB = totalRamGb,
                    RamDaSuDungGB = usedRamGb,
                    PhanTramRamSuDung = ramPercent,
                    TongDungLuongOcungGB = totalDiskGb,
                    OcungTrongGB = freeDiskGb,
                    PhanTramOcungSuDung = diskPercent,
                    ThoiGianHoatDong = uptimeStr,
                    PhienBanDotNet = RuntimeInformation.FrameworkDescription
                };

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Xử lý yêu cầu API PhanTichLogic
        /// </summary>
        [HttpGet("phan-tich-logic")]
        public async Task<IActionResult> PhanTichLogic()
        {
            try
            {
                var result = await _cauHinhToChucService.PhanTichLogicVaiTroAsync();
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Xử lý yêu cầu API DongBoVaiTro
        /// </summary>
        [HttpPost("dong-bo-vai-tro")]
        public async Task<IActionResult> DongBoVaiTro([FromBody] System.Collections.Generic.List<Guid> nhanVienIds)
        {
            try
            {
                var result = await _cauHinhToChucService.DongBoVaiTroAsync(nhanVienIds);
                return Ok(new { message = "Đồng bộ vai trò thành công.", success = result });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}


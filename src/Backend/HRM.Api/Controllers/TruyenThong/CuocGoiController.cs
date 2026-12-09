using System;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.DTOs.CuocGoi;
using HRM.Domain.Entities;
using HRM.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Nhiệm vụ: Tiếp nhận và điều hướng các yêu cầu HTTP API cho phân hệ CuocGoiController.
/// </summary>
namespace HRM.Api.Controllers
{
    [Route("api/cuoc-goi")]
    [ApiController]
    [AllowAnonymous]
    public class CuocGoiController : ControllerBase
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly IConfiguration _configuration;

        public CuocGoiController(ApplicationDbContext dbContext, IConfiguration configuration)
        {
            _dbContext = dbContext;
            _configuration = configuration;
        }

        /// <summary>
        /// Tạo mới một phòng gọi video WebRTC và sinh ngẫu nhiên mã phòng 6 chữ số
        /// </summary>
        [HttpPost("tao-phong")]
        public async Task<IActionResult> TaoPhongHopAsync([FromBody] TaoCuocGoiRequest request)
        {
            // Sinh ngẫu nhiên mã 6 ký tự gồm chữ cái in hoa và số
            string maPhong;
            var random = new Random();
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

            do
            {
                maPhong = new string(Enumerable.Repeat(chars, 6)
                    .Select(s => s[random.Next(s.Length)]).ToArray());
            } 
            while (await _dbContext.CuocGoi.AnyAsync(c => c.MaPhong == maPhong));

            var cuocGoi = new CuocGoi
            {
                MaPhong = maPhong,
                TenPhong = string.IsNullOrWhiteSpace(request.TenPhong) ? $"Phòng họp {maPhong}" : request.TenPhong,
                NguoiTaoId = request.NguoiTaoId,
                TrangThai = "DANG_HOAT_DONG",
                NgayTao = DateTime.UtcNow
            };

            _dbContext.CuocGoi.Add(cuocGoi);
            await _dbContext.SaveChangesAsync();

            var response = new CuocGoiResponse
            {
                Id = cuocGoi.Id,
                MaPhong = cuocGoi.MaPhong,
                TenPhong = cuocGoi.TenPhong,
                TrangThai = cuocGoi.TrangThai,
                NgayTao = cuocGoi.NgayTao,
                NguoiTaoId = cuocGoi.NguoiTaoId
            };

            return Ok(response);
        }

        /// <summary>
        /// Lấy thông tin phòng họp WebRTC dựa theo mã phòng 6 chữ số
        /// </summary>
        [HttpGet("thong-tin/{maPhong}")]
        public async Task<IActionResult> LayThongTinPhongAsync(string maPhong)
        {
            if (string.IsNullOrWhiteSpace(maPhong) || maPhong.Length != 6 || !maPhong.All(char.IsLetterOrDigit))
            {
                return BadRequest(new { message = "Mã phòng không hợp lệ (phải là 6 ký tự chữ hoặc số)." });
            }

            var cuocGoi = await _dbContext.CuocGoi
                .FirstOrDefaultAsync(c => c.MaPhong == maPhong.ToUpper() && !c.DaXoa);

            if (cuocGoi == null)
            {
                return NotFound(new { message = $"Không tìm thấy phòng họp với mã: {maPhong}" });
            }

            // Nếu phòng không còn ai online trong SignalR và phòng đã tạo hơn 1 phút -> Đánh dấu kết thúc
            bool coNguoiOnline = HRM.Api.Hubs.CallHub.CoThanhVienTrongPhong(cuocGoi.MaPhong);
            if (!coNguoiOnline && cuocGoi.TrangThai != "DA_KET_THUC" && cuocGoi.NgayTao.AddMinutes(1) < DateTime.UtcNow)
            {
                cuocGoi.TrangThai = "DA_KET_THUC";
                cuocGoi.ThoiGianKetThuc = DateTime.UtcNow;
                await _dbContext.SaveChangesAsync();
            }

            var response = new CuocGoiResponse
            {
                Id = cuocGoi.Id,
                MaPhong = cuocGoi.MaPhong,
                TenPhong = cuocGoi.TenPhong,
                TrangThai = cuocGoi.TrangThai,
                NgayTao = cuocGoi.NgayTao,
                NguoiTaoId = cuocGoi.NguoiTaoId
            };

            return Ok(response);
        }

        /// <summary>
        /// Chủ phòng kết thúc và xóa phòng họp
        /// </summary>
        [HttpPost("ket-thuc-phong/{maPhong}")]
        public async Task<IActionResult> KetThucPhongAsync(string maPhong)
        {
            if (string.IsNullOrWhiteSpace(maPhong))
            {
                return BadRequest(new { message = "Mã phòng không hợp lệ." });
            }

            var cuocGoi = await _dbContext.CuocGoi
                .FirstOrDefaultAsync(c => c.MaPhong == maPhong.ToUpper());

            if (cuocGoi == null)
            {
                return NotFound(new { message = "Không tìm thấy phòng họp." });
            }

            cuocGoi.TrangThai = "DA_KET_THUC";
            cuocGoi.ThoiGianKetThuc = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync();

            return Ok(new { message = "Đã kết thúc phòng họp thành công." });
        }

        /// <summary>
        /// Lấy danh sách máy chủ STUN/TURN ICE Servers cho WebRTC
        /// </summary>
        [HttpGet("ice-servers")]
        public IActionResult LayDanhSachIceServers()
        {
            var response = new WebRtcConfigResponse();
            var iceServersSection = _configuration.GetSection("WebRtcSettings:IceServers");

            if (iceServersSection.Exists())
            {
                foreach (var serverSection in iceServersSection.GetChildren())
                {
                    var urls = serverSection.GetSection("Urls").Get<System.Collections.Generic.List<string>>() ?? new System.Collections.Generic.List<string>();
                    var username = serverSection["Username"];
                    var credential = serverSection["Credential"];

                    if (urls.Count > 0)
                    {
                        response.IceServers.Add(new IceServerResponse
                        {
                            Urls = urls,
                            Username = username,
                            Credential = credential
                        });
                    }
                }
            }

            // Fallback STUN nếu chưa cấu hình
            if (response.IceServers.Count == 0)
            {
                response.IceServers.Add(new IceServerResponse
                {
                    Urls = new System.Collections.Generic.List<string>
                    {
                        "stun:stun.l.google.com:19302",
                        "stun:stun1.l.google.com:19302"
                    }
                });
            }

            return Ok(response);
        }
    }
}


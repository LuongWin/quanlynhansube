using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using HRM.Application.DTOs.Chat;
using HRM.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

/// <summary>
/// Nhiệm vụ: Tiếp nhận và điều hướng các yêu cầu HTTP API cho phân hệ ChatController.
/// </summary>
namespace HRM.Api.Controllers
{
    [ApiController]
    [Route("api/chat")]
    [Authorize]
    public class ChatController : ControllerBase
    {
        private readonly IChatService _chatService;
        private readonly IHubContext<HRM.Api.Hubs.ChatHub> _hubContext;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly ILogger<ChatController> _logger;

        public ChatController(
            IChatService chatService,
            IHubContext<HRM.Api.Hubs.ChatHub> hubContext,
            IWebHostEnvironment webHostEnvironment,
            ILogger<ChatController> logger)
        {
            _chatService = chatService;
            _hubContext = hubContext;
            _webHostEnvironment = webHostEnvironment;
            _logger = logger;
        }

        /// <summary>
        /// Tiện ích: Trích xuất TaiKhoanId của người dùng hiện tại từ JWT Claims
        /// </summary>
        private Guid LayUserIdHienTai()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (!string.IsNullOrEmpty(userIdStr) && Guid.TryParse(userIdStr, out var userId))
            {
                return userId;
            }
            throw new UnauthorizedAccessException("Không xác định được danh tính người dùng hiện tại.");
        }

        /// <summary>
        /// Tạo hoặc lấy cuộc trò chuyện 1-1
        /// </summary>
        [HttpPost("cuoc-tro-chuyen/truc-tiep")]
        public async Task<IActionResult> TaoHoacLayCuocTroChuyenTrucTiep([FromBody] TaoCuocTroChuyenTrucTiepRequest request)
        {
            var currentUserId = LayUserIdHienTai();
            if (request.ReceiverId == Guid.Empty)
            {
                return BadRequest(new { message = "ReceiverId không hợp lệ" });
            }

            var result = await _chatService.TaoHoacLayCuocTroChuyenTrucTiepAsync(currentUserId, request.ReceiverId);
            return Ok(result);
        }

        /// <summary>
        /// Tạo cuộc trò chuyện nhóm mới
        /// </summary>
        [HttpPost("cuoc-tro-chuyen/nhom")]
        public async Task<IActionResult> TaoCuocTroChuyenNhom([FromBody] TaoCuocTroChuyenNhomRequest request)
        {
            var currentUserId = LayUserIdHienTai();
            var result = await _chatService.TaoCuocTroChuyenNhomAsync(currentUserId, request);
            return Ok(result);
        }

        /// <summary>
        /// Thêm thành viên mới vào nhóm chat
        /// </summary>
        [HttpPost("cuoc-tro-chuyen/{conversationId}/thanh-vien")]
        public async Task<IActionResult> ThemThanhVienVaoNhom(Guid conversationId, [FromBody] ThemThanhVienNhomRequest request)
        {
            var currentUserId = LayUserIdHienTai();
            var memberGuids = new List<Guid>();
            foreach (var idStr in request.ThanhVienIds)
            {
                if (Guid.TryParse(idStr, out var g)) memberGuids.Add(g);
            }

            var result = await _chatService.ThemThanhVienVaoNhomAsync(currentUserId, conversationId, memberGuids);
            return Ok(result);
        }

        /// <summary>
        /// Xóa thành viên khỏi nhóm chat (Chủ phòng) hoặc Tự rời nhóm
        /// </summary>
        [HttpDelete("cuoc-tro-chuyen/{conversationId}/thanh-vien/{memberId}")]
        public async Task<IActionResult> XoaThanhVienKhoiNhom(Guid conversationId, Guid memberId)
        {
            var currentUserId = LayUserIdHienTai();
            var result = await _chatService.XoaThanhVienKhoiNhomAsync(currentUserId, conversationId, memberId);
            return Ok(result);
        }

        /// <summary>
        /// Lấy danh sách cuộc trò chuyện của người dùng hiện tại
        /// </summary>
        [HttpGet("cuoc-tro-chuyen")]
        public async Task<IActionResult> LayDanhSachCuocTroChuyen()
        {
            var currentUserId = LayUserIdHienTai();
            var result = await _chatService.LayDanhSachCuocTroChuyenAsync(currentUserId);
            return Ok(result);
        }

        /// <summary>
        /// Đánh dấu đã đọc tất cả tin nhắn trong cuộc trò chuyện
        /// </summary>
        [HttpPost("cuoc-tro-chuyen/{conversationId}/da-doc")]
        public async Task<IActionResult> DanhDauDaDoc(Guid conversationId)
        {
            var currentUserId = LayUserIdHienTai();
            await _chatService.DanhDauDaDocAsync(conversationId, currentUserId);
            return Ok(new { success = true, message = "Đã đánh dấu đã đọc" });
        }

        /// <summary>
        /// Lấy lịch sử tin nhắn của cuộc trò chuyện kèm giải mã
        /// </summary>
        [HttpGet("cuoc-tro-chuyen/{conversationId}/tin-nhan")]
        public async Task<IActionResult> LayLichSuTinNhan(Guid conversationId, [FromQuery] int skip = 0, [FromQuery] int take = 50)
        {
            var currentUserId = LayUserIdHienTai();
            var result = await _chatService.LayLichSuChatAsync(conversationId, currentUserId, skip, take);
            return Ok(result);
        }

        /// <summary>
        /// Gửi tin nhắn mới (Mã hóa và phát tán qua MassTransit)
        /// </summary>
        [HttpPost("tin-nhan")]
        public async Task<IActionResult> GuiTinNhan([FromBody] GuiTinNhanRequest request)
        {
            var currentUserId = LayUserIdHienTai();
            var result = await _chatService.GuiTinNhanAsync(currentUserId, request);
            return Ok(result);
        }

        /// <summary>
        /// Chỉnh sửa nội dung tin nhắn đã gửi
        /// </summary>
        [HttpPut("tin-nhan/{tinNhanId}")]
        public async Task<IActionResult> ChinhSuaTinNhan(Guid tinNhanId, [FromBody] ChinhSuaTinNhanRequest request)
        {
            var currentUserId = LayUserIdHienTai();
            var success = await _chatService.CapNhatTinNhanAsync(currentUserId, tinNhanId, request.NoiDungMoi);
            if (!success)
            {
                return BadRequest(new { message = "Không thể sửa tin nhắn này hoặc tin nhắn không thuộc về bạn." });
            }

            var thongTinCapNhat = new
            {
                TinNhanId = tinNhanId.ToString(),
                NoiDungMoi = request.NoiDungMoi,
                DaChinhSua = true,
                NgayCapNhat = DateTime.UtcNow
            };
            await _hubContext.Clients.All.SendAsync("MessageEdited", thongTinCapNhat);

            return Ok(new { success = true, message = "Đã cập nhật tin nhắn" });
        }

        /// <summary>
        /// Thu hồi tin nhắn đã gửi
        /// </summary>
        [HttpDelete("tin-nhan/{tinNhanId}")]
        public async Task<IActionResult> ThuHoiTinNhan(Guid tinNhanId)
        {
            var currentUserId = LayUserIdHienTai();
            var success = await _chatService.ThuHoiTinNhanAsync(currentUserId, tinNhanId);
            if (!success)
            {
                return BadRequest(new { message = "Không thể thu hồi tin nhắn này hoặc tin nhắn không thuộc về bạn." });
            }

            var thongTinCapNhat = new
            {
                TinNhanId = tinNhanId.ToString(),
                DaThuHoi = true,
                NgayCapNhat = DateTime.UtcNow
            };
            await _hubContext.Clients.All.SendAsync("MessageRecalled", thongTinCapNhat);

            return Ok(new { success = true, message = "Đã thu hồi tin nhắn" });
        }

        /// <summary>
        /// Tải lên tệp đính kèm tin nhắn (Quét mã độc Windows Defender)
        /// </summary>
        [HttpPost("cuoc-tro-chuyen/{conversationId}/upload-file")]
        [RequestSizeLimit(50 * 1024 * 1024)]
        public async Task<IActionResult> UploadFileChat(Guid conversationId, IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { message = "Vui lòng chọn tệp để tải lên" });
            }

            var currentUserId = LayUserIdHienTai();
            var rootPath = _webHostEnvironment.WebRootPath ?? Path.Combine(_webHostEnvironment.ContentRootPath, "wwwroot");

            using (var stream = file.OpenReadStream())
            {
                var result = await _chatService.UploadFileChatAsync(
                    currentUserId, conversationId, stream, file.FileName, file.Length, rootPath);
                return Ok(result);
            }
        }
    }

    public class ChinhSuaTinNhanRequest
    {
        public string NoiDungMoi { get; set; } = string.Empty;
    }
}


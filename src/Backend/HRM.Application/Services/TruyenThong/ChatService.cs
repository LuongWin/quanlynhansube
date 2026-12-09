using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.DTOs.Chat;
using HRM.Application.Interfaces;
using HRM.Application.Interfaces.Repositories;
using HRM.Application.Interfaces.Services;
using HRM.Domain.Entities;
using MassTransit;
using Microsoft.Extensions.Logging;

/// <summary>
/// Nhiệm vụ: Thực thi logic nghiệp vụ xử lý cho phân hệ ChatService.
/// </summary>
namespace HRM.Application.Services
{
    public class ChatService : IChatService
    {
        private readonly ITinNhanRepository _tinNhanRepository;
        private readonly ICuocTroChuyenRepository _cuocTroChuyenRepository;
        private readonly IEncryptionService _encryptionService;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly IDonViCongViec _donViCongViec;
        private readonly IAntiVirusScanner _antiVirusScanner;
        private readonly ILogger<ChatService> _logger;

        private const string UPLOAD_FOLDER = "uploads";
        private const string CHAT_FILES_FOLDER = "messages";

        public ChatService(
            ITinNhanRepository tinNhanRepository,
            ICuocTroChuyenRepository cuocTroChuyenRepository,
            IEncryptionService encryptionService,
            IPublishEndpoint publishEndpoint,
            IDonViCongViec donViCongViec,
            IAntiVirusScanner antiVirusScanner,
            ILogger<ChatService> logger)
        {
            _tinNhanRepository = tinNhanRepository;
            _cuocTroChuyenRepository = cuocTroChuyenRepository;
            _encryptionService = encryptionService;
            _publishEndpoint = publishEndpoint;
            _donViCongViec = donViCongViec;
            _antiVirusScanner = antiVirusScanner;
            _logger = logger;
        }

        /// <summary>
        /// Xử lý nghiệp vụ lấy dữ liệu: TaoHoacLayCuocTroChuyenTrucTiepAsync
        /// </summary>
        public async Task<CuocTroChuyenDto> TaoHoacLayCuocTroChuyenTrucTiepAsync(Guid currentUserId, Guid receiverId, string? receiverName = null)
        {
            var conversation = await _cuocTroChuyenRepository.TaoHoacLayCuocTroChuyen1To1Async(
                currentUserId, receiverId, receiverName ?? "Chat 1-1");

            var latestMessage = await _tinNhanRepository.LayTinNhanMoiNhatCuaCuocTroChuyenAsync(conversation.Id);
            var unreadCount = await _tinNhanRepository.DemTinNhanChuaDocAsync(conversation.Id, currentUserId);

            return MapToCuocTroChuyenDto(conversation, latestMessage, unreadCount, currentUserId);
        }

        /// <summary>
        /// Xử lý nghiệp vụ thêm mới: TaoCuocTroChuyenNhomAsync
        /// </summary>
        public async Task<CuocTroChuyenDto> TaoCuocTroChuyenNhomAsync(Guid creatorUserId, TaoCuocTroChuyenNhomRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.TenNhom))
            {
                throw new ArgumentException("Tên nhóm không được để trống.");
            }

            var memberGuids = new List<Guid>();
            if (request.ThanhVienIds != null)
            {
                foreach (var idStr in request.ThanhVienIds)
                {
                    if (Guid.TryParse(idStr, out var g) && g != creatorUserId)
                    {
                        memberGuids.Add(g);
                    }
                }
            }

            if (memberGuids.Count < 2)
            {
                throw new ArgumentException("Nhóm chat phải có tối thiểu 2 thành viên khác ngoài bạn (tổng từ 3 người).");
            }

            var conversation = await _cuocTroChuyenRepository.TaoCuocTroChuyenNhomAsync(
                creatorUserId, request.TenNhom, memberGuids, request.MieuTa, request.AnhDaiDien);

            return MapToCuocTroChuyenDto(conversation, null, 0, creatorUserId);
        }

        /// <summary>
        /// Xử lý nghiệp vụ thêm mới: ThemThanhVienVaoNhomAsync
        /// </summary>
        public async Task<CuocTroChuyenDto> ThemThanhVienVaoNhomAsync(Guid currentUserId, Guid cuocTroChuyenId, List<Guid> memberGuids)
        {
            if (memberGuids == null || memberGuids.Count == 0)
            {
                throw new ArgumentException("Danh sách thành viên cần thêm không được rỗng.");
            }

            var updatedConversation = await _cuocTroChuyenRepository.ThemThanhVienVaoNhomAsync(cuocTroChuyenId, memberGuids);
            if (updatedConversation == null)
            {
                throw new KeyNotFoundException("Không tìm thấy cuộc trò chuyện.");
            }

            var latestMessage = await _tinNhanRepository.LayTinNhanMoiNhatCuaCuocTroChuyenAsync(updatedConversation.Id);
            var unreadCount = await _tinNhanRepository.DemTinNhanChuaDocAsync(updatedConversation.Id, currentUserId);

            return MapToCuocTroChuyenDto(updatedConversation, latestMessage, unreadCount, currentUserId);
        }

        /// <summary>
        /// Xử lý nghiệp vụ xóa dữ liệu: XoaThanhVienKhoiNhomAsync
        /// </summary>
        public async Task<CuocTroChuyenDto> XoaThanhVienKhoiNhomAsync(Guid currentUserId, Guid cuocTroChuyenId, Guid memberIdToRemove)
        {
            var existingConv = await _cuocTroChuyenRepository.GetByIdAsync(cuocTroChuyenId);
            if (existingConv == null || existingConv.DaXoa)
            {
                throw new KeyNotFoundException("Không tìm thấy cuộc trò chuyện.");
            }

            // BẢO MẬT PHÂN QUYỀN CHỦ PHÒNG:
            // Nếu xóa người khác (memberIdToRemove != currentUserId): DUY NHẤT Chủ phòng (Người tạo ra phòng chat) mới có quyền kick
            if (memberIdToRemove != currentUserId)
            {
                var isOwner = existingConv.NguoiTaoId.HasValue && existingConv.NguoiTaoId.Value == currentUserId;
                if (!isOwner)
                {
                    throw new UnauthorizedAccessException("Chỉ chủ phòng (người tạo ra nhóm) mới có quyền xóa thành viên khác khỏi nhóm chat.");
                }
            }

            var updatedConversation = await _cuocTroChuyenRepository.XoaThanhVienKhoiNhomAsync(cuocTroChuyenId, memberIdToRemove);
            if (updatedConversation == null)
            {
                throw new KeyNotFoundException("Không tìm thấy cuộc trò chuyện.");
            }

            var latestMessage = await _tinNhanRepository.LayTinNhanMoiNhatCuaCuocTroChuyenAsync(updatedConversation.Id);
            var unreadCount = await _tinNhanRepository.DemTinNhanChuaDocAsync(updatedConversation.Id, currentUserId);

            return MapToCuocTroChuyenDto(updatedConversation, latestMessage, unreadCount, currentUserId);
        }

        /// <summary>
        /// Xử lý nghiệp vụ lấy dữ liệu: LayDanhSachCuocTroChuyenAsync
        /// </summary>
        public async Task<List<CuocTroChuyenDto>> LayDanhSachCuocTroChuyenAsync(Guid taiKhoanId)
        {
            var conversations = await _cuocTroChuyenRepository.LayDanhSachCuocTroChuyenAsync(taiKhoanId);
            var result = new List<CuocTroChuyenDto>();

            foreach (var c in conversations)
            {
                var latestMessage = await _tinNhanRepository.LayTinNhanMoiNhatCuaCuocTroChuyenAsync(c.Id);
                var unreadCount = await _tinNhanRepository.DemTinNhanChuaDocAsync(c.Id, taiKhoanId);
                result.Add(MapToCuocTroChuyenDto(c, latestMessage, unreadCount, taiKhoanId));
            }

            return result;
        }

        /// <summary>
        /// Thực hiện nghiệp vụ: DanhDauDaDocAsync
        /// </summary>
        public async Task DanhDauDaDocAsync(Guid cuocTroChuyenId, Guid taiKhoanId)
        {
            await _tinNhanRepository.DanhDauDaDocAsync(cuocTroChuyenId, taiKhoanId);
        }

        /// <summary>
        /// Xử lý nghiệp vụ lấy dữ liệu: LayLichSuChatAsync
        /// </summary>
        public async Task<List<TinNhanResponse>> LayLichSuChatAsync(Guid cuocTroChuyenId, Guid nguoiYeuCauId, int skip = 0, int take = 50)
        {
            var tinNhans = await _tinNhanRepository.LayLichSuTinNhanAsync(cuocTroChuyenId, skip, take);
            var responses = new List<TinNhanResponse>();

            foreach (var tinNhan in tinNhans)
            {
                string noiDungGiaiMa = string.Empty;
                if (!string.IsNullOrEmpty(tinNhan.NoiDung))
                {
                    try
                    {
                        noiDungGiaiMa = _encryptionService.Decrypt(tinNhan.NoiDung);
                    }
                    catch
                    {
                        noiDungGiaiMa = "[Lỗi giải mã]";
                    }
                }

                responses.Add(new TinNhanResponse
                {
                    Id = tinNhan.Id.ToString(),
                    CuocTroChuyenId = tinNhan.CuocTroChuyenId,
                    NguoiGuiId = tinNhan.NguoiGuiId,
                    NoiDung = noiDungGiaiMa,
                    LoaiNoiDung = tinNhan.LoaiNoiDung,
                    FileUrl = tinNhan.FileUrl,
                    FileName = tinNhan.FileName,
                    FileSize = tinNhan.FileSize,
                    ThoiGianGui = tinNhan.ThoiGianGui,
                    DaThuHoi = tinNhan.DaThuHoi,
                    DaChinhSua = tinNhan.DaChinhSua,
                    NgayCapNhat = tinNhan.NgayCapNhat,
                    TuyenBoCuaToi = tinNhan.NguoiGuiId == nguoiYeuCauId
                });
            }

            return responses;
        }

        /// <summary>
        /// Gửi tin nhắn chat thời gian thực qua SignalR
        /// </summary>
        public async Task<TinNhanResponse> GuiTinNhanAsync(Guid nguoiGuiId, GuiTinNhanRequest request)
        {
            var cuocTroChuyen = await _cuocTroChuyenRepository.GetByIdAsync(request.CuocTroChuyenId);
            if (cuocTroChuyen == null || cuocTroChuyen.DaXoa)
            {
                throw new KeyNotFoundException("Cuộc trò chuyện không tồn tại.");
            }

            // Mã hóa AES-256
            string noiDungMaHoa = string.IsNullOrEmpty(request.NoiDung)
                ? string.Empty
                : _encryptionService.Encrypt(request.NoiDung);

            var tinNhan = new TinNhan
            {
                Id = Guid.NewGuid(),
                CuocTroChuyenId = request.CuocTroChuyenId,
                NguoiGuiId = nguoiGuiId,
                NoiDung = noiDungMaHoa,
                LoaiNoiDung = request.LoaiNoiDung,
                FileUrl = request.FileUrl,
                FileName = request.FileName,
                FileSize = request.FileSize,
                ThoiGianGui = DateTime.UtcNow,
                DaThuHoi = false
            };

            await _tinNhanRepository.ThemTinNhanAsync(tinNhan);

            // Bắn Event qua RabbitMQ (MassTransit)
            var tinNhanEvent = new Domain.Events.TinNhanMoiEvent
            {
                TinNhanId = tinNhan.Id.ToString(),
                CuocTroChuyenId = tinNhan.CuocTroChuyenId,
                NguoiGuiId = tinNhan.NguoiGuiId,
                NoiDung = request.NoiDung, // Gửi nội dung đã giải mã cho Consumer
                LoaiNoiDung = tinNhan.LoaiNoiDung,
                FileUrl = tinNhan.FileUrl,
                FileName = tinNhan.FileName,
                FileSize = tinNhan.FileSize ?? 0,
                ThoiGianGui = tinNhan.ThoiGianGui
            };

            await _publishEndpoint.Publish(tinNhanEvent);

            return new TinNhanResponse
            {
                Id = tinNhan.Id.ToString(),
                CuocTroChuyenId = tinNhan.CuocTroChuyenId,
                NguoiGuiId = tinNhan.NguoiGuiId,
                NoiDung = request.NoiDung,
                LoaiNoiDung = tinNhan.LoaiNoiDung,
                FileUrl = tinNhan.FileUrl,
                FileName = tinNhan.FileName,
                FileSize = tinNhan.FileSize,
                ThoiGianGui = tinNhan.ThoiGianGui,
                DaThuHoi = false,
                TuyenBoCuaToi = true
            };
        }

        /// <summary>
        /// Xử lý nghiệp vụ cập nhật: CapNhatTinNhanAsync
        /// </summary>
        public async Task<bool> CapNhatTinNhanAsync(Guid nguoiYeuCauId, Guid tinNhanId, string noiDungMoi)
        {
            var tinNhan = await _tinNhanRepository.LayTinNhanTheoIdAsync(tinNhanId);
            if (tinNhan == null || tinNhan.NguoiGuiId != nguoiYeuCauId || tinNhan.DaThuHoi)
            {
                return false;
            }

            if (tinNhan.LoaiNoiDung != "text")
            {
                throw new InvalidOperationException("Chỉ có thể sửa tin nhắn văn bản.");
            }

            var encryptedContent = string.IsNullOrEmpty(noiDungMoi) ? string.Empty : _encryptionService.Encrypt(noiDungMoi);
            return await _tinNhanRepository.CapNhatTinNhanAsync(tinNhanId, encryptedContent);
        }

        /// <summary>
        /// Thực hiện nghiệp vụ: ThuHoiTinNhanAsync
        /// </summary>
        public async Task<bool> ThuHoiTinNhanAsync(Guid nguoiYeuCauId, Guid tinNhanId)
        {
            var tinNhan = await _tinNhanRepository.LayTinNhanTheoIdAsync(tinNhanId);
            if (tinNhan == null || tinNhan.NguoiGuiId != nguoiYeuCauId)
            {
                return false;
            }

            return await _tinNhanRepository.ThuHoiTinNhanAsync(tinNhanId);
        }

        /// <summary>
        /// Thực hiện nghiệp vụ: UploadFileChatAsync
        /// </summary>
        public async Task<UploadFileChatResponse> UploadFileChatAsync(Guid currentUserId, Guid cuocTroChuyenId, Stream fileStream, string originalFileName, long fileSize, string rootPath)
        {
            const long maxFileSize = 50 * 1024 * 1024; // 50 MB
            if (fileSize > maxFileSize)
            {
                throw new ArgumentException($"Tệp quá lớn. Kích thước tối đa là 50 MB. Kích thước của bạn: {fileSize / (1024 * 1024)} MB.");
            }

            var allowedExtensions = new[]
            {
                ".doc", ".docx",
                ".xls", ".xlsx", ".csv",
                ".pdf",
                ".txt",
                ".zip", ".rar", ".7z",
                ".jpg", ".jpeg", ".png", ".gif", ".webp"
            };

            var fileExtension = Path.GetExtension(originalFileName).ToLowerInvariant();
            if (!Array.Exists(allowedExtensions, ext => ext == fileExtension))
            {
                throw new ArgumentException($"Định dạng tệp không được phép. Cho phép: {string.Join(", ", allowedExtensions)}");
            }

            var uploadPath = Path.Combine(rootPath, UPLOAD_FOLDER, CHAT_FILES_FOLDER, cuocTroChuyenId.ToString());
            if (!Directory.Exists(uploadPath))
            {
                Directory.CreateDirectory(uploadPath);
            }

            var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(originalFileName)}";
            var filePath = Path.Combine(uploadPath, uniqueFileName);

            using (var destinationStream = new FileStream(filePath, FileMode.Create))
            {
                await fileStream.CopyToAsync(destinationStream);
            }

            // Quét mã độc Windows Defender
            bool isSafe = await _antiVirusScanner.ScanFileAsync(filePath);
            if (!isSafe)
            {
                if (File.Exists(filePath))
                {
                    try { File.Delete(filePath); } catch { }
                }
                throw new InvalidOperationException("CẢNH BÁO AN NINH: Tệp này bị phát hiện có chứa mã độc (Virus / Malware) và đã bị hệ thống xóa bỏ ngay lập tức!");
            }

            var downloadUrl = $"/{UPLOAD_FOLDER}/{CHAT_FILES_FOLDER}/{cuocTroChuyenId}/{uniqueFileName}";

            return new UploadFileChatResponse
            {
                Url = downloadUrl,
                FileName = originalFileName,
                FileSize = fileSize,
                ContentType = GetMimeType(fileExtension)
            };
        }

        /// <summary>
        /// Hàm tiện ích nội bộ: MapToCuocTroChuyenDto
        /// </summary>
        private CuocTroChuyenDto MapToCuocTroChuyenDto(CuocTroChuyen c, TinNhan? latestMessage, int unreadCount, Guid currentUserId)
        {
            TinNhanResponse? latestResponse = null;
            if (latestMessage != null)
            {
                string noiDungGiaiMa = string.Empty;
                if (!string.IsNullOrEmpty(latestMessage.NoiDung))
                {
                    try { noiDungGiaiMa = _encryptionService.Decrypt(latestMessage.NoiDung); }
                    catch { noiDungGiaiMa = "[Lỗi giải mã]"; }
                }

                latestResponse = new TinNhanResponse
                {
                    Id = latestMessage.Id.ToString(),
                    CuocTroChuyenId = latestMessage.CuocTroChuyenId,
                    NguoiGuiId = latestMessage.NguoiGuiId,
                    NoiDung = noiDungGiaiMa,
                    LoaiNoiDung = latestMessage.LoaiNoiDung,
                    FileUrl = latestMessage.FileUrl,
                    FileName = latestMessage.FileName,
                    FileSize = latestMessage.FileSize,
                    ThoiGianGui = latestMessage.ThoiGianGui,
                    DaThuHoi = latestMessage.DaThuHoi,
                    DaChinhSua = latestMessage.DaChinhSua,
                    TuyenBoCuaToi = latestMessage.NguoiGuiId == currentUserId
                };
            }

            return new CuocTroChuyenDto
            {
                Id = c.Id,
                LoaiCuocTroChuyen = c.LoaiCuocTroChuyen,
                TenCuocTroChuyen = c.TenCuocTroChuyen,
                MieuTa = c.MieuTa,
                AnhDaiDien = c.AnhDaiDien,
                NguoiTaoId = c.NguoiTaoId?.ToString(),
                ThanhVienIds = c.DanhSachThanhVien?.Where(tv => !tv.DaXoa).Select(tv => tv.TaiKhoanId.ToString()).ToList() ?? new List<string>(),
                TinNhanMoiNhat = latestResponse,
                SoTinNhanChuaDoc = unreadCount,
                NgayTao = c.NgayTao,
                NgayCapNhat = c.NgayCapNhat
            };
        }

        /// <summary>
        /// Hàm tiện ích nội bộ: GetMimeType
        /// </summary>
        private string GetMimeType(string extension)
        {
            return extension switch
            {
                ".pdf" => "application/pdf",
                ".doc" => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                ".xls" => "application/vnd.ms-excel",
                ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                ".zip" => "application/zip",
                ".rar" => "application/x-rar-compressed",
                _ => "application/octet-stream"
            };
        }
    }
}



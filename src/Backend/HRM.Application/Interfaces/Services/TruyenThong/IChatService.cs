using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using HRM.Application.DTOs.Chat;

/// <summary>
/// Nhiệm vụ: Định nghĩa giao diện hợp đồng (Interface) cho IChatService.
/// </summary>
namespace HRM.Application.Interfaces.Services
{
    public interface IChatService
    {
        /// <summary>
        /// Tạo hoặc lấy cuộc trò chuyện 1-1
        /// </summary>
        Task<CuocTroChuyenDto> TaoHoacLayCuocTroChuyenTrucTiepAsync(Guid currentUserId, Guid receiverId, string? receiverName = null);

        /// <summary>
        /// Tạo cuộc trò chuyện nhóm mới
        /// </summary>
        Task<CuocTroChuyenDto> TaoCuocTroChuyenNhomAsync(Guid creatorUserId, TaoCuocTroChuyenNhomRequest request);

        /// <summary>
        /// Thêm danh sách thành viên mới vào nhóm chat
        /// </summary>
        Task<CuocTroChuyenDto> ThemThanhVienVaoNhomAsync(Guid currentUserId, Guid cuocTroChuyenId, List<Guid> memberGuids);

        /// <summary>
        /// Xóa thành viên khỏi nhóm hoặc Tự rời nhóm (Chỉ Chủ phòng mới có quyền xóa người khác)
        /// </summary>
        Task<CuocTroChuyenDto> XoaThanhVienKhoiNhomAsync(Guid currentUserId, Guid cuocTroChuyenId, Guid memberIdToRemove);

        /// <summary>
        /// Lấy danh sách cuộc trò chuyện của người dùng hiện tại
        /// </summary>
        Task<List<CuocTroChuyenDto>> LayDanhSachCuocTroChuyenAsync(Guid taiKhoanId);

        /// <summary>
        /// Đánh dấu đã đọc tất cả tin nhắn trong cuộc trò chuyện
        /// </summary>
        Task DanhDauDaDocAsync(Guid cuocTroChuyenId, Guid taiKhoanId);

        /// <summary>
        /// Lấy lịch sử tin nhắn của cuộc trò chuyện kèm giải mã AES-256
        /// </summary>
        Task<List<TinNhanResponse>> LayLichSuChatAsync(Guid cuocTroChuyenId, Guid nguoiYeuCauId, int skip = 0, int take = 50);

        /// <summary>
        /// Gửi tin nhắn mới (Mã hóa AES-256 và Publish Event qua MassTransit)
        /// </summary>
        Task<TinNhanResponse> GuiTinNhanAsync(Guid nguoiGuiId, GuiTinNhanRequest request);

        /// <summary>
        /// Cập nhật tin nhắn đã gửi (Chỉ người gửi mới có quyền)
        /// </summary>
        Task<bool> CapNhatTinNhanAsync(Guid nguoiYeuCauId, Guid tinNhanId, string noiDungMoi);

        /// <summary>
        /// Thu hồi tin nhắn đã gửi (Chỉ người gửi mới có quyền)
        /// </summary>
        Task<bool> ThuHoiTinNhanAsync(Guid nguoiYeuCauId, Guid tinNhanId);

        /// <summary>
        /// Tải lên tệp đính kèm tin nhắn (Kiểm tra định dạng, dung lượng và quét mã độc virus Defender)
        /// </summary>
        Task<UploadFileChatResponse> UploadFileChatAsync(Guid currentUserId, Guid cuocTroChuyenId, Stream fileStream, string originalFileName, long fileSize, string rootPath);
    }
}


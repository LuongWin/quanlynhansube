using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using HRM.Application.DTOs.Chat;

namespace HRM.Application.Interfaces.Services
{
    public interface IChatService
    {
        Task<CuocTroChuyenDto> TaoHoacLayCuocTroChuyenTrucTiepAsync(Guid currentUserId, Guid receiverId, string? receiverName = null);

        Task<CuocTroChuyenDto> TaoCuocTroChuyenNhomAsync(Guid creatorUserId, TaoCuocTroChuyenNhomRequest request);

        Task<CuocTroChuyenDto> ThemThanhVienVaoNhomAsync(Guid currentUserId, Guid cuocTroChuyenId, List<Guid> memberGuids);

        Task<CuocTroChuyenDto> XoaThanhVienKhoiNhomAsync(Guid currentUserId, Guid cuocTroChuyenId, Guid memberIdToRemove);

        Task<List<CuocTroChuyenDto>> LayDanhSachCuocTroChuyenAsync(Guid taiKhoanId);

        Task DanhDauDaDocAsync(Guid cuocTroChuyenId, Guid taiKhoanId);

        Task<List<TinNhanResponse>> LayLichSuChatAsync(Guid cuocTroChuyenId, Guid nguoiYeuCauId, int skip = 0, int take = 50);

        Task<TinNhanResponse> GuiTinNhanAsync(Guid nguoiGuiId, GuiTinNhanRequest request);

        Task<bool> CapNhatTinNhanAsync(Guid nguoiYeuCauId, Guid tinNhanId, string noiDungMoi);

        Task<bool> ThuHoiTinNhanAsync(Guid nguoiYeuCauId, Guid tinNhanId);

        Task<UploadFileChatResponse> UploadFileChatAsync(Guid currentUserId, Guid cuocTroChuyenId, Stream fileStream, string originalFileName, long fileSize, string rootPath);
    }
}


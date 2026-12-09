using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using HRM.Application.DTOs.HeThong;

namespace HRM.Application.Interfaces.Services
{
    /// <summary>
    /// Giao diện dịch vụ quản trị Sao lưu và Phục hồi cơ sở dữ liệu
    /// </summary>
    public interface ISaoLuuService
    {
        /// <summary>
        /// Tạo bản sao lưu CSDL mới (Thủ công hoặc Tự động)
        /// </summary>
        Task<KetQuaTaoSaoLuuResponse> TaoBanSaoLuuAsync(bool laTuDong = false, string? ghiChu = null);

        /// <summary>
        /// Lấy danh sách các bản sao lưu đã có
        /// </summary>
        Task<List<ThongTinBanSaoLuuDto>> LayDanhSachBanSaoLuuAsync();

        /// <summary>
        /// Tải nội dung file sao lưu .bak về máy khách
        /// </summary>
        Task<(byte[] DuLieu, string TenFile)?> TaiBanSaoLuuAsync(string tenFile);

        /// <summary>
        /// Xóa một bản sao lưu
        /// </summary>
        Task<bool> XoaBanSaoLuuAsync(string tenFile);

        /// <summary>
        /// Dọn dẹp các bản sao lưu tự động cũ quá số tuần quy định
        /// </summary>
        Task<int> DonDepBanSaoLuuCuAsync(int soTuanLuuTru = 4);
    }
}

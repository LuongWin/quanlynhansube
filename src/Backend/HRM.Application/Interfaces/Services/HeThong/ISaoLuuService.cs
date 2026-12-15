using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using HRM.Application.DTOs.HeThong;

namespace HRM.Application.Interfaces.Services
{
    public interface ISaoLuuService
    {
        Task<KetQuaTaoSaoLuuResponse> TaoBanSaoLuuAsync(bool laTuDong = false, string? ghiChu = null);

        Task<List<ThongTinBanSaoLuuDto>> LayDanhSachBanSaoLuuAsync();

        Task<(byte[] DuLieu, string TenFile)?> TaiBanSaoLuuAsync(string tenFile);

        Task<bool> XoaBanSaoLuuAsync(string tenFile);

        Task<int> DonDepBanSaoLuuCuAsync(int soTuanLuuTru = 4);
    }
}

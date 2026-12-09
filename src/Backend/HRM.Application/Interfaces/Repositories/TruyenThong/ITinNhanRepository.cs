using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HRM.Domain.Entities;

/// <summary>
/// Nhiệm vụ: Định nghĩa giao diện hợp đồng (Interface) cho ITinNhanRepository.
/// </summary>
namespace HRM.Application.Interfaces.Repositories
{
    public interface ITinNhanRepository
    {
        Task<TinNhan> ThemTinNhanAsync(TinNhan tinNhan);
        Task<List<TinNhan>> LayLichSuTinNhanAsync(Guid cuocTroChuyenId, int skip = 0, int take = 50);
        Task DanhDauDaDocAsync(Guid cuocTroChuyenId, Guid taiKhoanId);
        Task<TinNhan?> LayTinNhanMoiNhatCuaCuocTroChuyenAsync(Guid cuocTroChuyenId);
        Task<int> DemTinNhanChuaDocAsync(Guid cuocTroChuyenId, Guid taiKhoanId);
        Task<TinNhan?> LayTinNhanTheoIdAsync(Guid tinNhanId);
        Task<bool> CapNhatTinNhanAsync(Guid tinNhanId, string noiDungMoi);
        Task<bool> ThuHoiTinNhanAsync(Guid tinNhanId);
    }
}


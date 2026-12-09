using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HRM.Domain.Entities;

/// <summary>
/// Nhiệm vụ: Định nghĩa giao diện hợp đồng (Interface) cho ICuocTroChuyenRepository.
/// </summary>
namespace HRM.Application.Interfaces.Repositories
{
    public interface ICuocTroChuyenRepository : IKhoLuuChung<CuocTroChuyen>
    {
        Task<CuocTroChuyen> TaoHoacLayCuocTroChuyen1To1Async(Guid taiKhoanId1, Guid taiKhoanId2, string receiverName = "Chat 1-1");
        Task<CuocTroChuyen> TaoCuocTroChuyenNhomAsync(Guid creatorUserId, string tenNhom, List<Guid> thanhVienIds, string? mieuTa = null, string? anhDaiDien = null);
        Task<List<CuocTroChuyen>> LayDanhSachCuocTroChuyenAsync(Guid taiKhoanId);
        Task<CuocTroChuyen?> ThemThanhVienVaoNhomAsync(Guid cuocTroChuyenId, List<Guid> newMemberGuids);
        Task<CuocTroChuyen?> XoaThanhVienKhoiNhomAsync(Guid cuocTroChuyenId, Guid memberGuidToRemove);
    }
}


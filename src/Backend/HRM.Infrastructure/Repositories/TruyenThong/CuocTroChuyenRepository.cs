using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.Interfaces.Repositories;
using HRM.Domain.Entities;
using HRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Nhiệm vụ: Thực thi các câu lệnh truy vấn CSDL cho CuocTroChuyenRepository.
/// </summary>
namespace HRM.Infrastructure.Repositories
{
    public class CuocTroChuyenRepository : KhoLuuTrungBinh<CuocTroChuyen>, ICuocTroChuyenRepository
    {
        public CuocTroChuyenRepository(ApplicationDbContext dbContext) : base(dbContext)
        {
        }

        /// <summary>
        /// Tạo hoặc lấy cuộc trò chuyện 1-1 giữa 2 tài khoản
        /// </summary>
        public async Task<CuocTroChuyen> TaoHoacLayCuocTroChuyen1To1Async(Guid taiKhoanId1, Guid taiKhoanId2, string receiverName = "Chat 1-1")
        {
            // Tự động chuẩn hóa TaiKhoanId nếu truyền nhầm NhanVienId
            var tk1Exists = await _dbContext.TaiKhoan.AnyAsync(tk => tk.Id == taiKhoanId1);
            if (!tk1Exists)
            {
                var nv1 = await _dbContext.NhanVien.FirstOrDefaultAsync(nv => nv.Id == taiKhoanId1);
                if (nv1 != null)
                {
                    taiKhoanId1 = nv1.TaiKhoanId;
                }
            }

            var tk2Exists = await _dbContext.TaiKhoan.AnyAsync(tk => tk.Id == taiKhoanId2);
            if (!tk2Exists)
            {
                var nv2 = await _dbContext.NhanVien.FirstOrDefaultAsync(nv => nv.Id == taiKhoanId2);
                if (nv2 != null)
                {
                    taiKhoanId2 = nv2.TaiKhoanId;
                }
            }

            // Tìm cuộc trò chuyện 1-1 đã tồn tại chứa cả 2 tài khoản
            var existingConversation = await _dbContext.CuocTroChuyen
                .Include(c => c.DanhSachThanhVien)
                .Where(c => c.LoaiCuocTroChuyen == 0 && !c.DaXoa)
                .Where(c => c.DanhSachThanhVien.Any(tv => tv.TaiKhoanId == taiKhoanId1 && !tv.DaXoa) &&
                            c.DanhSachThanhVien.Any(tv => tv.TaiKhoanId == taiKhoanId2 && !tv.DaXoa))
                .FirstOrDefaultAsync();

            if (existingConversation != null)
            {
                return existingConversation;
            }

            // Chưa có -> Tạo mới cuộc trò chuyện 1-1
            var newConversation = new CuocTroChuyen
            {
                Id = Guid.NewGuid(),
                LoaiCuocTroChuyen = 0, // 0: 1-1
                TenCuocTroChuyen = receiverName,
                NguoiTaoId = taiKhoanId1,
                NgayTao = DateTime.UtcNow,
                DanhSachThanhVien = new List<ThanhVienCuocTroChuyen>
                {
                    new ThanhVienCuocTroChuyen { Id = Guid.NewGuid(), TaiKhoanId = taiKhoanId1, VaiTroThanhVien = 1, NgayTao = DateTime.UtcNow },
                    new ThanhVienCuocTroChuyen { Id = Guid.NewGuid(), TaiKhoanId = taiKhoanId2, VaiTroThanhVien = 2, NgayTao = DateTime.UtcNow }
                }
            };

            await _dbContext.CuocTroChuyen.AddAsync(newConversation);
            await _dbContext.SaveChangesAsync();

            return newConversation;
        }

        /// <summary>
        /// Tạo cuộc trò chuyện nhóm mới
        /// </summary>
        public async Task<CuocTroChuyen> TaoCuocTroChuyenNhomAsync(Guid creatorUserId, string tenNhom, List<Guid> thanhVienIds, string? mieuTa = null, string? anhDaiDien = null)
        {
            var normalizedMemberGuids = new HashSet<Guid>();

            var creatorExists = await _dbContext.TaiKhoan.AnyAsync(tk => tk.Id == creatorUserId);
            if (!creatorExists)
            {
                var nv = await _dbContext.NhanVien.FirstOrDefaultAsync(n => n.Id == creatorUserId);
                if (nv != null) creatorUserId = nv.TaiKhoanId;
            }
            normalizedMemberGuids.Add(creatorUserId);

            foreach (var mId in thanhVienIds)
            {
                var exists = await _dbContext.TaiKhoan.AnyAsync(tk => tk.Id == mId);
                if (exists)
                {
                    normalizedMemberGuids.Add(mId);
                }
                else
                {
                    var nv = await _dbContext.NhanVien.FirstOrDefaultAsync(n => n.Id == mId);
                    if (nv != null)
                    {
                        normalizedMemberGuids.Add(nv.TaiKhoanId);
                    }
                }
            }

            var newConversation = new CuocTroChuyen
            {
                Id = Guid.NewGuid(),
                LoaiCuocTroChuyen = 1, // 1: Nhóm
                TenCuocTroChuyen = tenNhom,
                MieuTa = mieuTa,
                AnhDaiDien = anhDaiDien,
                NguoiTaoId = creatorUserId,
                NgayTao = DateTime.UtcNow,
                DanhSachThanhVien = normalizedMemberGuids.Select(memberId => new ThanhVienCuocTroChuyen
                {
                    Id = Guid.NewGuid(),
                    TaiKhoanId = memberId,
                    VaiTroThanhVien = (memberId == creatorUserId) ? 1 : 2, // 1: Admin, 2: Member
                    NgayTao = DateTime.UtcNow
                }).ToList()
            };

            await _dbContext.CuocTroChuyen.AddAsync(newConversation);
            await _dbContext.SaveChangesAsync();

            return newConversation;
        }

        /// <summary>
        /// Lấy danh sách cuộc trò chuyện của một tài khoản kèm tin nhắn mới nhất
        /// </summary>
        public async Task<List<CuocTroChuyen>> LayDanhSachCuocTroChuyenAsync(Guid taiKhoanId)
        {
            return await _dbContext.CuocTroChuyen
                .Include(c => c.DanhSachThanhVien.Where(tv => !tv.DaXoa))
                .Where(c => !c.DaXoa && c.DanhSachThanhVien.Any(tv => tv.TaiKhoanId == taiKhoanId && !tv.DaXoa))
                .OrderByDescending(c => c.NgayCapNhat ?? c.NgayTao)
                .ToListAsync();
        }

        /// <summary>
        /// Thêm danh sách thành viên mới vào nhóm chat
        /// </summary>
        public async Task<CuocTroChuyen?> ThemThanhVienVaoNhomAsync(Guid cuocTroChuyenId, List<Guid> newMemberGuids)
        {
            var conversation = await _dbContext.CuocTroChuyen
                .Include(c => c.DanhSachThanhVien)
                .FirstOrDefaultAsync(c => c.Id == cuocTroChuyenId && !c.DaXoa);

            if (conversation == null) return null;

            foreach (var mId in newMemberGuids)
            {
                var memberGuid = mId;
                var exists = await _dbContext.TaiKhoan.AnyAsync(tk => tk.Id == memberGuid);
                if (!exists)
                {
                    var nv = await _dbContext.NhanVien.FirstOrDefaultAsync(n => n.Id == memberGuid);
                    if (nv != null) memberGuid = nv.TaiKhoanId;
                }

                // Tìm trực tiếp trong bảng ThanhVienCuocTroChuyen
                var existing = await _dbContext.ThanhVienCuocTroChuyen
                    .FirstOrDefaultAsync(tv => tv.CuocTroChuyenId == cuocTroChuyenId && tv.TaiKhoanId == memberGuid);

                if (existing != null)
                {
                    if (existing.DaXoa)
                    {
                        existing.DaXoa = false;
                        existing.NgayRoiDi = null;
                        existing.NgayCapNhat = DateTime.UtcNow;
                        _dbContext.Entry(existing).State = EntityState.Modified;
                    }
                }
                else
                {
                    var newTv = new ThanhVienCuocTroChuyen
                    {
                        Id = Guid.NewGuid(),
                        CuocTroChuyenId = cuocTroChuyenId,
                        TaiKhoanId = memberGuid,
                        VaiTroThanhVien = 2, // Member
                        NgayTao = DateTime.UtcNow,
                        DaXoa = false
                    };
                    await _dbContext.ThanhVienCuocTroChuyen.AddAsync(newTv);
                }
            }

            conversation.NgayCapNhat = DateTime.UtcNow;
            _dbContext.Entry(conversation).State = EntityState.Modified;
            await _dbContext.SaveChangesAsync();

            // Re-load danh sách thành viên mới nhất
            await _dbContext.Entry(conversation)
                .Collection(c => c.DanhSachThanhVien)
                .Query()
                .LoadAsync();

            return conversation;
        }

        /// <summary>
        /// Xóa thành viên khỏi nhóm chat (hoặc rời nhóm)
        /// </summary>
        public async Task<CuocTroChuyen?> XoaThanhVienKhoiNhomAsync(Guid cuocTroChuyenId, Guid memberGuidToRemove)
        {
            var conversation = await _dbContext.CuocTroChuyen
                .Include(c => c.DanhSachThanhVien)
                .FirstOrDefaultAsync(c => c.Id == cuocTroChuyenId && !c.DaXoa);

            if (conversation == null) return null;

            var exists = await _dbContext.TaiKhoan.AnyAsync(tk => tk.Id == memberGuidToRemove);
            if (!exists)
            {
                var nv = await _dbContext.NhanVien.FirstOrDefaultAsync(n => n.Id == memberGuidToRemove);
                if (nv != null) memberGuidToRemove = nv.TaiKhoanId;
            }

            var member = await _dbContext.ThanhVienCuocTroChuyen
                .FirstOrDefaultAsync(tv => tv.CuocTroChuyenId == cuocTroChuyenId && tv.TaiKhoanId == memberGuidToRemove && !tv.DaXoa);

            if (member != null)
            {
                member.DaXoa = true;// xóa mềm 
                member.NgayRoiDi = DateTime.UtcNow;
                member.NgayCapNhat = DateTime.UtcNow;
                _dbContext.Entry(member).State = EntityState.Modified;
            }

            conversation.NgayCapNhat = DateTime.UtcNow;
            _dbContext.Entry(conversation).State = EntityState.Modified;
            await _dbContext.SaveChangesAsync();

            // Re-load danh sách thành viên mới nhất
            await _dbContext.Entry(conversation)
                .Collection(c => c.DanhSachThanhVien)
                .Query()
                .LoadAsync();

            return conversation;
        }
    }
}


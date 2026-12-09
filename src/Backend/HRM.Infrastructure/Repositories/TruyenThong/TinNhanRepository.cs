using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.Interfaces.Repositories;
using HRM.Domain.Entities;
using HRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Nhiệm vụ: Thực thi các câu lệnh truy vấn CSDL cho TinNhanRepository.
/// </summary>
namespace HRM.Infrastructure.Repositories
{
    public class TinNhanRepository : ITinNhanRepository
    {
        private readonly ApplicationDbContext _dbContext;

        public TinNhanRepository(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<TinNhan> ThemTinNhanAsync(TinNhan tinNhan)
        {
            if (tinNhan.Id == Guid.Empty)
            {
                tinNhan.Id = Guid.NewGuid();
            }

            await _dbContext.TinNhan.AddAsync(tinNhan);

            // Cập nhật NgayCapNhat cho cuộc trò chuyện
            var cuocTroChuyen = await _dbContext.CuocTroChuyen.FindAsync(tinNhan.CuocTroChuyenId);
            if (cuocTroChuyen != null)
            {
                cuocTroChuyen.NgayCapNhat = DateTime.UtcNow;
            }

            // Đánh dấu người gửi đã đọc tin nhắn của chính mình
            await _dbContext.TinNhanDaDoc.AddAsync(new TinNhanDaDoc
            {
                TinNhanId = tinNhan.Id,
                TaiKhoanId = tinNhan.NguoiGuiId,
                ThoiGianDoc = DateTime.UtcNow
            });

            await _dbContext.SaveChangesAsync();
            return tinNhan;
        }

        public async Task<List<TinNhan>> LayLichSuTinNhanAsync(Guid cuocTroChuyenId, int skip = 0, int take = 50)
        {
            return await _dbContext.TinNhan
                .Where(t => t.CuocTroChuyenId == cuocTroChuyenId && !t.DaXoa)
                .OrderByDescending(t => t.ThoiGianGui)
                .Skip(skip)
                .Take(take)
                .ToListAsync();
        }

        /// <summary>
        /// Thực thi phương thức: DanhDauDaDocAsync
        /// </summary>
        public async Task DanhDauDaDocAsync(Guid cuocTroChuyenId, Guid taiKhoanId)
        {
            // Lấy danh sách ID các tin nhắn chưa được đánh dấu đọc bởi taiKhoanId
            var unreadMessageIds = await _dbContext.TinNhan
                .Where(t => t.CuocTroChuyenId == cuocTroChuyenId && !t.DaXoa)
                .Where(t => !_dbContext.TinNhanDaDoc.Any(d => d.TinNhanId == t.Id && d.TaiKhoanId == taiKhoanId && !d.DaXoa))
                .Select(t => t.Id)
                .ToListAsync();

            if (unreadMessageIds.Count > 0)
            {
                var readRecords = unreadMessageIds.Select(msgId => new TinNhanDaDoc
                {
                    TinNhanId = msgId,
                    TaiKhoanId = taiKhoanId,
                    ThoiGianDoc = DateTime.UtcNow
                });

                await _dbContext.TinNhanDaDoc.AddRangeAsync(readRecords);
                await _dbContext.SaveChangesAsync();
            }
        }

        public async Task<TinNhan?> LayTinNhanMoiNhatCuaCuocTroChuyenAsync(Guid cuocTroChuyenId)
        {
            return await _dbContext.TinNhan
                .Where(t => t.CuocTroChuyenId == cuocTroChuyenId && !t.DaXoa)
                .OrderByDescending(t => t.ThoiGianGui)
                .FirstOrDefaultAsync();
        }

        public async Task<int> DemTinNhanChuaDocAsync(Guid cuocTroChuyenId, Guid taiKhoanId)
        {
            return await _dbContext.TinNhan
                .Where(t => t.CuocTroChuyenId == cuocTroChuyenId && !t.DaXoa && t.NguoiGuiId != taiKhoanId)
                .Where(t => !_dbContext.TinNhanDaDoc.Any(d => d.TinNhanId == t.Id && d.TaiKhoanId == taiKhoanId && !d.DaXoa))
                .CountAsync();
        }

        public async Task<TinNhan?> LayTinNhanTheoIdAsync(Guid tinNhanId)
        {
            return await _dbContext.TinNhan.FirstOrDefaultAsync(t => t.Id == tinNhanId && !t.DaXoa);
        }

        public async Task<bool> CapNhatTinNhanAsync(Guid tinNhanId, string noiDungMoi)
        {
            var tinNhan = await _dbContext.TinNhan.FirstOrDefaultAsync(t => t.Id == tinNhanId && !t.DaXoa);
            if (tinNhan == null) return false;

            tinNhan.NoiDung = noiDungMoi;
            tinNhan.DaChinhSua = true;
            tinNhan.NgayCapNhat = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ThuHoiTinNhanAsync(Guid tinNhanId)
        {
            var tinNhan = await _dbContext.TinNhan.FirstOrDefaultAsync(t => t.Id == tinNhanId && !t.DaXoa);
            if (tinNhan == null) return false;

            tinNhan.DaThuHoi = true;
            tinNhan.NoiDung = "Tin nhắn đã bị thu hồi";
            tinNhan.FileUrl = null;
            tinNhan.FileName = null;
            tinNhan.NgayCapNhat = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}


using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.Interfaces.Repositories;
using HRM.Domain.Entities;
using HRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HRM.Infrastructure.Repositories;

/// <summary>
/// Repository quản lý truy vấn dữ liệu Đơn Từ / Xin Nghỉ Phép (DonTu)
/// </summary>
public class DonTuRepository : KhoLuuChung<DonTu>, IDonTuRepository
{
    public DonTuRepository(ApplicationDbContext dbContext) : base(dbContext) { }

    /// <summary>
    /// Lấy danh sách các đơn từ đang chờ một cấp quản lý phê duyệt
    /// </summary>
    public async Task<List<DonTu>> LayDanhSachChoDuyetCuaQuanLyAsync(Guid quanLyId)
    {
        return await _dbContext.DonTu
            // .Include: JOIN sang bảng NhanVien để hiển thị họ tên người làm đơn xin nghỉ
            .Include(d => d.NhanVien)
            // .Where: Lọc đơn có NguoiDuyetId là quản lý hiện tại và chưa bị xóa
            .Where(d => d.NguoiDuyetId == quanLyId && !d.DaXoa)
            // .OrderByDescending: Đơn gửi gần nhất hiển thị lên đầu
            .OrderByDescending(d => d.NgayTao)
            // .ToListAsync: Thực thi SQL trả về danh sách
            .ToListAsync();
    }

    /// <summary>
    /// Lấy toàn bộ lịch sử đơn từ của một nhân viên đã tạo
    /// </summary>
    public async Task<List<DonTu>> LayLichSuDonTuCuaNhanVienAsync(Guid nhanVienId)
    {
        return await _dbContext.DonTu
            // .Include: JOIN lấy họ tên của người duyệt đơn (Trưởng phòng/Quản lý)
            .Include(d => d.NguoiDuyet)
            // .Where: Lọc theo đúng nhân viên làm đơn
            .Where(d => d.NhanVienId == nhanVienId && !d.DaXoa)
            // .OrderByDescending: Đơn mới nhất lên đầu
            .OrderByDescending(d => d.NgayTao)
            // .ToListAsync: Trả về danh sách
            .ToListAsync();
    }
}


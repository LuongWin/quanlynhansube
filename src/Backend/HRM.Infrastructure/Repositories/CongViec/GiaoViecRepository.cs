using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.Interfaces.Repositories;
using HRM.Domain.Entities;
using HRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HRM.Infrastructure.Repositories;

public class GiaoViecRepository : KhoLuuChung<GiaoViec>, IGiaoViecRepository
{
    public GiaoViecRepository(ApplicationDbContext dbContext) : base(dbContext) { }

    public async Task<List<GiaoViec>> LayDanhSachTheoDuAnAsync(Guid duAnId)
    {
        return await _dbContext.GiaoViec
            // .Include: JOIN sang bảng NhanVien để hiển thị tên và avatar của người được giao việc
            .Include(g => g.NguoiNhanViec)
            // .Where: Lọc công việc theo mã dự án và chưa bị xóa
            .Where(g => g.DuAnId == duAnId && !g.DaXoa)
            // .OrderByDescending: Sắp xếp theo ngày tạo mới nhất lên đầu
            .OrderByDescending(g => g.NgayTao)
            // .ToListAsync: Thực thi câu lệnh SQL trả về danh sách
            .ToListAsync();
    }

    public async Task<List<GiaoViec>> LayDanhSachTheoNhanVienAsync(Guid nhanVienId)
    {
        return await _dbContext.GiaoViec
            // .Include: JOIN sang bảng DuAn để biết công việc này thuộc dự án nào
            .Include(g => g.DuAn)
            // .Where: Lọc theo người nhận việc và chưa bị xóa
            .Where(g => g.NguoiNhanViecId == nhanVienId && !g.DaXoa)
            // .OrderBy: Sắp xếp theo hạn chót (Deadline) từ gần nhất đến xa nhất để ưu tiên làm trước
            .OrderBy(g => g.NgayHanChot)
            // .ToListAsync: Trả về danh sách
            .ToListAsync();
    }
}


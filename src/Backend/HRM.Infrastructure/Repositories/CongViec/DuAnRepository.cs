using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.Interfaces.Repositories;
using HRM.Domain.Entities;
using HRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HRM.Infrastructure.Repositories;

public class DuAnRepository : KhoLuuChung<DuAn>, IDuAnRepository
{
    public DuAnRepository(ApplicationDbContext dbContext) : base(dbContext) { }

    public async Task<DuAn?> LayChiTietKemThanhVienAsync(Guid duAnId)
    {
        return await _dbContext.DuAn
            // .Include: JOIN sang bảng trung gian ThanhVienDuAn (lọc chỉ lấy thành viên chưa bị xóa)
            .Include(d => d.ThanhVienDuAns.Where(t => !t.DaXoa))
                // .ThenInclude: Kỹ thuật lồng 2 cấp, từ ThanhVienDuAn JOIN tiếp sang bảng NhanVien để lấy họ tên
                .ThenInclude(t => t.NhanVien)
            // .Include: JOIN sang bảng GiaoViec để lấy các task công việc thuộc dự án này
            .Include(d => d.GiaoViecs.Where(c => !c.DaXoa))
            // .FirstOrDefaultAsync: Lấy dự án khớp ID và chưa bị xóa
            .FirstOrDefaultAsync(d => d.Id == duAnId && !d.DaXoa);
    }

    public async Task<List<DuAn>> LayDanhSachDuAnCuaNhanVienAsync(Guid nhanVienId)
    {
        return await _dbContext.DuAn
            // .Include: JOIN nạp trước danh sách thành viên dự án
            .Include(d => d.ThanhVienDuAns.Where(t => !t.DaXoa))
            // .Where: Điều kiện OR - Nhân viên là người tạo dự án HOẶC có tên trong danh sách thành viên
            .Where(d => !d.DaXoa && (d.NguoiTaoId == nhanVienId || d.ThanhVienDuAns.Any(t => t.NhanVienId == nhanVienId && !t.DaXoa)))
            // .ToListAsync: Thực thi truy vấn SQL và trả về danh sách dự án
            .ToListAsync();
    }
}


using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.Interfaces.Repositories;
using HRM.Domain.Entities;
using HRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HRM.Infrastructure.Repositories;

public class PhongBanRepository : KhoLuuChung<PhongBan>, IPhongBanRepository
{
    public PhongBanRepository(ApplicationDbContext dbContext) : base(dbContext) { }

    public async Task<PhongBan?> LayChiTietTheoIdAsync(Guid id)
    {
        return await _dbContext.PhongBan
            // .Include: JOIN sang bảng NhanVien để lấy họ tên và thông tin Trưởng phòng
            .Include(p => p.TruongPhong)
            // .Include kèm lọc: JOIN lấy danh sách nhân viên đang làm việc (bỏ qua nhân viên đã xóa mềm)
            .Include(p => p.NhanViens.Where(n => !n.DaXoa))
            // .FirstOrDefaultAsync: Lấy phòng ban khớp ID và chưa bị xóa
            .FirstOrDefaultAsync(p => p.Id == id && !p.DaXoa);
    }

    public async Task<List<PhongBan>> LayDanhSachKemTruongPhongAsync()
    {
        return await _dbContext.PhongBan
            // .Include: Tự động JOIN lấy thông tin Trưởng phòng cho tất cả các phòng ban
            .Include(p => p.TruongPhong)
            // .Where: Chỉ lấy các phòng ban còn hoạt động (DaXoa == false)
            .Where(p => !p.DaXoa)
            // .ToListAsync: Thực thi truy vấn SQL và trả về danh sách List<PhongBan>
            .ToListAsync();
    }
}


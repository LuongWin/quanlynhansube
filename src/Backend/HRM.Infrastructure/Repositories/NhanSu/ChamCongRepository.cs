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
/// Repository quản lý truy vấn dữ liệu Chấm Công (ChamCong)
/// </summary>
public class ChamCongRepository : KhoLuuChung<ChamCong>, IChamCongRepository
{
    public ChamCongRepository(ApplicationDbContext dbContext) : base(dbContext) { }

    /// <summary>
    /// Lấy toàn bộ lịch sử điểm danh/chấm công của một nhân viên trong một tháng cụ thể
    /// </summary>
    public async Task<List<ChamCong>> LayLichSuChamCongTheoThangAsync(Guid nhanVienId, int thang, int nam)
    {
        return await _dbContext.ChamCong
            // .Where: Lọc dữ liệu SQL theo đúng nhân viên, đúng tháng, đúng năm và chưa bị xóa
            .Where(c => c.NhanVienId == nhanVienId && c.NgayChamCong.Month == thang && c.NgayChamCong.Year == nam && !c.DaXoa)
            // .OrderBy: Sắp xếp kết quả theo thứ tự ngày từ ngày 1 đến ngày cuối tháng (Tăng dần)
            .OrderBy(c => c.NgayChamCong)
            // .ToListAsync: Thực thi câu lệnh SQL và trả về kết quả
            .ToListAsync();
    }
}


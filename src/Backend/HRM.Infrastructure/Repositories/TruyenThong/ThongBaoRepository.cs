using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.Interfaces.Repositories;
using HRM.Domain.Entities;
using HRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HRM.Infrastructure.Repositories;

public class ThongBaoRepository : KhoLuuChung<ThongBao>, IThongBaoRepository
{
    public ThongBaoRepository(ApplicationDbContext dbContext) : base(dbContext) { }

    public async Task<List<ThongBao>> LayDanhSachThongBaoChoNhanVienAsync(Guid nhanVienId, int pageIndex = 1, int pageSize = 20)
    {
        return await _dbContext.ThongBao
            // .Include: JOIN sang bảng phân phối ThongBaoNguoiNhan để lấy trạng thái Đã đọc / Chưa đọc
            .Include(t => t.ThongBaoNguoiNhans)
            // .Where: Lọc thông báo chưa xóa và có tên nhân viên trong danh sách người nhận
            .Where(t => !t.DaXoa && t.ThongBaoNguoiNhans.Any(n => n.NhanVienId == nhanVienId))
            // .OrderByDescending: Thông báo mới nhất lên đầu
            .OrderByDescending(t => t.NgayTao)
            // .Skip: Bỏ qua (Trang - 1) * Kích thước trang (Kỹ thuật phân trang SQL OFFSET)
            .Skip((pageIndex - 1) * pageSize)
            // .Take: Chỉ lấy đúng số lượng bản ghi của 1 trang (Kỹ thuật phân trang SQL FETCH NEXT)
            .Take(pageSize)
            // .ToListAsync: Thực thi SQL trả về danh sách trang hiện tại
            .ToListAsync();
    }

    public async Task<int> DemThongBaoChuaDocAsync(Guid nhanVienId)
    {
        return await _dbContext.ThongBaoNguoiNhan
            // .CountAsync: Đếm số bản ghi trong CSDL (SQL COUNT(*)) khớp điều kiện đúng nhân viên và chưa đọc (DaDoc == false)
            .CountAsync(n => n.NhanVienId == nhanVienId && !n.DaDoc);
    }
}


using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.Interfaces.Repositories;
using HRM.Domain.Entities;
using HRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HRM.Infrastructure.Repositories;

public class NhanVienRepository : KhoLuuChung<NhanVien>, INhanVienRepository
{
    public NhanVienRepository(ApplicationDbContext dbContext) : base(dbContext) { }

    public async Task<NhanVien?> LayChiTietTheoIdAsync(Guid id)
    {
        return await _dbContext.NhanVien
            // .Include: Kỹ thuật Eager Loading trong EF Core để tự động JOIN sang bảng PhongBan (Lấy tên phòng ban)
            .Include(n => n.PhongBan)
            // .Include: JOIN sang bảng ChucVu (Lấy tên chức vụ và cấp bậc lương)
            .Include(n => n.ChucVu)
            // .Include: JOIN ngược lại bảng NhanVien để lấy thông tin người Quản lý trực tiếp
            .Include(n => n.QuanLyTrucTiep)
            // .Include: JOIN sang bảng TaiKhoan để lấy tên đăng nhập và email
            .Include(n => n.TaiKhoan)
            // .FirstOrDefaultAsync: Tìm bản ghi đầu tiên khớp điều kiện ID và chưa bị xóa mềm (DaXoa == false)
            .FirstOrDefaultAsync(n => n.Id == id && !n.DaXoa);
    }

    public async Task<List<NhanVien>> LayDanhSachTheoPhongBanAsync(Guid phongBanId)
    {
        return await _dbContext.NhanVien
            // .Where: Lọc dữ liệu SQL WHERE PhongBanId = @phongBanId AND DaXoa = 0
            .Where(n => n.PhongBanId == phongBanId && !n.DaXoa)
            // .ToListAsync: Thực thi câu lệnh SQL và đóng gói kết quả thành danh sách List<NhanVien>
            .ToListAsync();
    }

    public async Task<bool> KiemTraTonTaiMaNhanVienAsync(string maNhanVien, Guid? boQuaId = null)
    {
        return await _dbContext.NhanVien
            // .AnyAsync: Trả về true/false cực nhanh (EF Core sinh SQL EXISTS) thay vì tải toàn bộ bản ghi
            .AnyAsync(n => n.MaNhanVien == maNhanVien && !n.DaXoa && (!boQuaId.HasValue || n.Id != boQuaId.Value));
    }
}


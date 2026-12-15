using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.Interfaces.Repositories;
using HRM.Domain.Entities;
using HRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HRM.Infrastructure.Repositories;

public class TaiKhoanRepository : KhoLuuChung<TaiKhoan>, ITaiKhoanRepository
{
    public TaiKhoanRepository(ApplicationDbContext dbContext) : base(dbContext) { }

    public async Task<TaiKhoan?> LayTheoTenDangNhapKemVaiTroAsync(string tenDangNhap)
    {
        return await _dbContext.TaiKhoan
            // .Include: JOIN sang bảng trung gian TaiKhoan_VaiTro
            .Include(t => t.TaiKhoan_VaiTros)
                // .ThenInclude: JOIN tiếp sang bảng VaiTro để lấy tên quyền (ADMIN, HR, EMPLOYEE...)
                .ThenInclude(tv => tv.VaiTro)
            // .FirstOrDefaultAsync: Lấy tài khoản khớp tên đăng nhập và chưa bị xóa mềm
            .FirstOrDefaultAsync(t => t.TenDangNhap == tenDangNhap && !t.DaXoa);
    }

    // Tìm tài khoản theo Email kèm nạp sẵn danh sách Vai trò phục vụ Quên mật khẩu / Gửi OTP
    public async Task<TaiKhoan?> LayTheoEmailKemVaiTroAsync(string email)
    {
        return await _dbContext.TaiKhoan
            // .Include: JOIN bảng trung gian
            .Include(t => t.TaiKhoan_VaiTros)
                // .ThenInclude: JOIN bảng VaiTro
                .ThenInclude(tv => tv.VaiTro)
            // .FirstOrDefaultAsync: Lấy tài khoản khớp email và chưa bị xóa
            .FirstOrDefaultAsync(t => t.Email == email && !t.DaXoa);
    }

    public async Task<List<string>> LayDanhSachTenVaiTroAsync(Guid taiKhoanId)
    {
        return await _dbContext.TaiKhoan_VaiTro
            // .Include: JOIN sang bảng VaiTro
            .Include(tv => tv.VaiTro)
            // .Where: Lọc theo đúng tài khoản
            .Where(tv => tv.TaiKhoanId == taiKhoanId)
            // .Select: Chỉ trích xuất cột chuỗi TenVaiTro (ví dụ: ["ADMIN", "MANAGER"]) thay vì lấy toàn bộ Object
            .Select(tv => tv.VaiTro.TenVaiTro)
            // .ToListAsync: Đóng gói thành danh sách chuỗi List<string>
            .ToListAsync();
    }
}


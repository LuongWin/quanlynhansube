using System;
using System.Linq;
using System.Threading.Tasks;
using HRM.Domain.Entities;
using HRM.Domain.Enums;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn KhoiTaoDuLieu trong hệ thống HRM.
/// </summary>
namespace HRM.Infrastructure.Data
{
    public static class KhoiTaoDuLieu
    {
        public static async Task SeedAsync(ApplicationDbContext context)
        {
            await context.Database.MigrateAsync();



            var targetRoles = new[]
            {
                new { Ten = "Quản trị viên", Ma = "ADMIN", Cap = 4 },
                new { Ten = "Giám đốc", Ma = "DIRECTOR", Cap = 3 },
                new { Ten = "Quản lý", Ma = "MANAGER", Cap = 2 },
                new { Ten = "Nhân viên", Ma = "USER", Cap = 1 }
            };

            var existingRoles = await context.VaiTro.ToListAsync();
            
            // Xử lý đổi tên các vai trò cũ nếu chưa có vai trò tương ứng
            foreach (var existingRole in existingRoles)
            {
                if (!targetRoles.Any(t => t.Ma == existingRole.MaVaiTro))
                {
                    if (existingRole.MaVaiTro == "HR" && !existingRoles.Any(r => r.MaVaiTro == "DIRECTOR"))
                    {
                        existingRole.MaVaiTro = "DIRECTOR";
                        existingRole.TenVaiTro = "Giám đốc";
                        existingRole.CapVaiTro = 3;
                    }
                    else if (existingRole.MaVaiTro == "LEADER" && !existingRoles.Any(r => r.MaVaiTro == "MANAGER"))
                    {
                        existingRole.MaVaiTro = "MANAGER";
                        existingRole.TenVaiTro = "Quản lý";
                        existingRole.CapVaiTro = 2;
                    }
                    else 
                    {
                        try 
                        {
                            context.VaiTro.Remove(existingRole);
                        } 
                        catch {}
                    }
                }
            }
            await context.SaveChangesAsync();

            // Load lại danh sách sau khi đổi/xóa để lọc trùng trong bộ nhớ (In-Memory LINQ)
            var refreshedRoles = await context.VaiTro.ToListAsync();
            var duplicateRoles = refreshedRoles
                .GroupBy(r => r.MaVaiTro)
                .Where(g => g.Count() > 1)
                .SelectMany(g => g.Skip(1))
                .ToList();
            
            if (duplicateRoles.Any())
            {
                foreach (var dup in duplicateRoles)
                {
                    try 
                    {
                        context.VaiTro.Remove(dup);
                    } 
                    catch {}
                }
                await context.SaveChangesAsync();
            }

            // Thêm những vai trò còn thiếu
            foreach (var target in targetRoles)
            {
                var roleInDb = await context.VaiTro.FirstOrDefaultAsync(r => r.MaVaiTro == target.Ma);
                if (roleInDb == null)
                {
                    await context.VaiTro.AddAsync(new VaiTro 
                    { 
                        Id = Guid.NewGuid(), 
                        TenVaiTro = target.Ten, 
                        MaVaiTro = target.Ma, 
                        CapVaiTro = target.Cap 
                    });
                }
                else
                {
                    roleInDb.TenVaiTro = target.Ten;
                    roleInDb.CapVaiTro = target.Cap;
                }
            }
            await context.SaveChangesAsync();

            if (!context.TaiKhoan.Any())
            {
                var adminRole = await context.VaiTro.FirstOrDefaultAsync(r => r.MaVaiTro == "ADMIN");
                var adminAccount = new TaiKhoan
                {
                    Id = Guid.NewGuid(),
                    TenDangNhap = "admin",
                    MatKhauHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                    Email = "admin@domain.com",
                    TrangThai = true,
                    LaDangNhapLanDau = false,
                    NgayTao = DateTime.UtcNow
                };

                if (adminRole != null)
                {
                    adminAccount.TaiKhoan_VaiTros.Add(new TaiKhoan_VaiTro
                    {
                        TaiKhoanId = adminAccount.Id,
                        VaiTroId = adminRole.Id
                    });
                }

                await context.TaiKhoan.AddAsync(adminAccount);
                await context.SaveChangesAsync();
                
                // Tạo bản ghi NhanVien cho tài khoản Admin (để hỗ trợ tính năng chat)
                var gdChucVu = await context.ChucVu.FirstOrDefaultAsync(cv => cv.MaChucVu == "GD");
                var bgdPhongBan = await context.PhongBan.FirstOrDefaultAsync(pb => pb.MaPhongBan == "BGD");
                
                if (gdChucVu != null && bgdPhongBan != null)
                {
                    var adminNhanVien = new NhanVien
                    {
                        Id = Guid.NewGuid(),
                        TaiKhoanId = adminAccount.Id,
                        MaNhanVien = "NV0000",
                        HoTen = "Administrator",
                        NgaySinh = new DateTime(1990, 1, 1),
                        GioiTinh = GioiTinh.Nam,
                        SoDienThoai = "0000000000",
                        DiaChi = "Hệ thống",
                        PhongBanId = bgdPhongBan.Id,
                        ChucVuId = gdChucVu.Id,
                        NgayVaoLam = DateTime.UtcNow,
                        TrangThaiLamViec = TrangThaiLamViec.DangLamViec,
                        NgayTao = DateTime.UtcNow
                    };
                    await context.NhanVien.AddAsync(adminNhanVien);
                    await context.SaveChangesAsync();
                }
            }

            // Seed dữ liệu PhongBan
            if (!context.PhongBan.Any())
            {
                var phongBans = new[]
                {
                    new PhongBan { Id = Guid.NewGuid(), MaPhongBan = "BGD", TenPhongBan = "Ban Giám Đốc", NgayTao = DateTime.UtcNow },
                    new PhongBan { Id = Guid.NewGuid(), MaPhongBan = "NS", TenPhongBan = "Phòng Nhân Sự", NgayTao = DateTime.UtcNow },
                    new PhongBan { Id = Guid.NewGuid(), MaPhongBan = "KT", TenPhongBan = "Phòng Kế Toán", NgayTao = DateTime.UtcNow },
                    new PhongBan { Id = Guid.NewGuid(), MaPhongBan = "CNTT", TenPhongBan = "Phòng Công Nghệ Thông Tin", NgayTao = DateTime.UtcNow },
                    new PhongBan { Id = Guid.NewGuid(), MaPhongBan = "KD", TenPhongBan = "Phòng Kinh Doanh", NgayTao = DateTime.UtcNow }
                };
                await context.PhongBan.AddRangeAsync(phongBans);
                await context.SaveChangesAsync();
            }

            // Seed dữ liệu ChucVu
            if (!context.ChucVu.Any())
            {
                var chucVus = new[]
                {
                    new ChucVu { Id = Guid.NewGuid(), MaChucVu = "GD", TenChucVu = "Giám Đốc", MoTa = "Quản lý chung toàn công ty", NgayTao = DateTime.UtcNow },
                    new ChucVu { Id = Guid.NewGuid(), MaChucVu = "TP", TenChucVu = "Trưởng Phòng", MoTa = "Quản lý phòng ban", NgayTao = DateTime.UtcNow },
                    new ChucVu { Id = Guid.NewGuid(), MaChucVu = "PP", TenChucVu = "Phó Phòng", MoTa = "Hỗ trợ trưởng phòng quản lý", NgayTao = DateTime.UtcNow },
                    new ChucVu { Id = Guid.NewGuid(), MaChucVu = "CV", TenChucVu = "Chuyên Viên", MoTa = "Nghiệp vụ chuyên môn", NgayTao = DateTime.UtcNow },
                    new ChucVu { Id = Guid.NewGuid(), MaChucVu = "DEV", TenChucVu = "Lập Trình Viên", MoTa = "Phát triển phần mềm", NgayTao = DateTime.UtcNow },
                    new ChucVu { Id = Guid.NewGuid(), MaChucVu = "TTS", TenChucVu = "Thực Tập Sinh", MoTa = "Học việc và hỗ trợ dự án", NgayTao = DateTime.UtcNow }
                };
                await context.ChucVu.AddRangeAsync(chucVus);
                await context.SaveChangesAsync();
            }
        }
    }
}



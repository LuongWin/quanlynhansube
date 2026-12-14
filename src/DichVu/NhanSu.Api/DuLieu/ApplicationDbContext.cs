using System;
using System.Threading;
using System.Threading.Tasks;
using HRM.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using MassTransit;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn ApplicationDbContext trong hệ thống HRM.
/// </summary>
namespace HRM.Infrastructure.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<TaiKhoan> TaiKhoan { get; set; }
        public DbSet<VaiTro> VaiTro { get; set; }
        public DbSet<TaiKhoan_VaiTro> TaiKhoan_VaiTro { get; set; }
        public DbSet<RefreshToken> RefreshToken { get; set; }
        public DbSet<PhongBan> PhongBan { get; set; }
        public DbSet<ChucVu> ChucVu { get; set; }
        public DbSet<NhanVien> NhanVien { get; set; }
        public DbSet<CaiDatHeThong> CaiDatHeThong { get; set; }
        public DbSet<NhatKyHoatDong> NhatKyHoatDong { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);



            // CHẶN TRÙNG LẶP DỮ LIỆU Ở DATABASE BẰNG FILTERED UNIQUE INDEX (Chỉ chặn khi DaXoa = 0)

            // 1. TaiKhoan: TenDangNhap và Email là duy nhất
            modelBuilder.Entity<TaiKhoan>()
                .HasIndex(t => t.TenDangNhap)
                .HasFilter("[DaXoa] = 0")
                .IsUnique();

            modelBuilder.Entity<TaiKhoan>()
                .HasIndex(t => t.Email)
                .HasFilter("[DaXoa] = 0")
                .IsUnique();

            // 2. NhanVien: MaNhanVien, CCCD, SoDienThoai, TaiKhoanId là duy nhất
            modelBuilder.Entity<NhanVien>()
                .HasIndex(n => n.MaNhanVien)
                .HasFilter("[DaXoa] = 0")
                .IsUnique();

            modelBuilder.Entity<NhanVien>()
                .HasIndex(n => n.CCCD)
                .HasFilter("[DaXoa] = 0 AND [CCCD] IS NOT NULL")
                .IsUnique();

            modelBuilder.Entity<NhanVien>()
                .HasIndex(n => n.SoDienThoai)
                .HasFilter("[DaXoa] = 0 AND [SoDienThoai] IS NOT NULL AND [SoDienThoai] <> ''")
                .IsUnique();

            modelBuilder.Entity<NhanVien>()
                .HasIndex(n => n.TaiKhoanId)
                .HasFilter("[DaXoa] = 0")
                .IsUnique();

            // 3. PhongBan: MaPhongBan, TenPhongBan là duy nhất
            modelBuilder.Entity<PhongBan>()
                .HasIndex(p => p.MaPhongBan)
                .HasFilter("[DaXoa] = 0")
                .IsUnique();

            modelBuilder.Entity<PhongBan>()
                .HasIndex(p => p.TenPhongBan)
                .HasFilter("[DaXoa] = 0")
                .IsUnique();

            // 4. ChucVu: MaChucVu, TenChucVu là duy nhất
            modelBuilder.Entity<ChucVu>()
                .HasIndex(c => c.MaChucVu)
                .HasFilter("[DaXoa] = 0")
                .IsUnique();

            modelBuilder.Entity<ChucVu>()
                .HasIndex(c => c.TenChucVu)
                .HasFilter("[DaXoa] = 0")
                .IsUnique();

            // 5. VaiTro: MaVaiTro, TenVaiTro là duy nhất
            modelBuilder.Entity<VaiTro>()
                .HasIndex(v => v.MaVaiTro)
                .HasFilter("[DaXoa] = 0")
                .IsUnique();

            modelBuilder.Entity<VaiTro>()
                .HasIndex(v => v.TenVaiTro)
                .HasFilter("[DaXoa] = 0")
                .IsUnique();





            modelBuilder.AddInboxStateEntity();
            modelBuilder.AddOutboxMessageEntity();
            modelBuilder.AddOutboxStateEntity();
            modelBuilder.Entity<TaiKhoan_VaiTro>()
                .HasKey(tv => new { tv.TaiKhoanId, tv.VaiTroId });

            modelBuilder.Entity<TaiKhoan_VaiTro>()
                .HasOne(tv => tv.TaiKhoan)
                .WithMany(t => t.TaiKhoan_VaiTros)
                .HasForeignKey(tv => tv.TaiKhoanId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<TaiKhoan_VaiTro>()
                .HasOne(tv => tv.VaiTro)
                .WithMany(v => v.TaiKhoan_VaiTros)
                .HasForeignKey(tv => tv.VaiTroId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<NhanVien>()
                .Property(n => n.SoThuTu)
                .ValueGeneratedOnAdd()
                .Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);

            modelBuilder.Entity<NhanVien>()
                .HasOne(n => n.PhongBan)
                .WithMany(p => p.NhanViens)
                .HasForeignKey(n => n.PhongBanId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<PhongBan>()
                .HasOne(p => p.TruongPhong)
                .WithMany(n => n.QuanLyPhongBans)
                .HasForeignKey(p => p.TruongPhongId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<NhanVien>()
                .HasOne(n => n.QuanLyTrucTiep)
                .WithMany(n => n.NhanVienCapDuois)
                .HasForeignKey(n => n.QuanLyTrucTiepId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ChucVu>()
                .HasOne(c => c.ChucVuQuanLy)
                .WithMany(c => c.ChucVuCapDuois)
                .HasForeignKey(c => c.ChucVuQuanLyId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ChucVu>()
                .HasOne(c => c.VaiTro)
                .WithMany(v => v.ChucVus)
                .HasForeignKey(c => c.VaiTroId)
                .OnDelete(DeleteBehavior.Restrict);

        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = new CancellationToken())
        {
            foreach (var entry in ChangeTracker.Entries<ThucTheCoSo>())
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        entry.Entity.NgayTao = DateTime.UtcNow;
                        entry.Entity.DaXoa = false;
                        break;
                    case EntityState.Modified:
                        entry.Entity.NgayCapNhat = DateTime.UtcNow;
                        break;
                }
            }
            return base.SaveChangesAsync(cancellationToken);
        }
    }
}

using System;
using System.Threading;
using System.Threading.Tasks;
using HRM.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using MassTransit;

namespace HRM.Infrastructure.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<TaiKhoan> TaiKhoan { get; set; }
        public DbSet<VaiTro> VaiTro { get; set; }
        public DbSet<ChucNang> ChucNang { get; set; }
        public DbSet<VaiTro_Quyen> VaiTro_Quyen { get; set; }
        public DbSet<PhamViVaiTroQuyenDuAn> PhamViVaiTroQuyenDuAn { get; set; }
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
            modelBuilder.Entity<TaiKhoan>().Property(t => t.LaAdminGoc).HasDefaultValue(false);
            modelBuilder.Entity<TaiKhoan>().HasIndex(t => t.LaAdminGoc)
                .IsUnique().HasFilter("[LaAdminGoc] = 1");
            modelBuilder.Entity<TaiKhoan>().ToTable(t => t.UseSqlOutputClause(false));
            modelBuilder.Entity<VaiTro>().ToTable(t => t.UseSqlOutputClause(false));
            modelBuilder.Entity<TaiKhoan_VaiTro>().ToTable(t => t.UseSqlOutputClause(false));

            modelBuilder.Entity<VaiTro>()
                .Property(v => v.PhienBanKhoiTaoQuyen).HasDefaultValue(0);
            modelBuilder.Entity<VaiTro>()
                .Property(v => v.PhienBanKhoiTaoQuyenDuAn).HasDefaultValue(0);

            modelBuilder.Entity<ChucNang>(chucNang =>
            {
                chucNang.Property(c => c.MaChucNang).HasMaxLength(64).IsRequired();
                chucNang.Property(c => c.TenChucNang).HasMaxLength(200).IsRequired();
                chucNang.Property(c => c.DuongDan).HasMaxLength(200);
                chucNang.Property(c => c.BieuTuong).HasMaxLength(100);
                chucNang.HasIndex(c => c.MaChucNang).IsUnique();
                chucNang.HasOne(c => c.ChucNangCha).WithMany()
                    .HasForeignKey(c => c.ChucNangChaId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<VaiTro_Quyen>(quyen =>
            {
                quyen.HasKey(q => new { q.VaiTroId, q.ChucNangId, q.HoatDong });
                quyen.HasOne(q => q.VaiTro).WithMany()
                    .HasForeignKey(q => q.VaiTroId).OnDelete(DeleteBehavior.Cascade);
                quyen.HasOne(q => q.ChucNang).WithMany()
                    .HasForeignKey(q => q.ChucNangId).OnDelete(DeleteBehavior.Restrict);
                quyen.ToTable("VaiTro_Quyen", bang => bang.HasCheckConstraint(
                    "CK_VaiTro_Quyen_HoatDong", "[HoatDong] BETWEEN 1 AND 19"));
            });

            modelBuilder.Entity<PhamViVaiTroQuyenDuAn>(phamVi =>
            {
                phamVi.HasKey(p => new { p.VaiTroId, p.ChucNangId, p.HoatDong });
                phamVi.HasOne(p => p.VaiTroQuyen).WithOne()
                    .HasForeignKey<PhamViVaiTroQuyenDuAn>(p => new { p.VaiTroId, p.ChucNangId, p.HoatDong })
                    .OnDelete(DeleteBehavior.Cascade);
                phamVi.ToTable("PhamViVaiTroQuyenDuAn", bang => bang.HasCheckConstraint(
                    "CK_PhamViVaiTroQuyenDuAn_PhamVi", "[PhamVi] IN (1, 2, 3)"));
            });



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

        private async Task BaoVeAdminGocAsync(CancellationToken huy)
        {
            ChangeTracker.DetectChanges();
            foreach (var muc in ChangeTracker.Entries<TaiKhoan>())
            {
                if (muc.State is EntityState.Modified or EntityState.Deleted &&
                    (muc.OriginalValues.GetValue<bool>(nameof(HRM.Domain.Entities.TaiKhoan.LaAdminGoc)) || muc.Entity.LaAdminGoc))
                {
                    var cu = muc.OriginalValues;
                    if (muc.State == EntityState.Deleted || !muc.Entity.LaAdminGoc || !muc.Entity.TrangThai ||
                        muc.Entity.DaXoa || muc.Entity.ThoiGianKhoa != null ||
                        muc.Entity.TenDangNhap != cu.GetValue<string>(nameof(HRM.Domain.Entities.TaiKhoan.TenDangNhap)))
                        throw new HRM.Application.Exceptions.LoiNghiepVuException(409,
                            "Không được khóa, xóa hoặc thay đổi định danh tài khoản Admin gốc.");
                }
            }

            var boVaiTro = ChangeTracker.Entries<TaiKhoan_VaiTro>()
                .Where(e => e.State is EntityState.Deleted or EntityState.Modified).ToArray();
            foreach (var muc in boVaiTro)
                if (await TaiKhoan.AsNoTracking().AnyAsync(t => t.Id == muc.Entity.TaiKhoanId && t.LaAdminGoc, huy) &&
                    await VaiTro.AsNoTracking().AnyAsync(v => v.Id == muc.Entity.VaiTroId && v.MaVaiTro == "ADMIN", huy))
                    throw new HRM.Application.Exceptions.LoiNghiepVuException(409, "Không được hạ quyền Admin gốc.");
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = new CancellationToken())
        {
            await BaoVeAdminGocAsync(cancellationToken);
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
            return await base.SaveChangesAsync(cancellationToken);
        }
    }
}

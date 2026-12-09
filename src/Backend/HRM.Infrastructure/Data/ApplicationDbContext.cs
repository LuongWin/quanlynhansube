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
        public DbSet<ChamCong> ChamCong { get; set; }
        public DbSet<DonTu> DonTu { get; set; }
        public DbSet<GiaoViec> GiaoViec { get; set; }
        public DbSet<DuAn> DuAn { get; set; }
        public DbSet<ThanhVienDuAn> ThanhVienDuAn { get; set; }
        public DbSet<TepDinhKem> TepDinhKem { get; set; }
        public DbSet<PhongHop> PhongHop { get; set; }
        public DbSet<CuocTroChuyen> CuocTroChuyen { get; set; }
        public DbSet<ThanhVienCuocTroChuyen> ThanhVienCuocTroChuyen { get; set; }
        public DbSet<TinNhan> TinNhan { get; set; }
        public DbSet<TinNhanDaDoc> TinNhanDaDoc { get; set; }
        public DbSet<CaiDatHeThong> CaiDatHeThong { get; set; }
        public DbSet<NhatKyHoatDong> NhatKyHoatDong { get; set; }
        public DbSet<ThongBao> ThongBao { get; set; }
        public DbSet<CuocGoi> CuocGoi { get; set; }
        public DbSet<ThongBaoNguoiNhan> ThongBaoNguoiNhan { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            modelBuilder.Entity<CuocGoi>()
                .HasIndex(c => c.MaPhong)
                .IsUnique();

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

            // 6. ThanhVienCuocTroChuyen: 1 người không thể bị thêm 2 lần vào 1 nhóm chat
            modelBuilder.Entity<ThanhVienCuocTroChuyen>()
                .HasIndex(t => new { t.CuocTroChuyenId, t.TaiKhoanId })
                .HasFilter("[DaXoa] = 0 AND [NgayRoiDi] IS NULL")
                .IsUnique();

            // 7. ChamCong: 1 nhân viên chỉ có tối đa 1 bản ghi chấm công mỗi ngày
            modelBuilder.Entity<ChamCong>()
                .HasIndex(c => new { c.NhanVienId, c.NgayChamCong })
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

            modelBuilder.Entity<DonTu>()
                .HasOne(d => d.NhanVien)
                .WithMany(n => n.DonTus)
                .HasForeignKey(d => d.NhanVienId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<DonTu>()
                .HasOne(d => d.NguoiDuyet)
                .WithMany(n => n.DonTuDaDuyet)
                .HasForeignKey(d => d.NguoiDuyetId)
                .OnDelete(DeleteBehavior.Restrict);
                
            modelBuilder.Entity<GiaoViec>()
                .HasOne(g => g.NguoiGiaoViec)
                .WithMany(n => n.ViecDaGiao)
                .HasForeignKey(g => g.NguoiGiaoViecId)
                .OnDelete(DeleteBehavior.Restrict);
                
            modelBuilder.Entity<GiaoViec>()
                .HasOne(g => g.NguoiNhanViec)
                .WithMany(n => n.ViecDuocGiao)
                .HasForeignKey(g => g.NguoiNhanViecId)
                .OnDelete(DeleteBehavior.Restrict);
                
            modelBuilder.Entity<CuocTroChuyen>()
                .HasOne(c => c.NguoiTao)
                .WithMany()
                .HasForeignKey(c => c.NguoiTaoId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<GiaoViec>()
                .HasOne(g => g.DuAn)
                .WithMany(d => d.GiaoViecs)
                .HasForeignKey(g => g.DuAnId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ThanhVienDuAn>()
                .HasOne(t => t.DuAn)
                .WithMany(d => d.ThanhVienDuAns)
                .HasForeignKey(t => t.DuAnId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ThanhVienDuAn>()
                .HasOne(t => t.NhanVien)
                .WithMany(n => n.ThanhVienDuAns)
                .HasForeignKey(t => t.NhanVienId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ThanhVienDuAn>()
                .HasIndex(t => new { t.DuAnId, t.NhanVienId })
                .HasFilter("[DaXoa] = 0")
                .IsUnique();

            modelBuilder.Entity<ThanhVienCuocTroChuyen>()
                .HasOne(t => t.CuocTroChuyen)
                .WithMany(c => c.DanhSachThanhVien)
                .HasForeignKey(t => t.CuocTroChuyenId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ThanhVienCuocTroChuyen>()
                .HasOne(t => t.TaiKhoan)
                .WithMany()
                .HasForeignKey(t => t.TaiKhoanId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TinNhan>()
                .HasOne(t => t.CuocTroChuyen)
                .WithMany(c => c.DanhSachTinNhan)
                .HasForeignKey(t => t.CuocTroChuyenId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<TinNhan>()
                .HasOne(t => t.NguoiGui)
                .WithMany()
                .HasForeignKey(t => t.NguoiGuiId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TinNhan>()
                .HasIndex(t => new { t.CuocTroChuyenId, t.ThoiGianGui });

            modelBuilder.Entity<TinNhanDaDoc>()
                .HasOne(d => d.TinNhan)
                .WithMany(t => t.DanhSachDaDoc)
                .HasForeignKey(d => d.TinNhanId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<TinNhanDaDoc>()
                .HasOne(d => d.TaiKhoan)
                .WithMany()
                .HasForeignKey(d => d.TaiKhoanId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TinNhanDaDoc>()
                .HasIndex(d => new { d.TinNhanId, d.TaiKhoanId })
                .HasFilter("[DaXoa] = 0")
                .IsUnique();

            modelBuilder.Entity<ThongBaoNguoiNhan>()
                .HasKey(t => new { t.ThongBaoId, t.NhanVienId });

            modelBuilder.Entity<ThongBaoNguoiNhan>()
                .HasOne(t => t.ThongBao)
                .WithMany(tb => tb.ThongBaoNguoiNhans)
                .HasForeignKey(t => t.ThongBaoId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ThongBaoNguoiNhan>()
                .HasOne(t => t.NhanVien)
                .WithMany(n => n.ThongBaoNguoiNhans)
                .HasForeignKey(t => t.NhanVienId)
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



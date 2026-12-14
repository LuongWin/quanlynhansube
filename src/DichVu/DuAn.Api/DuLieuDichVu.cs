using MassTransit;
using Microsoft.EntityFrameworkCore;
using DuAn.Api.Mien;
namespace DuAn.Api;

/// <summary>Chỉ chứa quan hệ nội bộ Dự án, không có entity Nhân viên hoặc Thông báo.</summary>
public sealed class DuLieuDichVu(DbContextOptions<DuLieuDichVu> cauHinh) : DbContext(cauHinh)
{
    public DbSet<Mien.DuAn> DuAn => Set<Mien.DuAn>();
    public DbSet<ThanhVienDuAn> ThanhVienDuAn => Set<ThanhVienDuAn>();
    public DbSet<GiaoViec> GiaoViec => Set<GiaoViec>();
    public DbSet<TepDinhKem> TepDinhKem => Set<TepDinhKem>();
    public DbSet<LichSuDuAn> LichSuDuAn => Set<LichSuDuAn>();

    /// <summary>Cấu hình snapshot, khóa retry, rowversion và outbox trong cùng DB.</summary>
    protected override void OnModelCreating(ModelBuilder moHinh)
    {
        moHinh.Entity<Mien.DuAn>(d =>
        {
            d.ToTable("DuAn"); d.HasKey(n => n.Id);
            d.Property(n => n.TenDuAn).HasMaxLength(250); d.Property(n => n.TenNguoiTao).HasMaxLength(250);
            d.Property(n => n.MoTa).HasMaxLength(5000); d.Property(n => n.MaYeuCau).HasMaxLength(128);
            d.Property(n => n.DauVanTay).HasMaxLength(64);
            d.HasIndex(n => new { n.NguoiTaoId, n.MaYeuCau }).IsUnique().HasFilter("[MaYeuCau] IS NOT NULL");
            d.HasMany(n => n.DanhSachThanhVien).WithOne().HasForeignKey(n => n.DuAnId).OnDelete(DeleteBehavior.Restrict);
        });
        moHinh.Entity<ThanhVienDuAn>(d =>
        {
            d.ToTable("ThanhVienDuAn"); d.HasKey(n => n.Id);
            d.HasIndex(n => new { n.DuAnId, n.NhanVienId }).IsUnique();
            d.Property(n => n.MaNhanVien).HasMaxLength(100); d.Property(n => n.HoTen).HasMaxLength(250);
            d.Property(n => n.TenChucVu).HasMaxLength(250); d.Property(n => n.TenPhongBan).HasMaxLength(250);
        });
        moHinh.Entity<GiaoViec>(d =>
        {
            d.ToTable("GiaoViec"); d.HasKey(n => n.Id);
            d.HasOne(n => n.DuAn).WithMany().HasForeignKey(n => n.DuAnId).OnDelete(DeleteBehavior.Restrict);
            d.Property(n => n.TieuDe).HasMaxLength(250); d.Property(n => n.MoTa).HasMaxLength(5000);
            d.Property(n => n.TenNguoiGiaoViec).HasMaxLength(250); d.Property(n => n.TenNguoiNhanViec).HasMaxLength(250);
            d.Property(n => n.NhanXetPM).HasMaxLength(2000); d.Property(n => n.MaYeuCau).HasMaxLength(128);
            d.Property(n => n.DauVanTay).HasMaxLength(64);
            d.HasIndex(n => new { n.NguoiGiaoViecId, n.MaYeuCau }).IsUnique().HasFilter("[MaYeuCau] IS NOT NULL");
            d.HasIndex(n => new { n.NguoiNhanViecId, n.NgayTao }); d.HasIndex(n => new { n.DuAnId, n.NgayTao });
        });
        moHinh.Entity<TepDinhKem>(d =>
        {
            d.ToTable("TepDinhKem"); d.HasKey(n => n.Id);
            d.Property(n => n.TenTep).HasMaxLength(250); d.Property(n => n.DuongDan).HasMaxLength(1000);
            d.Property(n => n.LoaiTep).HasMaxLength(100);
            d.HasOne<GiaoViec>().WithMany().HasForeignKey(n => n.GiaoViecId).OnDelete(DeleteBehavior.Restrict);
        });
        moHinh.Entity<LichSuDuAn>(d =>
        {
            d.ToTable("LichSuDuAn"); d.HasKey(n => n.Id);
            d.Property(n => n.HanhDong).HasMaxLength(100); d.Property(n => n.TrangThai).HasMaxLength(50);
            d.HasOne<Mien.DuAn>().WithMany().HasForeignKey(n => n.DuAnId).OnDelete(DeleteBehavior.Restrict);
            d.HasOne<GiaoViec>().WithMany().HasForeignKey(n => n.GiaoViecId).OnDelete(DeleteBehavior.Restrict);
            d.HasIndex(n => new { n.DuAnId, n.ThoiDiem });
        });
        moHinh.AddInboxStateEntity(); moHinh.AddOutboxMessageEntity(); moHinh.AddOutboxStateEntity();
    }
}

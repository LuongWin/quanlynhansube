using MassTransit;
using Microsoft.EntityFrameworkCore;
using ThongBao.Api.Mien;
namespace ThongBao.Api;

/// <summary>Database Thông báo riêng chứa hộp thư, phạm vi, dedup và outbox.</summary>
public sealed class DuLieuDichVu(DbContextOptions<DuLieuDichVu> cauHinh) : DbContext(cauHinh)
{
    public DbSet<Mien.ThongBao> ThongBao => Set<Mien.ThongBao>();
    public DbSet<ThongBaoNguoiNhan> ThongBaoNguoiNhan => Set<ThongBaoNguoiNhan>();
    public DbSet<PhamViThongBao> PhamViThongBao => Set<PhamViThongBao>();
    public DbSet<SuKienDaXuLy> SuKienDaXuLy => Set<SuKienDaXuLy>();

    /// <summary>Khóa và quan hệ chỉ nằm trong DB Thông báo; khóa riêng cho retry và nhận lại sự kiện.</summary>
    protected override void OnModelCreating(ModelBuilder moHinh)
    {
        moHinh.Entity<Mien.ThongBao>(d =>
        {
            d.ToTable("ThongBao"); d.HasKey(n => n.Id);
            d.Property(n => n.TieuDe).HasMaxLength(250); d.Property(n => n.NoiDung).HasMaxLength(10000);
            d.Property(n => n.TenNguoiGui).HasMaxLength(250); d.Property(n => n.Nguon).HasMaxLength(50);
            d.Property(n => n.MaYeuCau).HasMaxLength(128); d.Property(n => n.DauVanTay).HasMaxLength(64);
            d.HasIndex(n => new { n.NguoiGuiId, n.MaYeuCau }).IsUnique().HasFilter("[MaYeuCau] IS NOT NULL");
            d.HasIndex(n => new { n.NguoiGuiId, n.NgayTao });
            d.HasMany(n => n.NguoiNhan).WithOne(n => n.ThongBao).HasForeignKey(n => n.ThongBaoId).OnDelete(DeleteBehavior.Restrict);
            d.HasMany(n => n.PhamVi).WithOne().HasForeignKey(n => n.ThongBaoId).OnDelete(DeleteBehavior.Restrict);
        });
        moHinh.Entity<ThongBaoNguoiNhan>(d =>
        {
            d.ToTable("ThongBaoNguoiNhan"); d.HasKey(n => n.Id);
            d.HasIndex(n => new { n.ThongBaoId, n.NhanVienId }).IsUnique();
            d.HasIndex(n => new { n.NhanVienId, n.DaDoc });
        });
        moHinh.Entity<PhamViThongBao>(d =>
        {
            d.ToTable("PhamViThongBao"); d.HasKey(n => new { n.ThongBaoId, n.LoaiDoiTuong, n.DoiTuongId });
            d.HasIndex(n => new { n.LoaiDoiTuong, n.DoiTuongId });
        });
        moHinh.Entity<SuKienDaXuLy>(d =>
        {
            d.ToTable("SuKienDaXuLy"); d.HasKey(n => n.MaSuKien);
            d.Property(n => n.Nguon).HasMaxLength(50);
            d.HasOne<Mien.ThongBao>().WithMany().HasForeignKey(n => n.ThongBaoId).OnDelete(DeleteBehavior.Restrict);
        });
        moHinh.AddInboxStateEntity(); moHinh.AddOutboxMessageEntity(); moHinh.AddOutboxStateEntity();
    }
}

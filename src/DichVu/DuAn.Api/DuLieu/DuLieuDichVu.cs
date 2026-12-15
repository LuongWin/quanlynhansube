using MassTransit;
using Microsoft.EntityFrameworkCore;
using DuAn.Api.Mien;
namespace DuAn.Api;

public sealed class DuLieuDichVu(DbContextOptions<DuLieuDichVu> cauHinh) : DbContext(cauHinh)
{
    public DbSet<Mien.DuAn> DuAn => Set<Mien.DuAn>();
    public DbSet<GiaiDoanDuAn> GiaiDoanDuAn => Set<GiaiDoanDuAn>();
    public DbSet<ThanhVienDuAn> ThanhVienDuAn => Set<ThanhVienDuAn>();
    public DbSet<GiaoViec> GiaoViec => Set<GiaoViec>();
    public DbSet<TepDinhKem> TepDinhKem => Set<TepDinhKem>();
    public DbSet<LichSuDuAn> LichSuDuAn => Set<LichSuDuAn>();
    public DbSet<BangTaiKhoanQuyen> BangTaiKhoanQuyen => Set<BangTaiKhoanQuyen>();
    public DbSet<BangQuyenHeThong> BangQuyenHeThong => Set<BangQuyenHeThong>();
    public DbSet<TrangThaiDongBoQuyen> TrangThaiDongBoQuyen => Set<TrangThaiDongBoQuyen>();
    public DbSet<QuyenVaiTroDuAn> QuyenVaiTroDuAn => Set<QuyenVaiTroDuAn>();
    public DbSet<NhatKyQuyenDuAn> NhatKyQuyenDuAn => Set<NhatKyQuyenDuAn>();

    protected override void OnModelCreating(ModelBuilder moHinh)
    {
        moHinh.Entity<Mien.DuAn>(d =>
        {
            d.ToTable("DuAn"); d.HasKey(n => n.Id);
            d.Property(n => n.TenDuAn).HasMaxLength(250); d.Property(n => n.TenNguoiTao).HasMaxLength(250);
            d.Property(n => n.TenPhongBanChuTri).HasMaxLength(250);
            d.Property(n => n.MoTa).HasMaxLength(5000); d.Property(n => n.MaYeuCau).HasMaxLength(128);
            d.Property(n => n.DauVanTay).HasMaxLength(64);
            d.HasIndex(n => new { n.NguoiTaoId, n.MaYeuCau }).IsUnique().HasFilter("[MaYeuCau] IS NOT NULL");
            d.HasIndex(n => n.PhongBanChuTriId);
            d.HasMany(n => n.DanhSachThanhVien).WithOne().HasForeignKey(n => n.DuAnId).OnDelete(DeleteBehavior.Restrict);
            d.HasMany(n => n.DanhSachGiaiDoan).WithOne(g => g.DuAn).HasForeignKey(g => g.DuAnId).OnDelete(DeleteBehavior.Restrict);
        });
        moHinh.Entity<GiaiDoanDuAn>(d =>
        {
            d.ToTable("GiaiDoanDuAn"); d.HasKey(n => n.Id);
            d.HasAlternateKey(n => new { n.DuAnId, n.Id });
            d.Property(n => n.TenGiaiDoan).HasMaxLength(250);
            d.Property(n => n.MoTa).HasMaxLength(2000);
            d.Property(n => n.LyDoMoLai).HasMaxLength(1000);
            d.HasIndex(n => new { n.DuAnId, n.ThuTu }).IsUnique().HasFilter("[DaXoa] = 0");
            d.HasIndex(n => new { n.DuAnId, n.TrangThai });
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
            d.ToTable("GiaoViec", bang => bang.HasCheckConstraint(
                "CK_GiaoViec_DuAn_GiaiDoan",
                "([DuAnId] IS NULL AND [GiaiDoanId] IS NULL) OR ([DuAnId] IS NOT NULL AND [GiaiDoanId] IS NOT NULL)"));
            d.HasKey(n => n.Id);
            d.HasOne(n => n.DuAn).WithMany().HasForeignKey(n => n.DuAnId).OnDelete(DeleteBehavior.Restrict);
            d.HasOne(n => n.GiaiDoan).WithMany()
                .HasForeignKey(n => new { n.DuAnId, n.GiaiDoanId })
                .HasPrincipalKey(g => new { g.DuAnId, g.Id })
                .OnDelete(DeleteBehavior.Restrict);
            d.Property(n => n.TieuDe).HasMaxLength(250); d.Property(n => n.MoTa).HasMaxLength(5000);
            d.Property(n => n.TenNguoiGiaoViec).HasMaxLength(250); d.Property(n => n.TenNguoiNhanViec).HasMaxLength(250);
            d.Property(n => n.NhanXetPM).HasMaxLength(2000); d.Property(n => n.MaYeuCau).HasMaxLength(128);
            d.Property(n => n.DauVanTay).HasMaxLength(64);
            d.HasIndex(n => new { n.NguoiGiaoViecId, n.MaYeuCau }).IsUnique().HasFilter("[MaYeuCau] IS NOT NULL");
            d.HasIndex(n => new { n.NguoiNhanViecId, n.NgayTao });
            d.HasIndex(n => new { n.DuAnId, n.NgayTao });
            d.HasIndex(n => new { n.GiaiDoanId, n.TrangThaiViec });
            d.HasIndex(n => new { n.PhongBanId, n.NgayTao });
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
            d.Property(n => n.GhiChu).HasMaxLength(1000);
            d.HasOne<Mien.DuAn>().WithMany().HasForeignKey(n => n.DuAnId).OnDelete(DeleteBehavior.Restrict);
            d.HasOne<GiaiDoanDuAn>().WithMany().HasForeignKey(n => n.GiaiDoanId).OnDelete(DeleteBehavior.Restrict);
            d.HasOne<GiaoViec>().WithMany().HasForeignKey(n => n.GiaoViecId).OnDelete(DeleteBehavior.Restrict);
            d.HasIndex(n => new { n.DuAnId, n.ThoiDiem });
        });
        moHinh.Entity<BangTaiKhoanQuyen>(d =>
        {
            d.ToTable("BangTaiKhoanQuyen"); d.HasKey(n => n.TaiKhoanId);
            d.HasIndex(n => n.NhanVienId);
            d.Property(n => n.VaiTroIdsJson).HasMaxLength(2000);
            d.Property(n => n.PhongBanPhuTrachIdsJson).HasMaxLength(2000);
        });
        moHinh.Entity<BangQuyenHeThong>(d =>
        {
            d.ToTable("BangQuyenHeThong");
            d.HasKey(n => new { n.VaiTroId, n.MaChucNang, n.HoatDong });
            d.Property(n => n.MaVaiTro).HasMaxLength(64);
            d.Property(n => n.MaChucNang).HasMaxLength(64);
        });
        moHinh.Entity<TrangThaiDongBoQuyen>(d =>
        {
            d.ToTable("TrangThaiDongBoQuyen"); d.HasKey(n => n.Id);
            d.Property(n => n.Id).ValueGeneratedNever();
        });
        moHinh.Entity<QuyenVaiTroDuAn>(d =>
        {
            d.ToTable("QuyenVaiTroDuAn");
            d.HasKey(n => new { n.VaiTroDuAn, n.MaChucNang, n.HoatDong });
            d.Property(n => n.MaChucNang).HasMaxLength(64);
        });
        moHinh.Entity<NhatKyQuyenDuAn>(d =>
        {
            d.ToTable("NhatKyQuyenDuAn"); d.HasKey(n => n.Id);
            d.Property(n => n.HanhDong).HasMaxLength(100);
            d.HasIndex(n => n.ThoiDiem);
        });
        moHinh.AddInboxStateEntity(); moHinh.AddOutboxMessageEntity(); moHinh.AddOutboxStateEntity();
    }
}

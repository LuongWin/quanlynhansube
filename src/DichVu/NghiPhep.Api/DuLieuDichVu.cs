using Microsoft.EntityFrameworkCore;
using MassTransit;
using NghiPhep.Api.Mien;
namespace NghiPhep.Api;
/// <summary>Lưu đơn, lịch sử và outbox trong database Nghỉ phép; không có entity Nhân sự.</summary>
public class DuLieuDichVu : DbContext
{
    public DuLieuDichVu(DbContextOptions<DuLieuDichVu> cauHinh) : base(cauHinh) { }
    public DbSet<DonTu> DonTu => Set<DonTu>();
    public DbSet<LichSuDonTu> LichSuDonTu => Set<LichSuDonTu>();
    public DbSet<TienTrinhThongBaoDonTu> TienTrinhThongBaoDonTu => Set<TienTrinhThongBaoDonTu>();

    /// <summary>Cấu hình quan hệ nội bộ, khóa retry và phiên bản đồng thời.</summary>
    protected override void OnModelCreating(ModelBuilder moHinh)
    {
        moHinh.Entity<DonTu>(don =>
        {
            don.ToTable("DonTu");
            don.HasKey(d => d.Id);
            don.Property(d => d.MaYeuCau).HasMaxLength(128);
            don.Property(d => d.DauVanTay).HasMaxLength(64);
            don.Property(d => d.LyDo).HasMaxLength(500);
            don.Property(d => d.GhiChuCuaNguoiDuyet).HasMaxLength(1000);
            don.Property(d => d.TenNhanVien).HasMaxLength(250);
            don.Property(d => d.MaNhanVien).HasMaxLength(100);
            don.Property(d => d.TenPhongBan).HasMaxLength(250);
            don.Property(d => d.TenChucVu).HasMaxLength(250);
            don.Property(d => d.TenNguoiDuyet).HasMaxLength(250);
            don.HasIndex(d => new { d.NhanVienId, d.MaYeuCau }).IsUnique().HasFilter("[MaYeuCau] IS NOT NULL");
            don.HasIndex(d => new { d.NguoiDuyetId, d.TrangThaiDon, d.NgayTao });
            don.HasIndex(d => new { d.NhanVienId, d.NgayTao });
        });
        moHinh.Entity<LichSuDonTu>(lichSu =>
        {
            lichSu.ToTable("LichSuDonTu");
            lichSu.HasKey(l => l.Id);
            lichSu.Property(l => l.HanhDong).HasMaxLength(50);
            lichSu.Property(l => l.GhiChu).HasMaxLength(1000);
            lichSu.HasOne<DonTu>().WithMany().HasForeignKey(l => l.DonTuId).OnDelete(DeleteBehavior.Restrict);
        });
        moHinh.Entity<TienTrinhThongBaoDonTu>(tienTrinh =>
        {
            tienTrinh.ToTable("TienTrinhThongBaoDonTu");
            tienTrinh.HasKey(t => t.MaSuKien);
            tienTrinh.Property(t => t.HanhDong).HasMaxLength(50);
            tienTrinh.Property(t => t.TrangThai).HasMaxLength(20);
            tienTrinh.HasIndex(t => new { t.DonTuId, t.NgayTao });
            tienTrinh.HasOne<DonTu>().WithMany().HasForeignKey(t => t.DonTuId).OnDelete(DeleteBehavior.Restrict);
        });
        moHinh.AddInboxStateEntity();
        moHinh.AddOutboxMessageEntity();
        moHinh.AddOutboxStateEntity();
    }
}

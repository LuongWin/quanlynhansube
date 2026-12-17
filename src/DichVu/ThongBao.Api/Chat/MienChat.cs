using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ThongBao.Api.Chat;

public enum VaiTroChat { ThanhVien = 0, PhoNhom = 1, TruongNhom = 2 }
public sealed class HoiThoaiChat
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public bool LaNhom { get; set; }
    public string? CapTrucTiep { get; set; }
    public string Ten { get; set; } = "";
    public string? MoTa { get; set; }
    public bool LuuTru { get; set; }
    public bool GiaiTan { get; set; }
    public bool ChiQuanTriNhanTin { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;
    public DateTime NgayCapNhat { get; set; } = DateTime.UtcNow;
    public long LanThayDoi { get; set; }
    [Timestamp] public byte[] PhienBan { get; set; } = [];
    public List<ThanhVienChat> ThanhVien { get; set; } = [];
}
public sealed class ThanhVienChat
{
    public Guid HoiThoaiId { get; set; }
    public Guid TaiKhoanId { get; set; }
    public string HoTen { get; set; } = "";
    public VaiTroChat VaiTro { get; set; }
    public bool HoatDong { get; set; } = true;
    public DateTime NgayThamGia { get; set; } = DateTime.UtcNow;
    public bool XemLichSuCu { get; set; } = true;
    public long DaDocDen { get; set; }
    [Timestamp] public byte[] PhienBan { get; set; } = [];
}
public sealed class TinNhanChat
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public long ThuTu { get; set; }
    public Guid HoiThoaiId { get; set; }
    public Guid NguoiGuiId { get; set; }
    public string TenNguoiGui { get; set; } = "";
    public string NoiDungBaoVe { get; set; } = "";
    public Guid? TraLoiId { get; set; }
    public Guid? TepId { get; set; }
    public string? TenTep { get; set; }
    public long? DungLuong { get; set; }
    public string? MaYeuCau { get; set; }
    public string DauVanTay { get; set; } = "";
    public DateTime NgayGui { get; set; } = DateTime.UtcNow;
    public DateTime? NgaySua { get; set; }
    public bool ThuHoi { get; set; }
    public bool LaChuyenTiep { get; set; }
    [Timestamp] public byte[] PhienBan { get; set; } = [];
}
public sealed class NhatKyChat
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid HoiThoaiId { get; set; }
    public Guid NguoiThucHienId { get; set; }
    public Guid? DoiTuongId { get; set; }
    public string HanhDong { get; set; } = "";
    public DateTime Ngay { get; set; } = DateTime.UtcNow;
}

public static class MoHinhChat
{
    public static void ThemChat(this ModelBuilder model)
    {
        model.Entity<HoiThoaiChat>(b =>
        {
            b.ToTable("Chat_HoiThoai"); b.HasKey(x => x.Id);
            b.Property(x => x.Ten).HasMaxLength(255); b.Property(x => x.MoTa).HasMaxLength(1000);
            b.Property(x => x.CapTrucTiep).HasMaxLength(65);
            b.HasIndex(x => x.CapTrucTiep).IsUnique().HasFilter("[CapTrucTiep] IS NOT NULL");
            b.HasMany(x => x.ThanhVien).WithOne().HasForeignKey(x => x.HoiThoaiId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<ThanhVienChat>(b =>
        {
            b.ToTable("Chat_ThanhVien"); b.HasKey(x => new { x.HoiThoaiId, x.TaiKhoanId });
            b.Property(x => x.HoTen).HasMaxLength(250); b.HasIndex(x => new { x.TaiKhoanId, x.HoatDong });
        });
        model.Entity<TinNhanChat>(b =>
        {
            b.ToTable("Chat_TinNhan"); b.HasKey(x => x.Id);
            b.Property(x => x.ThuTu).UseIdentityColumn(); b.HasIndex(x => x.ThuTu).IsUnique();
            b.Property(x => x.TenNguoiGui).HasMaxLength(250); b.Property(x => x.TenTep).HasMaxLength(255);
            b.Property(x => x.MaYeuCau).HasMaxLength(128); b.Property(x => x.DauVanTay).HasMaxLength(64);
            b.HasIndex(x => new { x.HoiThoaiId, x.ThuTu });
            b.HasIndex(x => new { x.NguoiGuiId, x.MaYeuCau }).IsUnique().HasFilter("[MaYeuCau] IS NOT NULL");
            b.HasIndex(x => x.TepId).IsUnique().HasFilter("[TepId] IS NOT NULL");
            b.HasOne<HoiThoaiChat>().WithMany().HasForeignKey(x => x.HoiThoaiId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<NhatKyChat>(b =>
        {
            b.ToTable("Chat_NhatKy"); b.HasKey(x => x.Id); b.Property(x => x.HanhDong).HasMaxLength(100);
            b.HasIndex(x => new { x.HoiThoaiId, x.Ngay });
            b.HasOne<HoiThoaiChat>().WithMany().HasForeignKey(x => x.HoiThoaiId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}

using Microsoft.EntityFrameworkCore;

namespace ThongBao.Api.Chat;

public sealed class TepTinChat
{
    public Guid TepId { get; set; }
    public Guid TinNhanId { get; set; }
    public string TenTep { get; set; } = "";
    public long DungLuong { get; set; }
}
public sealed class BieuCamTinChat
{
    public Guid TinNhanId { get; set; }
    public Guid TaiKhoanId { get; set; }
    public string Ma { get; set; } = "";
}
public sealed class GhimTinChat
{
    public Guid HoiThoaiId { get; set; }
    public Guid TinNhanId { get; set; }
    public Guid NguoiGhimId { get; set; }
    public DateTime NgayGhim { get; set; } = DateTime.UtcNow;
}
public sealed class TuyChonChat
{
    public Guid HoiThoaiId { get; set; }
    public Guid TaiKhoanId { get; set; }
    public bool Ghim { get; set; }
    public bool TatThongBao { get; set; }
    public bool ChuaDocThuCong { get; set; }
}
public sealed class NhanChat
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TaiKhoanId { get; set; }
    public string Ten { get; set; } = "";
    public string Mau { get; set; } = "#059669";
}
public sealed class NhanHoiThoaiChat
{
    public Guid NhanId { get; set; }
    public Guid HoiThoaiId { get; set; }
}
public sealed class MauTinChat
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TaiKhoanId { get; set; }
    public string Ten { get; set; } = "";
    public string NoiDungBaoVe { get; set; } = "";
}
public sealed class NhacHenChat
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TaiKhoanId { get; set; }
    public Guid NhanVienId { get; set; }
    public Guid HoiThoaiId { get; set; }
    public Guid? TinNhanId { get; set; }
    public string NoiDungBaoVe { get; set; } = "";
    public DateTime GioNhac { get; set; }
    public bool DaGui { get; set; }
    public bool DaHuy { get; set; }
    public byte[] PhienBan { get; set; } = [];
}
public sealed class BinhChonChat
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TinNhanId { get; set; }
    public Guid HoiThoaiId { get; set; }
    public Guid NguoiTaoId { get; set; }
    public string TieuDeBaoVe { get; set; } = "";
    public bool NhieuLuaChon { get; set; }
    public bool ChoThemLuaChon { get; set; }
    public bool DaDong { get; set; }
    public DateTime? HanChot { get; set; }
    public List<LuaChonBinhChonChat> LuaChon { get; set; } = [];
}
public sealed class LuaChonBinhChonChat
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BinhChonId { get; set; }
    public string NoiDungBaoVe { get; set; } = "";
}
public sealed class PhieuBinhChonChat
{
    public Guid LuaChonId { get; set; }
    public Guid TaiKhoanId { get; set; }
}
public sealed class LienKetNhiemVuChat
{
    public Guid TinNhanId { get; set; }
    public Guid CongViecId { get; set; }
    public Guid NguoiLienKetId { get; set; }
}

public static class MoHinhChatMoRong
{
    public static void ThemChatMoRong(this ModelBuilder moHinh)
    {
        moHinh.Entity<TepTinChat>(b => { b.ToTable("Chat_TepTin"); b.HasKey(x=>x.TepId); b.Property(x=>x.TenTep).HasMaxLength(255); b.HasOne<TinNhanChat>().WithMany().HasForeignKey(x=>x.TinNhanId).OnDelete(DeleteBehavior.Restrict); });
        moHinh.Entity<BieuCamTinChat>(b => { b.ToTable("Chat_BieuCam"); b.HasKey(x=>new{x.TinNhanId,x.TaiKhoanId,x.Ma}); b.Property(x=>x.Ma).HasMaxLength(20); b.HasOne<TinNhanChat>().WithMany().HasForeignKey(x=>x.TinNhanId).OnDelete(DeleteBehavior.Restrict); });
        moHinh.Entity<GhimTinChat>(b => { b.ToTable("Chat_GhimTin"); b.HasKey(x=>new{x.HoiThoaiId,x.TinNhanId}); b.HasOne<TinNhanChat>().WithMany().HasForeignKey(x=>x.TinNhanId).OnDelete(DeleteBehavior.Restrict); b.HasOne<HoiThoaiChat>().WithMany().HasForeignKey(x=>x.HoiThoaiId).OnDelete(DeleteBehavior.Restrict); });
        moHinh.Entity<TuyChonChat>(b => { b.ToTable("Chat_TuyChon"); b.HasKey(x=>new{x.HoiThoaiId,x.TaiKhoanId}); b.HasOne<HoiThoaiChat>().WithMany().HasForeignKey(x=>x.HoiThoaiId).OnDelete(DeleteBehavior.Restrict); });
        moHinh.Entity<NhanChat>(b => { b.ToTable("Chat_Nhan"); b.HasKey(x=>x.Id); b.Property(x=>x.Ten).HasMaxLength(50); b.Property(x=>x.Mau).HasMaxLength(7); b.HasIndex(x=>x.TaiKhoanId); });
        moHinh.Entity<NhanHoiThoaiChat>(b => { b.ToTable("Chat_NhanHoiThoai"); b.HasKey(x=>new{x.NhanId,x.HoiThoaiId}); b.HasOne<NhanChat>().WithMany().HasForeignKey(x=>x.NhanId).OnDelete(DeleteBehavior.Cascade); b.HasOne<HoiThoaiChat>().WithMany().HasForeignKey(x=>x.HoiThoaiId).OnDelete(DeleteBehavior.Restrict); });
        moHinh.Entity<MauTinChat>(b => { b.ToTable("Chat_MauTin"); b.HasKey(x=>x.Id); b.Property(x=>x.Ten).HasMaxLength(100); b.HasIndex(x=>x.TaiKhoanId); });
        moHinh.Entity<NhacHenChat>(b => { b.ToTable("Chat_NhacHen"); b.HasKey(x=>x.Id); b.Property(x=>x.PhienBan).IsRowVersion(); b.HasIndex(x=>new{x.DaGui,x.DaHuy,x.GioNhac}); b.HasOne<HoiThoaiChat>().WithMany().HasForeignKey(x=>x.HoiThoaiId).OnDelete(DeleteBehavior.Restrict); });
        moHinh.Entity<BinhChonChat>(b => { b.ToTable("Chat_BinhChon"); b.HasKey(x=>x.Id); b.HasIndex(x=>x.TinNhanId).IsUnique(); b.HasMany(x=>x.LuaChon).WithOne().HasForeignKey(x=>x.BinhChonId).OnDelete(DeleteBehavior.Restrict); b.HasOne<TinNhanChat>().WithMany().HasForeignKey(x=>x.TinNhanId).OnDelete(DeleteBehavior.Restrict); });
        moHinh.Entity<LuaChonBinhChonChat>(b => { b.ToTable("Chat_LuaChonBinhChon"); b.HasKey(x=>x.Id); });
        moHinh.Entity<PhieuBinhChonChat>(b => { b.ToTable("Chat_PhieuBinhChon"); b.HasKey(x=>new{x.LuaChonId,x.TaiKhoanId}); b.HasOne<LuaChonBinhChonChat>().WithMany().HasForeignKey(x=>x.LuaChonId).OnDelete(DeleteBehavior.Restrict); });
        moHinh.Entity<LienKetNhiemVuChat>(b => { b.ToTable("Chat_LienKetNhiemVu"); b.HasKey(x=>new{x.TinNhanId,x.CongViecId}); b.HasOne<TinNhanChat>().WithMany().HasForeignKey(x=>x.TinNhanId).OnDelete(DeleteBehavior.Restrict); });
    }
}

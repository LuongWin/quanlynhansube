using System.ComponentModel.DataAnnotations;
namespace DuAn.Api.Mien;

public enum TrangThaiDuAn { KhoiTao = 1, DangThucHien = 2, TamDung = 3, HoanThanh = 4, Huy = 5 }
public enum LoaiDuAn { RiengTu = 0, CongKhai = 1 }
public enum VaiTroDuAn { Member = 0, PM = 1, TeamLead = 2, QA = 3, BA = 4 }
public enum TrangThaiGiaiDoan { Mo = 1, TamDung = 2, DaDong = 3 }
public enum TrangThaiViec { ChuaNhan = 0, DangLam = 1, DanhGia = 2, HoanThanh = 3, QuaHan = 4, DaDong = 5 }
public enum MucDoUuTien { Thap = 0, TrungBinh = 1, Cao = 2 }

public sealed class DuAn
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid NguoiTaoId { get; set; }
    public string TenNguoiTao { get; set; } = "";
    public Guid? PhongBanChuTriId { get; set; }
    public string? TenPhongBanChuTri { get; set; }
    public string TenDuAn { get; set; } = "";
    public string MoTa { get; set; } = "";
    public DateTime NgayBatDau { get; set; }
    public DateTime? NgayKetThucDuKien { get; set; }
    public DateTime? NgayKetThucThucTe { get; set; }
    public TrangThaiDuAn TrangThaiDuAn { get; set; } = TrangThaiDuAn.KhoiTao;
    public LoaiDuAn LoaiDuAn { get; set; }
    public bool DaXoa { get; set; }
    public string? MaYeuCau { get; set; }
    public string DauVanTay { get; set; } = "";
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;
    public DateTime NgayCapNhat { get; set; } = DateTime.UtcNow;
    [Timestamp] public byte[] PhienBan { get; set; } = [];
    public List<ThanhVienDuAn> DanhSachThanhVien { get; set; } = [];
    public List<GiaiDoanDuAn> DanhSachGiaiDoan { get; set; } = [];
}

public sealed class GiaiDoanDuAn
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DuAnId { get; set; }
    public DuAn DuAn { get; set; } = null!;
    public string TenGiaiDoan { get; set; } = "";
    public string MoTa { get; set; } = "";
    public int ThuTu { get; set; }
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayHanChot { get; set; }
    public TrangThaiGiaiDoan TrangThai { get; set; } = TrangThaiGiaiDoan.Mo;
    public string? LyDoMoLai { get; set; }
    public bool DaXoa { get; set; }
    public Guid NguoiTaoId { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;
    public DateTime NgayCapNhat { get; set; } = DateTime.UtcNow;
    [Timestamp] public byte[] PhienBan { get; set; } = [];
}

public sealed class ThanhVienDuAn
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DuAnId { get; set; }
    public Guid NhanVienId { get; set; }
    public string MaNhanVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string TenChucVu { get; set; } = "";
    public string TenPhongBan { get; set; } = "";
    public VaiTroDuAn VaiTro { get; set; }
    public bool DaXoa { get; set; }
    public DateTime NgayThamGia { get; set; } = DateTime.UtcNow;
}

public sealed class GiaoViec
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? DuAnId { get; set; }
    public DuAn? DuAn { get; set; }
    public Guid? GiaiDoanId { get; set; }
    public GiaiDoanDuAn? GiaiDoan { get; set; }
    public Guid? PhongBanId { get; set; }
    public bool TuHoanTat { get; set; }
    public Guid NguoiGiaoViecId { get; set; }
    public string TenNguoiGiaoViec { get; set; } = "";
    public Guid NguoiNhanViecId { get; set; }
    public string TenNguoiNhanViec { get; set; } = "";
    public string TieuDe { get; set; } = "";
    public string MoTa { get; set; } = "";
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayHanChot { get; set; }
    public DateTime? NgayHoanThanh { get; set; }
    public TrangThaiViec TrangThaiViec { get; set; }
    public MucDoUuTien MucDoUuTien { get; set; }
    public int? DiemDanhGia { get; set; }
    public string? NhanXetPM { get; set; }
    public byte[]? BaoCaoKetQuaNen { get; set; }
    public string? MaYeuCau { get; set; }
    public string DauVanTay { get; set; } = "";
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;
    public DateTime? NgayCapNhat { get; set; }
    [Timestamp] public byte[] PhienBan { get; set; } = [];
}

public sealed class TepDinhKem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid GiaoViecId { get; set; }
    public string TenTep { get; set; } = "";
    public string DuongDan { get; set; } = "";
    public string LoaiTep { get; set; } = "";
    public long KichThuoc { get; set; }
}

public sealed class LichSuDuAn
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? DuAnId { get; set; }
    public Guid? GiaiDoanId { get; set; }
    public Guid? GiaoViecId { get; set; }
    public Guid NguoiThucHienId { get; set; }
    public string HanhDong { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public string? GhiChu { get; set; }
    public DateTime ThoiDiem { get; set; } = DateTime.UtcNow;
}

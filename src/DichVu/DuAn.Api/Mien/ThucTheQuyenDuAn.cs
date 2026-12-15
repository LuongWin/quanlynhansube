using NhanSuMoi.HopDong;

namespace DuAn.Api.Mien;

public static class MaChucNangDuAn
{
    public const string DU_AN = "DU_AN";
    public const string GIAI_DOAN_DU_AN = "GIAI_DOAN_DU_AN";
    public const string CONG_VIEC_QUAN_LY = "CONG_VIEC_QUAN_LY";
    public const string CONG_VIEC_CA_NHAN = "CONG_VIEC_CA_NHAN";
}

public static class MaHoatDongDuAn
{
    public const int Xem = 1;
    public const int Them = 2;
    public const int Sua = 3;
    public const int Xoa = 4;
    public const int QuanLyThanhVien = 7;
    public const int ChiDinhPM = 8;
    public const int XemLichSu = 9;
    public const int GuiThongBao = 10;
    public const int DongGiaiDoan = 11;
    public const int MoLaiGiaiDoan = 12;
    public const int GiaoViec = 13;
    public const int NhanViec = 14;
    public const int NopBaoCao = 15;
    public const int TraViec = 16;
    public const int DuyetDong = 17;
    public const int ChuyenGiaiDoan = 18;
    public const int TuTao = 19;

    public static readonly IReadOnlyDictionary<string, int[]> TheoChucNang = new Dictionary<string, int[]>
    {
        [MaChucNangDuAn.DU_AN] = [Xem, Them, Sua, Xoa, QuanLyThanhVien, ChiDinhPM, XemLichSu, GuiThongBao],
        [MaChucNangDuAn.GIAI_DOAN_DU_AN] = [Xem, Them, Sua, Xoa, DongGiaiDoan, MoLaiGiaiDoan],
        [MaChucNangDuAn.CONG_VIEC_QUAN_LY] = [Xem, GiaoViec, TraViec, DuyetDong, ChuyenGiaiDoan],
        [MaChucNangDuAn.CONG_VIEC_CA_NHAN] = [Xem, TuTao, NhanViec, NopBaoCao]
    };

    public static bool HoTroChoVaiTroDuAn(string maChucNang, int hoatDong) =>
        TheoChucNang.TryGetValue(maChucNang, out var ds) && ds.Contains(hoatDong) &&
        !(maChucNang == MaChucNangDuAn.DU_AN && hoatDong is Them or Xoa);

    public static IReadOnlyList<(string MaChucNang, int HoatDong)> MacDinhVaiTroDuAn(VaiTroDuAn vaiTro) => vaiTro switch
    {
        VaiTroDuAn.PM =>
        [
            (MaChucNangDuAn.DU_AN, Xem), (MaChucNangDuAn.DU_AN, Sua),
            (MaChucNangDuAn.DU_AN, QuanLyThanhVien), (MaChucNangDuAn.DU_AN, ChiDinhPM),
            (MaChucNangDuAn.DU_AN, XemLichSu), (MaChucNangDuAn.DU_AN, GuiThongBao),
            (MaChucNangDuAn.GIAI_DOAN_DU_AN, Xem), (MaChucNangDuAn.GIAI_DOAN_DU_AN, Them),
            (MaChucNangDuAn.GIAI_DOAN_DU_AN, Sua), (MaChucNangDuAn.GIAI_DOAN_DU_AN, Xoa),
            (MaChucNangDuAn.GIAI_DOAN_DU_AN, DongGiaiDoan), (MaChucNangDuAn.GIAI_DOAN_DU_AN, MoLaiGiaiDoan),
            (MaChucNangDuAn.CONG_VIEC_QUAN_LY, Xem), (MaChucNangDuAn.CONG_VIEC_QUAN_LY, GiaoViec),
            (MaChucNangDuAn.CONG_VIEC_QUAN_LY, TraViec), (MaChucNangDuAn.CONG_VIEC_QUAN_LY, DuyetDong),
            (MaChucNangDuAn.CONG_VIEC_QUAN_LY, ChuyenGiaiDoan),
            (MaChucNangDuAn.CONG_VIEC_CA_NHAN, Xem), (MaChucNangDuAn.CONG_VIEC_CA_NHAN, TuTao),
            (MaChucNangDuAn.CONG_VIEC_CA_NHAN, NhanViec), (MaChucNangDuAn.CONG_VIEC_CA_NHAN, NopBaoCao)
        ],
        VaiTroDuAn.TeamLead =>
        [
            (MaChucNangDuAn.DU_AN, Xem), (MaChucNangDuAn.DU_AN, XemLichSu), (MaChucNangDuAn.DU_AN, GuiThongBao),
            (MaChucNangDuAn.GIAI_DOAN_DU_AN, Xem),
            (MaChucNangDuAn.CONG_VIEC_QUAN_LY, Xem), (MaChucNangDuAn.CONG_VIEC_QUAN_LY, GiaoViec),
            (MaChucNangDuAn.CONG_VIEC_QUAN_LY, TraViec), (MaChucNangDuAn.CONG_VIEC_QUAN_LY, DuyetDong),
            (MaChucNangDuAn.CONG_VIEC_QUAN_LY, ChuyenGiaiDoan),
            (MaChucNangDuAn.CONG_VIEC_CA_NHAN, Xem), (MaChucNangDuAn.CONG_VIEC_CA_NHAN, TuTao),
            (MaChucNangDuAn.CONG_VIEC_CA_NHAN, NhanViec), (MaChucNangDuAn.CONG_VIEC_CA_NHAN, NopBaoCao)
        ],
        VaiTroDuAn.Member or VaiTroDuAn.QA or VaiTroDuAn.BA =>
        [
            (MaChucNangDuAn.DU_AN, Xem),
            (MaChucNangDuAn.GIAI_DOAN_DU_AN, Xem),
            (MaChucNangDuAn.CONG_VIEC_CA_NHAN, Xem), (MaChucNangDuAn.CONG_VIEC_CA_NHAN, TuTao),
            (MaChucNangDuAn.CONG_VIEC_CA_NHAN, NhanViec), (MaChucNangDuAn.CONG_VIEC_CA_NHAN, NopBaoCao)
        ],
        _ => []
    };
}

// Bản sao Read-Model tài khoản/cơ cấu đồng bộ từ NhanSu.Api qua Outbox/RabbitMQ.
public sealed class BangTaiKhoanQuyen
{
    public Guid TaiKhoanId { get; set; }
    public Guid NhanVienId { get; set; }
    public bool HoatDong { get; set; }
    public bool LaAdminGoc { get; set; }
    public bool LaQuanTriHeThong { get; set; }
    public string VaiTroIdsJson { get; set; } = "[]";
    public Guid? PhongBanId { get; set; }
    public string PhongBanPhuTrachIdsJson { get; set; } = "[]";
    public long PhienBanDongBo { get; set; }
}

// Bản sao Read-Model quyền vai trò hệ thống đồng bộ từ NhanSu.Api.
public sealed class BangQuyenHeThong
{
    public Guid VaiTroId { get; set; }
    public string MaVaiTro { get; set; } = "";
    public string MaChucNang { get; set; } = "";
    public int HoatDong { get; set; }
    public PhamViQuyenDuAn PhamVi { get; set; }
}

public sealed class TrangThaiDongBoQuyen
{
    public int Id { get; set; } = 1;
    public long PhienBanCuoi { get; set; }
    public DateTime? LanDongBoCuoi { get; set; }
    public int PhienBanQuyenVaiTroDuAn { get; set; }
}

// Mẫu quyền theo vai trò nội bộ dự án (PM/TeamLead/Member/QA/BA) do DuAn.Api sở hữu (ADR-0002).
public sealed class QuyenVaiTroDuAn
{
    public VaiTroDuAn VaiTroDuAn { get; set; }
    public string MaChucNang { get; set; } = "";
    public int HoatDong { get; set; }
}

public sealed class NhatKyQuyenDuAn
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TaiKhoanId { get; set; }
    public string HanhDong { get; set; } = "";
    public string DuLieuCu { get; set; } = "";
    public string DuLieuMoi { get; set; } = "";
    public DateTime ThoiDiem { get; set; } = DateTime.UtcNow;
}

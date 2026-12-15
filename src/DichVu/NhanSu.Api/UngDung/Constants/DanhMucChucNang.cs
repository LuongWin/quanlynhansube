using HRM.Domain.Enums;
using NhanSuMoi.HopDong;

namespace HRM.Application.Constants;

public static class DanhMucChucNang
{
    public const string PHONG_BAN = "PHONG_BAN";
    public const string DU_AN = "DU_AN";
    public const string GIAI_DOAN_DU_AN = "GIAI_DOAN_DU_AN";
    public const string QUAN_LY_CONG_VIEC = "QUAN_LY_CONG_VIEC";
    public const string CONG_VIEC_QUAN_LY = "CONG_VIEC_QUAN_LY";
    public const string CONG_VIEC_CA_NHAN = "CONG_VIEC_CA_NHAN";

    public const int PHIEN_BAN_KHOI_TAO = 1;
    public const int PHIEN_BAN_KHOI_TAO_DU_AN = 1;

    public static IReadOnlyList<HoatDong> HoatDongPhongBan { get; } =
        Array.AsReadOnly(new[]
        {
            HoatDong.Xem, HoatDong.Them, HoatDong.Sua, HoatDong.Xoa,
            HoatDong.PhanCongTruongPhong, HoatDong.XemNhanSu
        });

    public static IReadOnlyList<HoatDong> HoatDongDuAn { get; } =
        Array.AsReadOnly(new[]
        {
            HoatDong.Xem, HoatDong.Them, HoatDong.Sua, HoatDong.Xoa,
            HoatDong.QuanLyThanhVien, HoatDong.ChiDinhPM, HoatDong.XemLichSu, HoatDong.GuiThongBao
        });

    public static IReadOnlyList<HoatDong> HoatDongGiaiDoanDuAn { get; } =
        Array.AsReadOnly(new[]
        {
            HoatDong.Xem, HoatDong.Them, HoatDong.Sua, HoatDong.Xoa,
            HoatDong.DongGiaiDoan, HoatDong.MoLaiGiaiDoan
        });

    public static IReadOnlyList<HoatDong> HoatDongCongViecQuanLy { get; } =
        Array.AsReadOnly(new[]
        {
            HoatDong.Xem, HoatDong.GiaoViec, HoatDong.TraViec, HoatDong.DuyetDong, HoatDong.ChuyenGiaiDoan
        });

    public static IReadOnlyList<HoatDong> HoatDongCongViecCaNhan { get; } =
        Array.AsReadOnly(new[]
        {
            HoatDong.Xem, HoatDong.TuTao, HoatDong.NhanViec, HoatDong.NopBaoCao
        });

    public static IReadOnlyList<string> ChucNangDuAn { get; } =
        Array.AsReadOnly(new[] { DU_AN, GIAI_DOAN_DU_AN, CONG_VIEC_QUAN_LY, CONG_VIEC_CA_NHAN });

    // Giữ hành vi cũ của Phòng ban để các service/test Phòng ban không thay đổi.
    public static bool HoTro(string maChucNang, HoatDong hoatDong) =>
        maChucNang == PHONG_BAN && HoatDongPhongBan.Contains(hoatDong);

    public static bool HoTroDuAn(string maChucNang, HoatDong hoatDong) => maChucNang switch
    {
        DU_AN => HoatDongDuAn.Contains(hoatDong),
        GIAI_DOAN_DU_AN => HoatDongGiaiDoanDuAn.Contains(hoatDong),
        CONG_VIEC_QUAN_LY => HoatDongCongViecQuanLy.Contains(hoatDong),
        CONG_VIEC_CA_NHAN => HoatDongCongViecCaNhan.Contains(hoatDong),
        _ => false
    };

    public static IReadOnlyList<HoatDong> LayHoatDongDuAn(string maChucNang) => maChucNang switch
    {
        DU_AN => HoatDongDuAn,
        GIAI_DOAN_DU_AN => HoatDongGiaiDoanDuAn,
        CONG_VIEC_QUAN_LY => HoatDongCongViecQuanLy,
        CONG_VIEC_CA_NHAN => HoatDongCongViecCaNhan,
        _ => Array.Empty<HoatDong>()
    };

    public static IReadOnlyList<HoatDong> LayQuyenMacDinh(string maVaiTro) => maVaiTro switch
    {
        HangSoVaiTro.ADMIN or HangSoVaiTro.DIRECTOR => HoatDongPhongBan,
        HangSoVaiTro.MANAGER => Array.AsReadOnly(new[] { HoatDong.Xem, HoatDong.XemNhanSu }),
        _ => Array.Empty<HoatDong>()
    };

    public static IReadOnlyList<(string MaChucNang, HoatDong HoatDong, PhamViQuyenDuAn PhamVi)> LayQuyenMacDinhDuAn(string maVaiTro)
    {
        var ketQua = new List<(string, HoatDong, PhamViQuyenDuAn)>();
        void ThemTatCa(string maChucNang, IEnumerable<HoatDong> hoatDongs, PhamViQuyenDuAn phamVi)
        {
            foreach (var h in hoatDongs) ketQua.Add((maChucNang, h, phamVi));
        }

        switch (maVaiTro)
        {
            case HangSoVaiTro.ADMIN:
            case HangSoVaiTro.DIRECTOR:
                ThemTatCa(DU_AN, HoatDongDuAn, PhamViQuyenDuAn.ToanBo);
                ThemTatCa(GIAI_DOAN_DU_AN, HoatDongGiaiDoanDuAn, PhamViQuyenDuAn.ToanBo);
                ThemTatCa(CONG_VIEC_QUAN_LY, HoatDongCongViecQuanLy, PhamViQuyenDuAn.ToanBo);
                ThemTatCa(CONG_VIEC_CA_NHAN, HoatDongCongViecCaNhan, PhamViQuyenDuAn.DuAnThamGiaHoacCongKhai);
                break;
            case HangSoVaiTro.MANAGER:
                ThemTatCa(DU_AN, HoatDongDuAn, PhamViQuyenDuAn.PhongPhuTrach);
                ThemTatCa(GIAI_DOAN_DU_AN, HoatDongGiaiDoanDuAn, PhamViQuyenDuAn.PhongPhuTrach);
                ThemTatCa(CONG_VIEC_QUAN_LY, HoatDongCongViecQuanLy, PhamViQuyenDuAn.PhongPhuTrach);
                ThemTatCa(CONG_VIEC_CA_NHAN, HoatDongCongViecCaNhan, PhamViQuyenDuAn.DuAnThamGiaHoacCongKhai);
                break;
            case HangSoVaiTro.USER:
                ketQua.Add((DU_AN, HoatDong.Xem, PhamViQuyenDuAn.DuAnThamGiaHoacCongKhai));
                ketQua.Add((GIAI_DOAN_DU_AN, HoatDong.Xem, PhamViQuyenDuAn.DuAnThamGiaHoacCongKhai));
                ThemTatCa(CONG_VIEC_CA_NHAN, HoatDongCongViecCaNhan, PhamViQuyenDuAn.DuAnThamGiaHoacCongKhai);
                break;
        }
        return ketQua;
    }
}

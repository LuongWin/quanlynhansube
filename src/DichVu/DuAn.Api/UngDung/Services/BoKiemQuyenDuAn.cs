using System.Security.Claims;
using System.Text.Json;
using DuAn.Api.Mien;
using Microsoft.EntityFrameworkCore;
using NhanSuMoi.HopDong;

namespace DuAn.Api.UngDung;

public sealed record BoQuyenNguoiDung(
    Guid TaiKhoanId,
    Guid NhanVienId,
    bool LaAdminGoc,
    bool LaQuanTriHeThong,
    Guid? PhongBanId,
    Guid[] PhongBanPhuTrachIds,
    Dictionary<(string MaChucNang, int HoatDong), PhamViQuyenDuAn> QuyenHeThong,
    Dictionary<VaiTroDuAn, HashSet<(string MaChucNang, int HoatDong)>> QuyenTheoVaiTroDuAn);

public sealed record QuyenThaoTacDuAnResponse(
    bool CoTheSuaDuAn,
    bool CoTheXoaDuAn,
    bool CoTheQuanLyThanhVien,
    bool CoTheChiDinhPM,
    bool CoTheXemLichSu,
    bool CoTheGuiThongBao,
    bool CoTheTaoGiaiDoan,
    bool CoTheSuaGiaiDoan,
    bool CoTheXoaGiaiDoan,
    bool CoTheDongGiaiDoan,
    bool CoTheMoLaiGiaiDoan,
    bool CoTheGiaoViec,
    bool CoTheTuTaoViec,
    bool CoTheDuyetDong,
    bool CoTheChuyenGiaiDoan,
    bool LaViewer,
    string? VaiTroDuAnThucTe)
{
    public bool SuaDuAn => CoTheSuaDuAn;
    public bool XoaDuAn => CoTheXoaDuAn;
    public bool QuanLyThanhVien => CoTheQuanLyThanhVien;
    public bool ChiDinhPM => CoTheChiDinhPM;
    public bool QuanLyGiaiDoan => CoTheTaoGiaiDoan || CoTheSuaGiaiDoan || CoTheXoaGiaiDoan || CoTheDongGiaiDoan || CoTheMoLaiGiaiDoan;
    public bool TaoGiaiDoan => CoTheTaoGiaiDoan;
    public bool SuaGiaiDoan => CoTheSuaGiaiDoan;
    public bool XoaGiaiDoan => CoTheXoaGiaiDoan;
    public bool DongGiaiDoan => CoTheDongGiaiDoan;
    public bool MoLaiGiaiDoan => CoTheMoLaiGiaiDoan;
    public bool GiaoViec => CoTheGiaoViec;
    public bool TaoCongViec => CoTheTuTaoViec;
    public bool DuyetCongViec => CoTheDuyetDong;
    public bool ChuyenGiaiDoan => CoTheChuyenGiaiDoan;
    public bool GuiThongBao => CoTheGuiThongBao;
    public bool XemBaoCao => !LaViewer;
}

// Đánh giá quyền hoàn toàn trên Read-Model cục bộ + bảng QuyenVaiTroDuAn, không gọi HTTP về Nhân sự.
public sealed class BoKiemQuyenDuAn(DuLieuDichVu duLieu, IHttpContextAccessor nguCanh)
{
    private BoQuyenNguoiDung? _cacheTrongRequest;

    public async Task<BoQuyenNguoiDung> LayBoQuyenAsync(CancellationToken huy)
    {
        if (_cacheTrongRequest != null) return _cacheTrongRequest;

        var user = nguCanh.HttpContext?.User ?? throw new LoiNghiepVuException(401, "Chưa đăng nhập.");
        if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var taiKhoanId) || taiKhoanId == Guid.Empty)
            throw new LoiNghiepVuException(401, "Phiên đăng nhập không hợp lệ.");

        var tk = await duLieu.BangTaiKhoanQuyen.AsNoTracking()
            .SingleOrDefaultAsync(t => t.TaiKhoanId == taiKhoanId, huy);

        if (tk == null)
            throw new LoiNghiepVuException(503, "Dữ liệu phân quyền Dự án chưa được đồng bộ. Vui lòng thử lại sau.");
        if (!tk.HoatDong || tk.NhanVienId == Guid.Empty)
            throw new LoiNghiepVuException(403, "Tài khoản hoặc hồ sơ nhân viên không còn hoạt động.");

        var vaiTroIds = JsonSerializer.Deserialize<Guid[]>(tk.VaiTroIdsJson) ?? [];
        var phongPhuTrach = JsonSerializer.Deserialize<Guid[]>(tk.PhongBanPhuTrachIdsJson) ?? [];

        var quyenHeThongRows = vaiTroIds.Length > 0
            ? await duLieu.BangQuyenHeThong.AsNoTracking()
                .Where(q => vaiTroIds.Contains(q.VaiTroId))
                .ToListAsync(huy)
            : [];

        var laQuanTriHeThong = tk.LaAdminGoc || tk.LaQuanTriHeThong;
        var mapHeThong = new Dictionary<(string, int), PhamViQuyenDuAn>();

        if (tk.LaAdminGoc)
        {
            foreach (var (maChucNang, dsHoatDong) in MaHoatDongDuAn.TheoChucNang)
            {
                var pv = maChucNang == MaChucNangDuAn.CONG_VIEC_CA_NHAN
                    ? PhamViQuyenDuAn.DuAnThamGiaHoacCongKhai
                    : PhamViQuyenDuAn.ToanBo;
                foreach (var h in dsHoatDong)
                    mapHeThong[(maChucNang, h)] = pv;
            }
        }
        else
        {
            foreach (var nhom in quyenHeThongRows.GroupBy(q => (q.MaChucNang, q.HoatDong)))
                mapHeThong[nhom.Key] = nhom.Max(x => x.PhamVi);

            // Đảm bảo có quyền Xem mới được tính các quyền thao tác khác của cùng chức năng.
            var chucNangKhongCoXem = mapHeThong.Keys
                .Select(k => k.Item1).Distinct()
                .Where(ma => !mapHeThong.ContainsKey((ma, MaHoatDongDuAn.Xem)))
                .ToHashSet();
            foreach (var key in mapHeThong.Keys.Where(k => chucNangKhongCoXem.Contains(k.Item1)).ToArray())
                mapHeThong.Remove(key);
        }

        var tatCaQuyenVaiTroDuAn = await duLieu.QuyenVaiTroDuAn.AsNoTracking().ToListAsync(huy);
        var mapVaiTroDuAn = tatCaQuyenVaiTroDuAn
            .GroupBy(q => q.VaiTroDuAn)
            .ToDictionary(
                g => g.Key,
                g =>
                {
                    var tap = g.Select(x => (x.MaChucNang, x.HoatDong)).ToHashSet();
                    var khongXem = tap.Select(x => x.MaChucNang).Distinct()
                        .Where(ma => !tap.Contains((ma, MaHoatDongDuAn.Xem))).ToHashSet();
                    tap.RemoveWhere(x => khongXem.Contains(x.MaChucNang));
                    return tap;
                });

        _cacheTrongRequest = new BoQuyenNguoiDung(
            tk.TaiKhoanId, tk.NhanVienId, tk.LaAdminGoc, laQuanTriHeThong,
            tk.PhongBanId, phongPhuTrach, mapHeThong, mapVaiTroDuAn);
        return _cacheTrongRequest;
    }

    public static PhamViQuyenDuAn LayPhamViHeThong(BoQuyenNguoiDung bo, string maChucNang, int hoatDong) =>
        bo.QuyenHeThong.TryGetValue((maChucNang, hoatDong), out var pv) ? pv : PhamViQuyenDuAn.Khong;

    public static bool CoQuyenHeThongTrenPhong(BoQuyenNguoiDung bo, string maChucNang, int hoatDong, Guid? phongBanChuTriId)
    {
        var pv = LayPhamViHeThong(bo, maChucNang, hoatDong);
        if (pv == PhamViQuyenDuAn.ToanBo) return true;
        if (pv == PhamViQuyenDuAn.PhongPhuTrach)
            return phongBanChuTriId.HasValue && bo.PhongBanPhuTrachIds.Contains(phongBanChuTriId.Value);
        return false;
    }

    public static VaiTroDuAn? LayVaiTroTrongDuAn(BoQuyenNguoiDung bo, Mien.DuAn duAn) =>
        duAn.DanhSachThanhVien.SingleOrDefault(t => !t.DaXoa && t.NhanVienId == bo.NhanVienId)?.VaiTro;

    public static bool CoQuyenVaiTroDuAn(BoQuyenNguoiDung bo, VaiTroDuAn? vaiTro, string maChucNang, int hoatDong) =>
        vaiTro.HasValue &&
        bo.QuyenTheoVaiTroDuAn.TryGetValue(vaiTro.Value, out var tap) &&
        tap.Contains((maChucNang, hoatDong));

    public static bool CoQuyenTrenDuAn(BoQuyenNguoiDung bo, Mien.DuAn duAn, string maChucNang, int hoatDong)
    {
        if (bo.LaAdminGoc) return true;

        var vaiTro = LayVaiTroTrongDuAn(bo, duAn);
        if (CoQuyenVaiTroDuAn(bo, vaiTro, maChucNang, hoatDong))
            return true;

        var pv = LayPhamViHeThong(bo, maChucNang, hoatDong);
        if (pv == PhamViQuyenDuAn.ToanBo) return true;
        if (pv == PhamViQuyenDuAn.PhongPhuTrach)
            return duAn.PhongBanChuTriId.HasValue && bo.PhongBanPhuTrachIds.Contains(duAn.PhongBanChuTriId.Value);
        if (pv == PhamViQuyenDuAn.DuAnThamGiaHoacCongKhai)
        {
            // Phạm vi tham gia/công khai chỉ cho phép đọc hoặc thao tác cá nhân khi thực sự là thành viên.
            if (hoatDong == MaHoatDongDuAn.Xem)
                return vaiTro.HasValue || duAn.LoaiDuAn == LoaiDuAn.CongKhai;
            return vaiTro.HasValue && maChucNang == MaChucNangDuAn.CONG_VIEC_CA_NHAN;
        }
        return false;
    }

    public static bool LaViewer(BoQuyenNguoiDung bo, Mien.DuAn duAn)
    {
        if (bo.LaAdminGoc) return false;
        if (LayVaiTroTrongDuAn(bo, duAn).HasValue) return false;
        if (CoQuyenHeThongTrenPhong(bo, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.Xem, duAn.PhongBanChuTriId))
            return false;
        return duAn.LoaiDuAn == LoaiDuAn.CongKhai;
    }

    public static QuyenThaoTacDuAnResponse TinhQuyenThaoTac(BoQuyenNguoiDung bo, Mien.DuAn duAn)
    {
        var vaiTro = LayVaiTroTrongDuAn(bo, duAn);
        return new QuyenThaoTacDuAnResponse(
            CoTheSuaDuAn: CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.Sua),
            CoTheXoaDuAn: CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.Xoa),
            CoTheQuanLyThanhVien: CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.QuanLyThanhVien),
            CoTheChiDinhPM: CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.ChiDinhPM),
            CoTheXemLichSu: CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.XemLichSu),
            CoTheGuiThongBao: CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.GuiThongBao),
            CoTheTaoGiaiDoan: CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.GIAI_DOAN_DU_AN, MaHoatDongDuAn.Them),
            CoTheSuaGiaiDoan: CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.GIAI_DOAN_DU_AN, MaHoatDongDuAn.Sua),
            CoTheXoaGiaiDoan: CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.GIAI_DOAN_DU_AN, MaHoatDongDuAn.Xoa),
            CoTheDongGiaiDoan: CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.GIAI_DOAN_DU_AN, MaHoatDongDuAn.DongGiaiDoan),
            CoTheMoLaiGiaiDoan: CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.GIAI_DOAN_DU_AN, MaHoatDongDuAn.MoLaiGiaiDoan),
            CoTheGiaoViec: CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.CONG_VIEC_QUAN_LY, MaHoatDongDuAn.GiaoViec),
            CoTheTuTaoViec: vaiTro.HasValue && CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.CONG_VIEC_CA_NHAN, MaHoatDongDuAn.TuTao),
            CoTheDuyetDong: CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.CONG_VIEC_QUAN_LY, MaHoatDongDuAn.DuyetDong),
            CoTheChuyenGiaiDoan: CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.CONG_VIEC_QUAN_LY, MaHoatDongDuAn.ChuyenGiaiDoan),
            LaViewer: LaViewer(bo, duAn),
            VaiTroDuAnThucTe: vaiTro?.ToString());
    }
}

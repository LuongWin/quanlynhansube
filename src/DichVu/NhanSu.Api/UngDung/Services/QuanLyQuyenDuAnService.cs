using System.Security.Cryptography;
using System.Text.Json;
using HRM.Application.Constants;
using HRM.Application.DTOs.PhanQuyen;
using HRM.Application.Exceptions;
using HRM.Application.Interfaces.Services;
using HRM.Domain.Entities;
using HRM.Domain.Enums;
using HRM.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using NhanSuMoi.HopDong;

namespace HRM.Application.Services;

public sealed class QuanLyQuyenDuAnService(
    ApplicationDbContext duLieu,
    IPhanQuyenService phanQuyen,
    ICurrentUserService nguoiDung,
    DongBoQuyenDuAnService dongBo)
{
    private static readonly string[] MA_VAI_TRO =
        [HangSoVaiTro.ADMIN, HangSoVaiTro.DIRECTOR, HangSoVaiTro.MANAGER, HangSoVaiTro.USER];

    private IQueryable<MucTrinhDonResponse> ChucNangDuAnQuery() => duLieu.ChucNang.AsNoTracking()
        .Where(c => !c.DaXoa && DanhMucChucNang.ChucNangDuAn.Contains(c.MaChucNang))
        .OrderBy(c => c.ThuTu)
        .Select(c => new MucTrinhDonResponse(c.Id, c.MaChucNang, c.TenChucNang,
            c.ChucNangChaId, c.DuongDan, c.BieuTuong, c.ThuTu));

    public async Task<QuyenDuAnCuaToiResponse> LayQuyenCuaToiAsync(CancellationToken huy)
    {
        var taiKhoanId = nguoiDung.TaiKhoanId ?? throw new LoiNghiepVuException(401, "Chưa đăng nhập.");
        var taiKhoan = await duLieu.TaiKhoan.AsNoTracking()
            .Where(t => t.Id == taiKhoanId && !t.DaXoa && t.TrangThai)
            .Select(t => new { t.Id, t.LaAdminGoc })
            .SingleOrDefaultAsync(huy)
            ?? throw new LoiNghiepVuException(403, "Tài khoản không còn hoạt động.");

        var nhanVien = await duLieu.NhanVien.AsNoTracking()
            .Where(n => n.TaiKhoanId == taiKhoanId && !n.DaXoa)
            .Select(n => new { n.Id, n.TrangThaiLamViec })
            .FirstOrDefaultAsync(huy);

        var phongPhuTrach = nhanVien != null && nhanVien.TrangThaiLamViec == TrangThaiLamViec.DangLamViec
            ? await duLieu.PhongBan.AsNoTracking()
                .Where(p => !p.DaXoa && p.TruongPhongId == nhanVien.Id)
                .Select(p => p.Id)
                .ToArrayAsync(huy)
            : Array.Empty<Guid>();

        IReadOnlyList<QuyenDuAnItemDto> quyenHieuLuc;
        if (taiKhoan.LaAdminGoc)
        {
            var ds = new List<QuyenDuAnItemDto>();
            foreach (var ma in DanhMucChucNang.ChucNangDuAn)
            {
                var phamVi = ma == DanhMucChucNang.CONG_VIEC_CA_NHAN
                    ? PhamViQuyenDuAn.DuAnThamGiaHoacCongKhai
                    : PhamViQuyenDuAn.ToanBo;
                foreach (var h in DanhMucChucNang.LayHoatDongDuAn(ma))
                    ds.Add(new QuyenDuAnItemDto(ma, h, phamVi));
            }
            quyenHieuLuc = ds;
        }
        else
        {
            var raw = await (
                from tk in duLieu.TaiKhoan.AsNoTracking()
                join gan in duLieu.TaiKhoan_VaiTro.AsNoTracking() on tk.Id equals gan.TaiKhoanId
                join vt in duLieu.VaiTro.AsNoTracking() on gan.VaiTroId equals vt.Id
                join q in duLieu.VaiTro_Quyen.AsNoTracking() on vt.Id equals q.VaiTroId
                join cn in duLieu.ChucNang.AsNoTracking() on q.ChucNangId equals cn.Id
                join pv in duLieu.PhamViVaiTroQuyenDuAn.AsNoTracking()
                    on new { q.VaiTroId, q.ChucNangId, q.HoatDong }
                    equals new { pv.VaiTroId, pv.ChucNangId, pv.HoatDong } into pvJoin
                from pv in pvJoin.DefaultIfEmpty()
                where tk.Id == taiKhoanId && tk.TrangThai && !tk.DaXoa && !vt.DaXoa && !cn.DaXoa
                    && DanhMucChucNang.ChucNangDuAn.Contains(cn.MaChucNang)
                select new
                {
                    cn.MaChucNang,
                    q.HoatDong,
                    PhamVi = pv != null ? pv.PhamVi : PhamViQuyenDuAn.DuAnThamGiaHoacCongKhai
                }
            ).ToListAsync(huy);

            // Hợp nhiều vai trò: lấy phạm vi rộng nhất cho mỗi cặp (MaChucNang, HoatDong).
            var hop = raw
                .Where(x => DanhMucChucNang.HoTroDuAn(x.MaChucNang, x.HoatDong))
                .GroupBy(x => (x.MaChucNang, x.HoatDong))
                .Select(g => new QuyenDuAnItemDto(g.Key.MaChucNang, g.Key.HoatDong, g.Max(x => x.PhamVi)))
                .ToArray();
            var duocXem = hop.Where(x => x.HoatDong == HoatDong.Xem).Select(x => x.MaChucNang).ToHashSet();
            quyenHieuLuc = hop.Where(x => duocXem.Contains(x.MaChucNang))
                .OrderBy(x => x.MaChucNang).ThenBy(x => x.HoatDong).ToArray();
        }

        var tatCaMenu = await duLieu.ChucNang.AsNoTracking()
            .Where(c => !c.DaXoa && (c.MaChucNang == DanhMucChucNang.DU_AN
                || c.MaChucNang == DanhMucChucNang.QUAN_LY_CONG_VIEC
                || c.MaChucNang == DanhMucChucNang.CONG_VIEC_QUAN_LY
                || c.MaChucNang == DanhMucChucNang.CONG_VIEC_CA_NHAN))
            .OrderBy(c => c.ThuTu)
            .Select(c => new MucTrinhDonResponse(c.Id, c.MaChucNang, c.TenChucNang,
                c.ChucNangChaId, c.DuongDan, c.BieuTuong, c.ThuTu))
            .ToListAsync(huy);

        var tapXem = quyenHieuLuc.Where(q => q.HoatDong == HoatDong.Xem).Select(q => q.MaChucNang).ToHashSet();
        var menuDuAn = tatCaMenu.Where(m => m.MaChucNang == DanhMucChucNang.DU_AN && tapXem.Contains(m.MaChucNang)).ToArray();

        var menuChaCongViec = tatCaMenu.SingleOrDefault(m => m.MaChucNang == DanhMucChucNang.QUAN_LY_CONG_VIEC);
        var menuConCongViec = tatCaMenu
            .Where(m => m.MaChucNang is DanhMucChucNang.CONG_VIEC_QUAN_LY or DanhMucChucNang.CONG_VIEC_CA_NHAN
                && tapXem.Contains(m.MaChucNang))
            .ToArray();
        var trinhDonCongViec = menuChaCongViec != null && menuConCongViec.Length > 0
            ? new MucTrinhDonCongViecResponse(menuChaCongViec, menuConCongViec)
            : null;

        return new QuyenDuAnCuaToiResponse(
            quyenHieuLuc,
            menuDuAn,
            trinhDonCongViec,
            taiKhoan.LaAdminGoc,
            await phanQuyen.LaQuanTriPhanQuyenAsync(huy),
            taiKhoanId,
            phongPhuTrach);
    }

    public async Task<DanhMucPhanQuyenDuAnResponse> LayDanhMucAsync(CancellationToken huy)
    {
        var vaiTro = await duLieu.VaiTro.AsNoTracking()
            .Where(v => !v.DaXoa && MA_VAI_TRO.Contains(v.MaVaiTro))
            .OrderByDescending(v => v.CapVaiTro)
            .Select(v => new VaiTroPhanQuyenResponse(v.Id, v.MaVaiTro, v.TenVaiTro))
            .ToListAsync(huy);
        var chucNangs = await ChucNangDuAnQuery().ToListAsync(huy);
        var dsChucNang = chucNangs.Select(c => new ChucNangPhanQuyenResponse(
            c,
            DanhMucChucNang.LayHoatDongDuAn(c.MaChucNang)
                .Select(h => new HoatDongResponse(h, h.ToString())).ToArray()))
            .ToArray();
        var dsPhamVi = new[]
        {
            new PhamViOptionResponse(PhamViQuyenDuAn.DuAnThamGiaHoacCongKhai, nameof(PhamViQuyenDuAn.DuAnThamGiaHoacCongKhai)),
            new PhamViOptionResponse(PhamViQuyenDuAn.PhongPhuTrach, nameof(PhamViQuyenDuAn.PhongPhuTrach)),
            new PhamViOptionResponse(PhamViQuyenDuAn.ToanBo, nameof(PhamViQuyenDuAn.ToanBo))
        };
        return new DanhMucPhanQuyenDuAnResponse(vaiTro, dsChucNang, dsPhamVi);
    }

    private async Task<Dictionary<string, Guid>> LayMapChucNangAsync(Guid vaiTroId, bool khoaVaiTro, CancellationToken huy)
    {
        var vaiTro = khoaVaiTro
            ? duLieu.VaiTro.FromSqlInterpolated($"SELECT * FROM [VaiTro] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {vaiTroId}")
            : duLieu.VaiTro.AsQueryable();
        if (!await vaiTro.AnyAsync(v => v.Id == vaiTroId && !v.DaXoa && MA_VAI_TRO.Contains(v.MaVaiTro), huy))
            throw new LoiNghiepVuException(404, "Không tìm thấy vai trò cần phân quyền.");

        var ds = await duLieu.ChucNang.AsNoTracking()
            .Where(c => !c.DaXoa && DanhMucChucNang.ChucNangDuAn.Contains(c.MaChucNang))
            .Select(c => new { c.MaChucNang, c.Id })
            .ToListAsync(huy);
        if (ds.Count != DanhMucChucNang.ChucNangDuAn.Count)
            throw new LoiNghiepVuException(409, "Danh mục chức năng Dự án chưa khởi tạo đầy đủ.");
        return ds.ToDictionary(x => x.MaChucNang, x => x.Id);
    }

    private static (QuyenVaiTroDuAnResponse MaTran, string PhienBan) TaoMaTran(
        Guid vaiTroId, IEnumerable<QuyenDuAnItemDto> danhSach)
    {
        var quyen = danhSach
            .OrderBy(q => q.MaChucNang, StringComparer.Ordinal)
            .ThenBy(q => q.HoatDong)
            .ToArray();
        var maTran = new QuyenVaiTroDuAnResponse(vaiTroId, quyen);
        var bam = SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(maTran));
        return (maTran, $"\"{Convert.ToHexString(bam)}\"");
    }

    private async Task<List<QuyenDuAnItemDto>> DocQuyenVaiTroAsync(
        Guid vaiTroId, Dictionary<string, Guid> mapChucNang, CancellationToken huy)
    {
        var idTheoMa = mapChucNang.Values.ToArray();
        var maTheoId = mapChucNang.ToDictionary(kv => kv.Value, kv => kv.Key);
        var rows = await (
            from q in duLieu.VaiTro_Quyen.AsNoTracking()
            join pv in duLieu.PhamViVaiTroQuyenDuAn.AsNoTracking()
                on new { q.VaiTroId, q.ChucNangId, q.HoatDong }
                equals new { pv.VaiTroId, pv.ChucNangId, pv.HoatDong } into pvJoin
            from pv in pvJoin.DefaultIfEmpty()
            where q.VaiTroId == vaiTroId && idTheoMa.Contains(q.ChucNangId)
            select new
            {
                q.ChucNangId,
                q.HoatDong,
                PhamVi = pv != null ? pv.PhamVi : PhamViQuyenDuAn.DuAnThamGiaHoacCongKhai
            }
        ).ToListAsync(huy);

        return rows.Select(r => new QuyenDuAnItemDto(maTheoId[r.ChucNangId], r.HoatDong, r.PhamVi)).ToList();
    }

    public async Task<(QuyenVaiTroDuAnResponse MaTran, string PhienBan)> LayQuyenVaiTroAsync(Guid id, CancellationToken huy)
    {
        var map = await LayMapChucNangAsync(id, false, huy);
        var quyen = await DocQuyenVaiTroAsync(id, map, huy);
        return TaoMaTran(id, quyen);
    }

    private static List<QuyenDuAnItemDto> KiemTra(CapNhatQuyenDuAnRequest yeuCau)
    {
        if (yeuCau.Quyen is null)
            throw new LoiNghiepVuException(400, "Cần gửi danh sách quyền. Gửi danh sách rỗng để thu hồi toàn bộ.");
        var ketQua = new List<QuyenDuAnItemDto>();
        var tap = new HashSet<(string, HoatDong)>();
        foreach (var q in yeuCau.Quyen)
        {
            if (q is null || !DanhMucChucNang.HoTroDuAn(q.MaChucNang, q.HoatDong))
                throw new LoiNghiepVuException(400, "Chức năng hoặc thao tác Dự án không hợp lệ.");
            if (q.PhamVi is not (PhamViQuyenDuAn.DuAnThamGiaHoacCongKhai or PhamViQuyenDuAn.PhongPhuTrach or PhamViQuyenDuAn.ToanBo))
                throw new LoiNghiepVuException(400, "Phạm vi quyền Dự án không hợp lệ.");
            if (!tap.Add((q.MaChucNang, q.HoatDong)))
                throw new LoiNghiepVuException(400, "Danh sách quyền bị trùng.");
            ketQua.Add(q);
        }

        foreach (var nhom in ketQua.GroupBy(q => q.MaChucNang))
        {
            if (!nhom.Any(q => q.HoatDong == HoatDong.Xem))
                throw new LoiNghiepVuException(400, $"Phải cấp quyền Xem cho {nhom.Key} trước các thao tác khác.");
        }
        return ketQua;
    }

    public async Task<(QuyenVaiTroDuAnResponse MaTran, string PhienBan)> CapNhatQuyenAsync(
        Guid id, CapNhatQuyenDuAnRequest yeuCau, string phienBan, CancellationToken huy)
    {
        if (string.IsNullOrWhiteSpace(phienBan))
            throw new LoiNghiepVuException(428, "Cần gửi If-Match với phiên bản quyền đang chỉnh sửa.");
        var moi = KiemTra(yeuCau);
        await using var giaoDich = await duLieu.Database.BeginTransactionAsync(huy);
        var map = await LayMapChucNangAsync(id, true, huy);
        var cuDto = await DocQuyenVaiTroAsync(id, map, huy);
        var truoc = TaoMaTran(id, cuDto);
        if (phienBan != truoc.PhienBan)
            throw new LoiNghiepVuException(412, "Quyền Dự án đã thay đổi. Hãy tải lại trước khi lưu.");

        var sau = TaoMaTran(id, moi);
        if (sau.PhienBan != truoc.PhienBan)
        {
            var idCacChucNang = map.Values.ToArray();
            var phamViCu = await duLieu.PhamViVaiTroQuyenDuAn
                .Where(p => p.VaiTroId == id && idCacChucNang.Contains(p.ChucNangId))
                .ToListAsync(huy);
            var quyenCu = await duLieu.VaiTro_Quyen
                .Where(q => q.VaiTroId == id && idCacChucNang.Contains(q.ChucNangId))
                .ToListAsync(huy);

            duLieu.PhamViVaiTroQuyenDuAn.RemoveRange(phamViCu);
            duLieu.VaiTro_Quyen.RemoveRange(quyenCu);
            await duLieu.SaveChangesAsync(huy);

            foreach (var item in sau.MaTran.Quyen)
            {
                var cnId = map[item.MaChucNang];
                duLieu.VaiTro_Quyen.Add(new VaiTro_Quyen
                {
                    VaiTroId = id, ChucNangId = cnId, HoatDong = item.HoatDong
                });
                duLieu.PhamViVaiTroQuyenDuAn.Add(new PhamViVaiTroQuyenDuAn
                {
                    VaiTroId = id, ChucNangId = cnId, HoatDong = item.HoatDong, PhamVi = item.PhamVi
                });
            }

            duLieu.NhatKyHoatDong.Add(new NhatKyHoatDong
            {
                TaiKhoanId = nguoiDung.TaiKhoanId,
                TenBang = nameof(VaiTro_Quyen),
                HanhDong = "CapNhatQuyenDuAnVaiTro",
                ThoiGian = DateTime.UtcNow,
                DuLieuCu = JsonSerializer.Serialize(truoc.MaTran),
                DuLieuMoi = JsonSerializer.Serialize(sau.MaTran)
            });

            // Lưu quyền trước rồi tạo snapshot mới và phát qua Outbox trong cùng transaction.
            await duLieu.SaveChangesAsync(huy);
            await dongBo.PhatSuKienThayDoiAsync("CapNhatQuyenDuAnVaiTro", huy);
            await duLieu.SaveChangesAsync(huy);
        }

        await giaoDich.CommitAsync(huy);
        return sau;
    }
}

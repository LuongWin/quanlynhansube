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

namespace HRM.Application.Services;

public sealed class QuanLyQuyenService(ApplicationDbContext duLieu, IPhanQuyenService phanQuyen,
    ICurrentUserService nguoiDung)
{
    private static readonly string[] MA_VAI_TRO =
        [HangSoVaiTro.ADMIN, HangSoVaiTro.DIRECTOR, HangSoVaiTro.MANAGER, HangSoVaiTro.USER];

    private IQueryable<MucTrinhDonResponse> TrinhDon() => duLieu.ChucNang.AsNoTracking()
        .Where(c => !c.DaXoa && c.MaChucNang == DanhMucChucNang.PHONG_BAN)
        .OrderBy(c => c.ThuTu)
        .Select(c => new MucTrinhDonResponse(c.Id, c.MaChucNang, c.TenChucNang,
            c.ChucNangChaId, c.DuongDan, c.BieuTuong, c.ThuTu));

    public async Task<QuyenCuaToiResponse> LayQuyenCuaToiAsync(CancellationToken huy)
    {
        var quyen = await phanQuyen.LayQuyenHienTaiAsync(huy);
        var phamVi = quyen.Contains(new(DanhMucChucNang.PHONG_BAN, HoatDong.XemNhanSu))
            ? await phanQuyen.LayPhamViNhanSuAsync(huy) : new PhamViNhanSuResponse(false, []);
        var trinhDon = await TrinhDon().ToListAsync(huy);
        return new(quyen, trinhDon.Where(c => quyen.Contains(new(c.MaChucNang, HoatDong.Xem))).ToArray(),
            await phanQuyen.LaQuanTriPhanQuyenAsync(huy), nguoiDung.TaiKhoanId!.Value, phamVi);
    }

    public async Task<DanhMucPhanQuyenResponse> LayDanhMucAsync(CancellationToken huy)
    {
        var vaiTro = await duLieu.VaiTro.AsNoTracking()
            .Where(v => !v.DaXoa && MA_VAI_TRO.Contains(v.MaVaiTro)).OrderByDescending(v => v.CapVaiTro)
            .Select(v => new VaiTroPhanQuyenResponse(v.Id, v.MaVaiTro, v.TenVaiTro)).ToListAsync(huy);
        var trinhDon = await TrinhDon().ToListAsync(huy);
        var hoatDong = DanhMucChucNang.HoatDongPhongBan.Select(h => new HoatDongResponse(h, h.ToString())).ToArray();
        return new(vaiTro, trinhDon.Select(c => new ChucNangPhanQuyenResponse(c, hoatDong)).ToArray());
    }

    private async Task<Guid> LayChucNangAsync(Guid id, bool khoaVaiTro, CancellationToken huy)
    {
        // Giữ khóa cập nhật trên cùng vai trò từ trước khi đọc ETag cho tới khi commit, kể cả khi chưa có quyền.
        var vaiTro = khoaVaiTro
            ? duLieu.VaiTro.FromSqlInterpolated($"SELECT * FROM [VaiTro] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {id}")
            : duLieu.VaiTro.AsQueryable();
        if (!await vaiTro.AnyAsync(v => v.Id == id && !v.DaXoa && MA_VAI_TRO.Contains(v.MaVaiTro), huy))
            throw new LoiNghiepVuException(404, "Không tìm thấy vai trò cần phân quyền.");

        var chucNang = await TrinhDon().SingleOrDefaultAsync(huy);
        return chucNang?.Id ?? throw new LoiNghiepVuException(409, "Chức năng Phòng ban chưa sẵn sàng.");
    }

    private IQueryable<VaiTro_Quyen> QuyenDaChuyen(Guid id, Guid chucNangId) =>
        duLieu.VaiTro_Quyen.Where(q => q.VaiTroId == id && q.ChucNangId == chucNangId);

    private static (QuyenVaiTroResponse MaTran, string PhienBan) TaoMaTran(Guid id, IEnumerable<HoatDong> danhSach)
    {
        var quyen = danhSach.Order().Select(h => new QuyenHieuLuc(DanhMucChucNang.PHONG_BAN, h)).ToArray();
        var maTran = new QuyenVaiTroResponse(id, quyen);
        var bam = SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(maTran));
        return (maTran, $"\"{Convert.ToHexString(bam)}\"");
    }

    public async Task<(QuyenVaiTroResponse MaTran, string PhienBan)> LayQuyenVaiTroAsync(Guid id, CancellationToken huy)
    {
        var chucNangId = await LayChucNangAsync(id, false, huy);
        var quyen = await QuyenDaChuyen(id, chucNangId).Select(q => q.HoatDong).ToListAsync(huy);
        return TaoMaTran(id, quyen);
    }

    private static HashSet<HoatDong> KiemTra(CapNhatQuyenRequest yeuCau)
    {
        if (yeuCau.Quyen is null)
            throw new LoiNghiepVuException(400, "Cần gửi danh sách quyền. Gửi danh sách rỗng để thu hồi toàn bộ.");
        var ketQua = new HashSet<HoatDong>();
        foreach (var quyen in yeuCau.Quyen)
        {
            if (quyen is null || !DanhMucChucNang.HoTro(quyen.MaChucNang, quyen.HoatDong))
                throw new LoiNghiepVuException(400, "Chức năng hoặc thao tác không hợp lệ.");
            if (!ketQua.Add(quyen.HoatDong))
                throw new LoiNghiepVuException(400, "Danh sách quyền bị trùng.");
        }
        if (ketQua.Count > 0 && !ketQua.Contains(HoatDong.Xem))
            throw new LoiNghiepVuException(400, "Phải cấp quyền Xem trước các thao tác khác.");
        return ketQua;
    }

    public async Task<(QuyenVaiTroResponse MaTran, string PhienBan)> CapNhatQuyenAsync(
        Guid id, CapNhatQuyenRequest yeuCau, string phienBan, CancellationToken huy)
    {
        if (string.IsNullOrWhiteSpace(phienBan))
            throw new LoiNghiepVuException(428, "Cần gửi If-Match với phiên bản quyền đang chỉnh sửa.");
        var moi = KiemTra(yeuCau);
        await using var giaoDich = await duLieu.Database.BeginTransactionAsync(huy);
        var chucNangId = await LayChucNangAsync(id, true, huy);
        var cu = await QuyenDaChuyen(id, chucNangId).ToListAsync(huy);
        var truoc = TaoMaTran(id, cu.Select(q => q.HoatDong));
        if (phienBan != truoc.PhienBan)
            throw new LoiNghiepVuException(412, "Quyền đã thay đổi. Hãy tải lại trước khi lưu.");

        var sau = TaoMaTran(id, moi);
        if (sau.PhienBan != truoc.PhienBan)
        {
            duLieu.VaiTro_Quyen.RemoveRange(cu.Where(q => !moi.Contains(q.HoatDong)));
            foreach (var hoatDong in moi.Except(cu.Select(q => q.HoatDong)))
                duLieu.VaiTro_Quyen.Add(new VaiTro_Quyen
                {
                    VaiTroId = id, ChucNangId = chucNangId, HoatDong = hoatDong
                });

            duLieu.NhatKyHoatDong.Add(new NhatKyHoatDong
            {
                TaiKhoanId = nguoiDung.TaiKhoanId, TenBang = nameof(VaiTro_Quyen),
                HanhDong = "CapNhatQuyenVaiTro", ThoiGian = DateTime.UtcNow,
                DuLieuCu = JsonSerializer.Serialize(truoc.MaTran),
                DuLieuMoi = JsonSerializer.Serialize(sau.MaTran)
            });
            await duLieu.SaveChangesAsync(huy);
        }
        await giaoDich.CommitAsync(huy);
        return sau;
    }
}

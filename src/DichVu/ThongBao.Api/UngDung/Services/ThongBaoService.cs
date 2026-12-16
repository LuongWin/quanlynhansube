using ThongBao.Api.UngDung.Interfaces;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MassTransit;
using ThongBao.Api.Mien;

namespace ThongBao.Api.UngDung;

public sealed partial class ThongBaoService(
    IThongBaoRepository khoThongBao,
    IDonViCongViec donViCongViec,
    INguoiNhanClient nguoiNhan,
    IPublishEndpoint phatSuKien,
    IHttpContextAccessor nguCanh,
    BoNhoDem.DungChung.CacheSoLieu cache) : IThongBaoService
{
    private Guid NhanVienId =>
        Guid.TryParse(nguCanh.HttpContext!.User.FindFirstValue("NhanVienId"), out var id) &&
            id != Guid.Empty
        ? id
        : throw new LoiNghiepVuException(403, "Tài khoản chưa có hồ sơ nhân viên.");

    // Gửi một tin và toàn bộ hộp thư cùng outbox trong một transaction; retry không nhân đôi.
    public async Task<object> GuiAsync(GuiThongBaoRequest yeuCau, CancellationToken huy)
    {
        if (string.IsNullOrWhiteSpace(yeuCau.TieuDe) ||
            string.IsNullOrWhiteSpace(yeuCau.NoiDung) ||
            yeuCau.DoiTuongIds.Contains(Guid.Empty) ||
            yeuCau.DoiTuongIds.Distinct().Count() != yeuCau.DoiTuongIds.Length ||
            (yeuCau.LoaiDoiTuong == 1 ? yeuCau.DoiTuongIds.Length != 0 : yeuCau.DoiTuongIds.Length == 0))
            throw new LoiNghiepVuException(400, "Tiêu đề, nội dung hoặc đối tượng nhận không hợp lệ.");
        var nhanVienId = NhanVienId;
        var khoa = nguCanh.HttpContext!.Request.Headers["Idempotency-Key"].FirstOrDefault();
        if (khoa != null && (khoa.Length > 128 || string.IsNullOrWhiteSpace(khoa)))
            throw new LoiNghiepVuException(400, "Khóa retry phải có từ 1 đến 128 ký tự.");
        var bam = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
        {
            TieuDe = yeuCau.TieuDe.Trim(),
            NoiDung = yeuCau.NoiDung.Trim(),
            yeuCau.LoaiDoiTuong,
            Ids = yeuCau.DoiTuongIds.Order().ToArray()
        }))));
        if (khoa != null)
        {
            var cu = await khoThongBao.LayTheoYeuCauAsync(nhanVienId, khoa, huy);
            if (cu != null)
                return KiemTraRetry(cu, bam);
        }

        var phanGiai = await nguoiNhan.PhanGiaiAsync(yeuCau.LoaiDoiTuong, yeuCau.DoiTuongIds, huy);
        if (phanGiai.NguoiGuiId != nhanVienId ||
            phanGiai.NguoiNhanIds.Length is < 1 or > 10000 ||
            phanGiai.NguoiNhanIds.Contains(Guid.Empty))
            throw new LoiNghiepVuException(422, "Chưa xác định được danh sách người nhận hợp lệ.");
        // Loại người gửi khỏi danh sách hộp thư khi gửi tin thủ công.
        var danhSachNguoiNhan = phanGiai.NguoiNhanIds.Where(id => id != nhanVienId).Distinct().ToArray();
        if (danhSachNguoiNhan.Length == 0)
            throw new LoiNghiepVuException(422, "Không có người nhận nào khác ngoài người gửi.");
        var tin = new Mien.ThongBao
        {
            NguoiGuiId = nhanVienId,
            TenNguoiGui = phanGiai.TenNguoiGui,
            TieuDe = yeuCau.TieuDe.Trim(),
            NoiDung = yeuCau.NoiDung.Trim(),
            MaYeuCau = khoa,
            DauVanTay = bam,
            LoaiThongBao = yeuCau.LoaiDoiTuong == 3 ? 3 : yeuCau.LoaiDoiTuong == 2 ? 2 : 1,
            DuAnId = yeuCau.LoaiDoiTuong == 3 && yeuCau.DoiTuongIds.Length == 1 ? yeuCau.DoiTuongIds[0] : null,
            PhongBanId = yeuCau.LoaiDoiTuong == 2 && yeuCau.DoiTuongIds.Length == 1 ? yeuCau.DoiTuongIds[0] : null
        };
        foreach (var id in danhSachNguoiNhan)
            tin.NguoiNhan.Add(new() { NhanVienId = id });
        foreach (var id in yeuCau.DoiTuongIds)
            tin.PhamVi.Add(new()
            {
                LoaiDoiTuong = yeuCau.LoaiDoiTuong,
                DoiTuongId = id
            });
        khoThongBao.Them(tin);
        await phatSuKien.Publish(new ThongBaoDaLuuEvent(tin.Id), huy);
        try
        {
            await donViCongViec.LuuAsync(huy);
        }
        catch (LoiTrungDuLieuException) when (khoa != null)
        {
            donViCongViec.XoaTheoDoi();
            var cu = await khoThongBao.LayTheoYeuCauAsync(nhanVienId, khoa, huy);
            if (cu == null)
                throw;
            return KiemTraRetry(cu, bam);
        }

        await cache.VoHieuNhieuAsync(danhSachNguoiNhan.Select(id => "ThongBao:chua-doc:" + id.ToString("N")),
            CancellationToken.None);
        return ChuyenKetQua(tin);
    }

    public async Task<object> LayCuaToiAsync(int trang, int soLuong, CancellationToken huy)
    {
        var id = NhanVienId;
        KiemTraPhanTrang(trang, soLuong);
        var (tin, tong) = await khoThongBao.LayHopThuAsync(id, trang, soLuong, huy);
        return PhanTrang(tin.Select(n => ChuyenTin(n.ThongBao, n)).ToArray(), tong, trang, soLuong);
    }

    public async Task<object> LayTheoBoLocAsync(
        Guid? duAnId,
        Guid? phongBanId,
        int trang,
        int soLuong,
        CancellationToken huy)
    {
        if (duAnId.HasValue && phongBanId.HasValue)
            throw new LoiNghiepVuException(400, "Chỉ lọc theo dự án hoặc phòng ban.");
        var id = NhanVienId;
        KiemTraPhanTrang(trang, soLuong);
        var (tin, tong) = await khoThongBao.LayTheoBoLocAsync(id, duAnId, phongBanId, trang, soLuong, huy);
        return PhanTrang(tin.Select(t => ChuyenTin(t, t.NguoiNhan.SingleOrDefault())).ToArray(), tong, trang, soLuong);
    }

    public async Task<object> LayLichSuAsync(int trang, int soLuong, CancellationToken huy)
    {
        var id = NhanVienId;
        KiemTraPhanTrang(trang, soLuong);
        var (tin, tong) = await khoThongBao.LayLichSuGuiAsync(id, trang, soLuong, huy);
        return PhanTrang(tin, tong, trang, soLuong);
    }

    public Task<int> DemChuaDocAsync(CancellationToken huy)
    {
        var id = NhanVienId;
        return cache.LayAsync("ThongBao:chua-doc:" + id.ToString("N"), "so-luong",
            () => khoThongBao.DemChuaDocAsync(id, huy), huy);
    }

    public async Task DanhDauAsync(Guid id, CancellationToken huy)
    {
        var nhanVienId = NhanVienId;
        if (!await khoThongBao.CoHopThuAsync(id, nhanVienId, huy))
            throw new LoiNghiepVuException(404, "Không tìm thấy thông báo trong hộp thư của bạn.");
        await khoThongBao.DanhDauAsync(id, nhanVienId, DateTime.UtcNow, huy);
        await cache.VoHieuAsync("ThongBao:chua-doc:" + nhanVienId.ToString("N"), CancellationToken.None);
    }

    public async Task<int> DanhDauTatCaAsync(CancellationToken huy)
    {
        var id = NhanVienId;
        var soDong = await khoThongBao.DanhDauAsync(null, id, DateTime.UtcNow, huy);
        await cache.VoHieuAsync("ThongBao:chua-doc:" + id.ToString("N"), CancellationToken.None);
        return soDong;
    }

    private static object KiemTraRetry(Mien.ThongBao tin, string bam)
    {
        if (tin.DauVanTay != bam)
            throw new LoiNghiepVuException(409, "Khóa retry đã dùng cho nội dung khác.");
        return ChuyenKetQua(tin);
    }

    private static object ChuyenKetQua(Mien.ThongBao tin) => new
    {
        tin.Id,
        SoNguoiNhan = tin.NguoiNhan.Count,
        Message = "Đã lưu thông báo."
    };

    private static object ChuyenTin(Mien.ThongBao t, ThongBaoNguoiNhan? n) => new
    {
        Id = n?.Id ?? t.Id,
        ThongBaoId = t.Id,
        t.TieuDe,
        t.NoiDung,
        NgayTao = DateTime.SpecifyKind(t.NgayTao, DateTimeKind.Utc),
        DaDoc = n?.DaDoc ?? true,
        NgayDoc = n?.NgayDoc is DateTime ngayDoc ? DateTime.SpecifyKind(ngayDoc, DateTimeKind.Utc) : (DateTime?)null,
        t.TenNguoiGui,
        t.LoaiThongBao,
        t.DuAnId,
        t.PhongBanId,
        t.TaiNguyenId,
        t.Nguon
    };

    private static object PhanTrang(
        object danhSach,
        int tong,
        int trang,
        int soLuong) => new
        {
            DanhSach = danhSach,
            TongSoDong = tong,
            TrangHienTai = trang,
            SoDongTrenTrang = soLuong,
            TongSoTrang = (int)Math.Ceiling((double)tong / soLuong)
        };

    private static void KiemTraPhanTrang(int trang, int soLuong)
    {
        if (trang < 1 || trang > 10000 || soLuong is < 1 or > 100)
            throw new LoiNghiepVuException(400, "Phân trang không hợp lệ.");
    }
}

using NghiPhep.Api.UngDung.Interfaces;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MassTransit;
using NghiPhep.Api.Mien;
using NhanSuMoi.HopDong;

namespace NghiPhep.Api.UngDung;

public sealed partial class DonTuService(
    IDonTuRepository khoDonTu,
    IDonViCongViec donViCongViec,
    INhanSuClient nhanSu,
    IPublishEndpoint phatSuKien) : IDonTuService
{
    public async Task<DonTuResponse> TaoAsync(
        Guid nhanVienId,
        TaoDonTuRequest yeuCau,
        string? maYeuCau,
        CancellationToken huy)
    {
        if (!Enum.IsDefined(yeuCau.LoaiDon) ||
            yeuCau.TuNgay == default ||
            yeuCau.DenNgay == default ||
            yeuCau.DenNgay.Date < yeuCau.TuNgay.Date ||
            string.IsNullOrWhiteSpace(yeuCau.LyDo))
            throw new LoiNghiepVuException(400, "Loại đơn, khoảng ngày hoặc lý do không hợp lệ.");
        if ((yeuCau.DenNgay.Date - yeuCau.TuNgay.Date).TotalDays + 1 > 365)
            throw new LoiNghiepVuException(400, "Khoảng ngày nghỉ phép không được vượt quá 365 ngày.");
        if (maYeuCau != null && (maYeuCau.Length > 128 || string.IsNullOrWhiteSpace(maYeuCau)))
            throw new LoiNghiepVuException(400, "Idempotency-Key phải có từ 1 đến 128 ký tự.");
        var dauVanTay = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
        {
            yeuCau.LoaiDon,
            TuNgay = yeuCau.TuNgay.Date,
            DenNgay = yeuCau.DenNgay.Date,
            LyDo = yeuCau.LyDo.Trim()
        }))));
        if (maYeuCau != null)
        {
            var daCo = await khoDonTu.LayTheoYeuCauAsync(nhanVienId, maYeuCau, huy);
            if (daCo != null)
                return KiemTraRetry(daCo, dauVanTay);
        }

        var nguoiNop = await nhanSu.LayNguoiNopAsync(huy);
        if (nguoiNop.NhanVienId != nhanVienId || nguoiNop.NguoiDuyetId == nhanVienId)
            throw new LoiNghiepVuException(422, "Danh tính hoặc người duyệt không hợp lệ.");
        if (await khoDonTu.CoDonTrungKhoangNgayAsync(nhanVienId, yeuCau.TuNgay.Date, yeuCau.DenNgay.Date, huy))
            throw new LoiNghiepVuException(409, "Bạn đã có đơn nghỉ phép trùng khoảng ngày này.");
        var don = new DonTu
        {
            NhanVienId = nhanVienId,
            NguoiDuyetId = nguoiNop.NguoiDuyetId,
            TenNhanVien = nguoiNop.HoTen,
            MaNhanVien = nguoiNop.MaNhanVien,
            TenPhongBan = nguoiNop.TenPhongBan,
            TenChucVu = nguoiNop.TenChucVu,
            LaQuanLy = nguoiNop.LaQuanLy,
            TenNguoiDuyet = nguoiNop.TenNguoiDuyet,
            LoaiDon = yeuCau.LoaiDon,
            TuNgay = yeuCau.TuNgay.Date,
            DenNgay = yeuCau.DenNgay.Date,
            LyDo = yeuCau.LyDo.Trim(),
            MaYeuCau = maYeuCau,
            DauVanTay = dauVanTay
        };
        khoDonTu.Them(don);
        await GhiNhanAsync(don, nhanVienId, "Tao", null, huy);
        try
        {
            await donViCongViec.LuuAsync(huy);
        }
        catch (LoiTrungDuLieuException) when (maYeuCau != null)
        {
            donViCongViec.XoaTheoDoi();
            var daCo = await khoDonTu.LayTheoYeuCauAsync(nhanVienId, maYeuCau, huy);
            if (daCo == null)
                throw;
            return KiemTraRetry(daCo, dauVanTay);
        }

        return ChuyenResponse(don);
    }

    public async Task<DonTuResponse> LayChiTietAsync(
        Guid id,
        Guid nhanVienId,
        bool laQuanTri,
        CancellationToken huy)
    {
        var don = await LayDonAsync(id, huy);
        if (!laQuanTri && don.NhanVienId != nhanVienId && don.NguoiDuyetId != nhanVienId)
            throw new LoiNghiepVuException(403, "Bạn không có quyền xem đơn nghỉ phép này.");
        return ChuyenResponse(don);
    }

    public async Task<object> LayCuaToiAsync(
        Guid nhanVienId,
        TrangThaiDon? trangThai,
        int trang,
        int soLuong,
        CancellationToken huy) =>
        await LayDanhSachAsync(nhanVienId, false, false, trangThai, trang, soLuong, huy);

    // Chỉ liệt kê đơn thuộc trách nhiệm duyệt (mặc định đang chờ); admin/giám đốc có phạm vi công ty.
    public async Task<object> LayChoDuyetAsync(
        Guid nhanVienId,
        bool laQuanTri,
        TrangThaiDon? trangThai,
        int trang,
        int soLuong,
        CancellationToken huy) =>
        await LayDanhSachAsync(nhanVienId, true, laQuanTri, trangThai, trang, soLuong, huy);

    // Phê duyệt/từ chối đơn đang chờ, ngăn tự duyệt và ghi đè quyết định đồng thời.
    public async Task<DonTuResponse> DuyetAsync(
        Guid id,
        Guid nguoiDuyetId,
        bool laQuanTri,
        DuyetDonTuRequest yeuCau,
        string? phienBan,
        CancellationToken huy)
    {
        var don = await LayDonAsync(id, huy);
        if (don.NhanVienId == nguoiDuyetId || (!laQuanTri && don.NguoiDuyetId != nguoiDuyetId))
            throw new LoiNghiepVuException(403, "Bạn không có quyền duyệt đơn này.");
        if (yeuCau.TrangThai is not (TrangThaiDon.DaDuyet or TrangThaiDon.TuChoi))
            throw new LoiNghiepVuException(400, "Quyết định chỉ được là Duyệt hoặc Từ chối.");
        if (yeuCau.TrangThai == TrangThaiDon.TuChoi && string.IsNullOrWhiteSpace(yeuCau.GhiChu))
            throw new LoiNghiepVuException(400, "Vui lòng nhập lý do khi từ chối đơn.");
        KiemTraPhienBan(don, phienBan);
        if (don.TrangThaiDon != TrangThaiDon.ChoXetDuyet)
            throw new LoiNghiepVuException(409, "Đơn đã được xử lý hoặc hủy.");
        don.NguoiDuyetId = nguoiDuyetId;
        don.TrangThaiDon = yeuCau.TrangThai;
        don.NgayDuyet = DateTime.UtcNow;
        don.GhiChuCuaNguoiDuyet = yeuCau.GhiChu?.Trim();
        await GhiNhanAsync(don, nguoiDuyetId, yeuCau.TrangThai == TrangThaiDon.DaDuyet ? "Duyet" : "TuChoi", yeuCau.GhiChu, huy);
        await donViCongViec.LuuAsync(huy);
        return ChuyenResponse(don);
    }

    public async Task HuyAsync(
        Guid id,
        Guid nhanVienId,
        string? phienBan,
        CancellationToken huy)
    {
        var don = await LayDonAsync(id, huy);
        if (don.NhanVienId != nhanVienId)
            throw new LoiNghiepVuException(403, "Chỉ người nộp được hủy đơn.");
        KiemTraPhienBan(don, phienBan);
        if (don.TrangThaiDon != TrangThaiDon.ChoXetDuyet)
            throw new LoiNghiepVuException(409, "Chỉ hủy được đơn đang chờ.");
        don.TrangThaiDon = TrangThaiDon.DaHuy;
        await GhiNhanAsync(don, nhanVienId, "Huy", null, huy);
        await donViCongViec.LuuAsync(huy);
    }

    public async Task<LichSuDonTuResponse[]> LayLichSuAsync(
        Guid id,
        Guid nhanVienId,
        bool laQuanTri,
        CancellationToken huy)
    {
        var don = await LayDonAsync(id, huy);
        if (!laQuanTri && don.NhanVienId != nhanVienId && don.NguoiDuyetId != nhanVienId)
            throw new LoiNghiepVuException(403, "Bạn không có quyền xem lịch sử đơn này.");
        return (await khoDonTu.LayLichSuAsync(id, huy))
            .Select(l => new LichSuDonTuResponse(
                l.Id,
                l.DonTuId,
                l.NguoiThucHienId,
                l.NguoiThucHienId == don.NhanVienId
                    ? don.TenNhanVien
                    : l.NguoiThucHienId == don.NguoiDuyetId && !string.IsNullOrWhiteSpace(don.TenNguoiDuyet)
                        ? don.TenNguoiDuyet
                        : "Quản trị viên",
                l.HanhDong,
                l.TrangThai.ToString(),
                l.GhiChu,
                l.ThoiDiem))
            .ToArray();
    }

    // Thêm lịch sử và enqueue outbox, không gọi trực tiếp broker trong transaction.
    private async Task GhiNhanAsync(
        DonTu don,
        Guid nguoiThucHienId,
        string hanhDong,
        string? ghiChu,
        CancellationToken huy)
    {
        khoDonTu.ThemLichSu(new LichSuDonTu
        {
            DonTuId = don.Id,
            NguoiThucHienId = nguoiThucHienId,
            HanhDong = hanhDong,
            TrangThai = don.TrangThaiDon,
            GhiChu = ghiChu?.Trim()
        });
        var suKien = new DonTuThayDoiEvent(
            Guid.NewGuid(),
            1,
            DateTime.UtcNow,
            don.Id,
            hanhDong,
            don.NhanVienId,
            don.NguoiDuyetId,
            nguoiThucHienId,
            hanhDong == "Huy"
                ? new[] { don.NguoiDuyetId, don.NhanVienId }.Distinct().ToArray()
                : [hanhDong == "Tao" ? don.NguoiDuyetId : don.NhanVienId],
            don.TrangThaiDon.ToString(),
            don.MaYeuCau ?? don.Id.ToString());
        khoDonTu.ThemTienTrinh(new()
        {
            MaSuKien = suKien.MaSuKien,
            DonTuId = don.Id,
            HanhDong = hanhDong,
            NgayTao = suKien.ThoiDiemPhatSinh,
            LanGuiCuoi = suKien.ThoiDiemPhatSinh,
            NoiDungSuKien = JsonSerializer.Serialize(suKien)
        });
        await phatSuKien.Publish(suKien, huy);
    }

    private async Task<object> LayDanhSachAsync(
        Guid nhanVienId,
        bool choDuyet,
        bool laQuanTri,
        TrangThaiDon? trangThai,
        int trang,
        int soLuong,
        CancellationToken huy)
    {
        if (trang < 1 || trang > 100000 || soLuong < 1 || soLuong > 100)
            throw new LoiNghiepVuException(400, "Phân trang không hợp lệ (1–100 dòng).");
        var (danhSach, tong) = await khoDonTu.LayDanhSachAsync(nhanVienId, choDuyet, laQuanTri, trangThai, trang, soLuong, huy);
        return new
        {
            danhSach = danhSach.Select(ChuyenResponse),
            trangHienTai = trang,
            soDongTrenTrang = soLuong,
            tongSoDong = tong
        };
    }

    private async Task<DonTu> LayDonAsync(Guid id, CancellationToken huy) =>
        await khoDonTu.LayAsync(id, huy) ?? throw new LoiNghiepVuException(404, "Không tìm thấy đơn.");

    private static void KiemTraPhienBan(DonTu don, string? phienBan)
    {
        if (phienBan != null && phienBan.Trim('"') != Convert.ToBase64String(don.PhienBan))
            throw new LoiNghiepVuException(409, "Đơn đã thay đổi. Hãy tải lại trước khi xử lý.");
    }

    private static DonTuResponse KiemTraRetry(DonTu don, string dauVanTay) =>
        don.DauVanTay == dauVanTay
            ? ChuyenResponse(don)
            : throw new LoiNghiepVuException(409, "Idempotency-Key đã dùng cho nội dung khác.");

    private static DonTuResponse ChuyenResponse(DonTu d) => new(
            d.Id,
            d.NhanVienId,
            d.TenNhanVien,
            d.MaNhanVien,
            d.TenPhongBan,
            d.TenChucVu,
            d.LaQuanLy,
            d.NguoiDuyetId,
            d.TenNguoiDuyet,
            d.LoaiDon.ToString(),
            d.TuNgay,
            d.DenNgay,
            (d.DenNgay - d.TuNgay).TotalDays + 1,
            d.LyDo,
            d.TrangThaiDon.ToString(),
            d.NgayDuyet,
            d.GhiChuCuaNguoiDuyet,
            d.NgayTao,
            Convert.ToBase64String(d.PhienBan));
}

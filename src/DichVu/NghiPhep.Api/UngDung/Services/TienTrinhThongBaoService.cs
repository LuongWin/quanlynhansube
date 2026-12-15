using NghiPhep.Api.UngDung.Interfaces;
using System.Text.Json;
using MassTransit;
using NghiPhep.Api.Mien;
using NhanSuMoi.HopDong;

namespace NghiPhep.Api.UngDung;

public sealed class TienTrinhThongBaoService(
    IDonTuRepository khoDonTu,
    IDonViCongViec donViCongViec,
    IPublishEndpoint phatSuKien) : ITienTrinhThongBaoService
{
    public async Task<TienTrinhThongBaoResponse[]> LayAsync(
        Guid donTuId,
        Guid nhanVienId,
        bool laQuanTri,
        CancellationToken huy)
    {
        await KiemTraQuyenAsync(donTuId, nhanVienId, laQuanTri, huy);
        var ds = await khoDonTu.LayTienTrinhAsync(donTuId, huy);
        return ds.Select(ChuyenResponse).ToArray();
    }

    // Phát lại cùng mã và snapshot qua outbox; kết quả chưa xác nhận luôn giữ PENDING.
    public async Task<TienTrinhThongBaoResponse> ThuLaiAsync(
        Guid donTuId,
        Guid maSuKien,
        Guid nhanVienId,
        bool laQuanTri,
        CancellationToken huy)
    {
        await KiemTraQuyenAsync(donTuId, nhanVienId, laQuanTri, huy);
        var t = await khoDonTu.LayBuocAsync(maSuKien, donTuId, huy)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy tiến trình thông báo của đơn.");
        if (t.TrangThai == "COMPLETED")
            return ChuyenResponse(t);
        if (DateTime.UtcNow - t.LanGuiCuoi < TimeSpan.FromSeconds(5))
            throw new LoiNghiepVuException(409, "Thông báo đang được xử lý. Đợi ít nhất 5 giây rồi kiểm tra hoặc thử lại.");
        var suKien = JsonSerializer.Deserialize<DonTuThayDoiEvent>(t.NoiDungSuKien)
            ?? throw new InvalidOperationException("Thiếu snapshot sự kiện đơn từ.");
        t.LanGuiCuoi = DateTime.UtcNow;
        t.SoLanGui++;
        await phatSuKien.Publish(suKien, huy);
        await donViCongViec.LuuAsync(huy);
        return ChuyenResponse(t);
    }

    private async Task KiemTraQuyenAsync(
        Guid donTuId,
        Guid nhanVienId,
        bool laQuanTri,
        CancellationToken huy)
    {
        var don = await khoDonTu.LayAsync(donTuId, huy) ?? throw new LoiNghiepVuException(404, "Không tìm thấy đơn.");
        if (!laQuanTri && don.NhanVienId != nhanVienId && don.NguoiDuyetId != nhanVienId)
            throw new LoiNghiepVuException(403, "Bạn không có quyền xem hoặc thử lại thông báo của đơn này.");
    }

    private static TienTrinhThongBaoResponse ChuyenResponse(TienTrinhThongBaoDonTu t) => new(
            t.MaSuKien,
            t.DonTuId,
            t.HanhDong,
            t.TrangThai,
            t.SoLanGui,
            DateTime.SpecifyKind(t.NgayTao, DateTimeKind.Utc),
            DateTime.SpecifyKind(t.LanGuiCuoi, DateTimeKind.Utc),
            t.ThongBaoId,
            t.NgayHoanTat.HasValue ? DateTime.SpecifyKind(t.NgayHoanTat.Value, DateTimeKind.Utc) : null);
}

public sealed record TienTrinhThongBaoResponse(
    Guid MaSuKien,
    Guid DonTuId,
    string HanhDong,
    string TrangThai,
    int SoLanGui,
    DateTime NgayTao,
    DateTime LanGuiCuoi,
    Guid? ThongBaoId,
    DateTime? NgayHoanTat);

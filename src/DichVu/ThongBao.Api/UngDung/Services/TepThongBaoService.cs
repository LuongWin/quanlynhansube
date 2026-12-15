using TepTin.DungChung;

namespace ThongBao.Api.UngDung;

public sealed partial class ThongBaoService
{
    public async Task<QuyenTepDinhKemResponse> KiemTraQuyenTepAsync(Guid id, bool canGhi, CancellationToken huy)
    {
        var nhanVienId = NhanVienId;
        var tin = await khoThongBao.LayDeKiemTraQuyenTepAsync(id, huy)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy thông báo.");
        var laNguoiGui = tin.NguoiGuiId == nhanVienId;
        if (!laNguoiGui && !await khoThongBao.CoNguoiNhanThongBaoAsync(id, nhanVienId, huy))
            throw new LoiNghiepVuException(403, "Bạn không có quyền xem tệp của thông báo này.");
        var duocSua = laNguoiGui && tin.Nguon == "ThuCong";
        if (canGhi && !duocSua)
            throw new LoiNghiepVuException(403, "Chỉ người gửi được thay đổi tệp của thông báo thủ công.");
        return new(duocSua, duocSua);
    }
}

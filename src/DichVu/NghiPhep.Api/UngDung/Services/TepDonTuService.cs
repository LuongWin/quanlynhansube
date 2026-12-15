using NghiPhep.Api.Mien;
using TepTin.DungChung;

namespace NghiPhep.Api.UngDung;

public sealed partial class DonTuService
{
    public async Task<QuyenTepDinhKemResponse> KiemTraQuyenTepAsync(
        Guid id, Guid nhanVienId, bool laQuanTri, bool canGhi, CancellationToken huy)
    {
        var don = await khoDonTu.LayDeKiemTraQuyenTepAsync(id, huy)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy đơn.");
        var laNguoiNop = don.NhanVienId == nhanVienId;
        if (!laQuanTri && !laNguoiNop && don.NguoiDuyetId != nhanVienId)
            throw new LoiNghiepVuException(403, "Bạn không có quyền xem tệp của đơn này.");
        if (canGhi && !laNguoiNop)
            throw new LoiNghiepVuException(403, "Chỉ người nộp được thay đổi tệp của đơn.");
        var dangCho = don.TrangThaiDon == TrangThaiDon.ChoXetDuyet;
        if (canGhi && !dangCho)
            throw new LoiNghiepVuException(409, "Đơn đã được xử lý hoặc hủy, không thể thay đổi tệp.");
        return new(laNguoiNop && dangCho, laNguoiNop && dangCho);
    }
}

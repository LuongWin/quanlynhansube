using DuAn.Api.Mien;

namespace DuAn.Api.UngDung;

public sealed partial class DuAnService
{
    public async Task<bool> KiemTraQuyenTepViecAsync(Guid id, bool canGhi, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var (viec, duAn, laViewer) = await LayViecVaKiemTraDocAsync(id, bo, huy);
        if (laViewer && !canGhi)
            throw new LoiNghiepVuException(403, "Người xem dự án công khai không được tải tệp báo cáo chi tiết.");
        var quanLy = CoQuyenQuanLyTrenViec(bo, viec, duAn, MaHoatDongDuAn.DuyetDong);
        if (canGhi)
        {
            if (!quanLy && viec.NguoiNhanViecId != bo.NhanVienId)
                throw new LoiNghiepVuException(403, "Chỉ người thực hiện hoặc quản lý được thay đổi tệp công việc.");
            if (duAn != null) KiemTraDuAnDangMo(duAn);
            if (viec.TrangThaiViec == TrangThaiViec.DaDong)
                throw new LoiNghiepVuException(409, "Công việc đã đóng, không thể thay đổi tệp đính kèm.");
        }
        return quanLy;
    }
}

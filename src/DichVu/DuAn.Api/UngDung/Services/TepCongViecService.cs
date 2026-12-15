using DuAn.Api.Mien;
using TepTin.DungChung;

namespace DuAn.Api.UngDung;

public sealed partial class DuAnService
{
    public async Task<QuyenTepDinhKemResponse> KiemTraQuyenTepDuAnAsync(Guid id, bool canGhi, CancellationToken huy)
    {
        var bo = await kiemQuyen.LayBoQuyenAsync(huy);
        var duAn = await khoDuAn.LayAsync(id, huy)
            ?? throw new LoiNghiepVuException(404, "Dự án không tồn tại.");
        if (!BoKiemQuyenDuAn.CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.Xem))
            throw new LoiNghiepVuException(403, "Bạn không có quyền xem tệp đính kèm của dự án này.");

        var duAnDangMo = duAn.TrangThaiDuAn is not (TrangThaiDuAn.HoanThanh or TrangThaiDuAn.Huy);
        var coQuyenSua = duAnDangMo && BoKiemQuyenDuAn.CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.Sua);
        if (canGhi)
        {
            if (!BoKiemQuyenDuAn.CoQuyenTrenDuAn(bo, duAn, MaChucNangDuAn.DU_AN, MaHoatDongDuAn.Sua))
                throw new LoiNghiepVuException(403, "Bạn không có quyền thay đổi tệp đính kèm của dự án này.");
            KiemTraDuAnDangMo(duAn);
        }
        return new QuyenTepDinhKemResponse(coQuyenSua, coQuyenSua);
    }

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

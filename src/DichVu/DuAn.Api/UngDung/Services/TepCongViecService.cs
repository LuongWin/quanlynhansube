using DuAn.Api.Mien;

namespace DuAn.Api.UngDung;

public sealed partial class DuAnService
{
    public async Task<bool> KiemTraQuyenTepViecAsync(Guid id, bool canGhi, CancellationToken huy)
    {
        var viec = await LayGiaoViecAsync(id, huy);
        var quanLy = CoQuyenQuanLy(viec.DuAn);
        if (canGhi)
        {
            if (!quanLy && viec.NguoiNhanViecId != NhanVienId)
                throw new LoiNghiepVuException(403, "Chỉ người thực hiện hoặc quản lý dự án được thay đổi tệp công việc.");
            KiemTraDuAnDangMo(viec.DuAn);
            if (viec.TrangThaiViec == TrangThaiViec.DaDong)
                throw new LoiNghiepVuException(409, "Công việc đã đóng, không thể thay đổi tệp đính kèm.");
        }
        return quanLy;
    }
}

using MassTransit;
using Microsoft.EntityFrameworkCore;
using ThongBao.Api.Mien;
using ThongBao.Api.UngDung;
using NhanSuMoi.HopDong;
namespace ThongBao.Api.TiepNhan;

/// <summary>Lưu inbox và dấu nhận sự kiện trước khi phát tín hiệu hiển thị qua outbox.</summary>
public sealed class LuuThongBaoSuKien(DuLieuDichVu duLieu, IPublishEndpoint phatSuKien)
{
    /// <summary>Chống nhận trùng bằng MaSuKien nghiệp vụ, kể cả khi broker gán MessageId mới.</summary>
    public async Task<Guid> LuuAsync(Guid maSuKien, int phienBan, DateTime thoiDiem, string nguon, Guid taiNguyenId,
        Guid? duAnId, Guid[] nguoiNhanIds, string tieuDe, string noiDung, CancellationToken huy)
    {
        if (phienBan != 1 || maSuKien == Guid.Empty || taiNguyenId == Guid.Empty || nguoiNhanIds == null ||
            nguoiNhanIds.Length is < 1 or > 10000 || nguoiNhanIds.Contains(Guid.Empty) || thoiDiem == default)
            throw new ArgumentException("Hợp đồng sự kiện không hợp lệ hoặc chưa được hỗ trợ.");
        var daCo = await duLieu.SuKienDaXuLy.SingleOrDefaultAsync(s => s.MaSuKien == maSuKien, huy);
        if (daCo != null)
        {
            var tinCu = await duLieu.ThongBao.SingleAsync(t => t.Id == daCo.ThongBaoId, huy);
            if (daCo.Nguon != nguon || tinCu.TaiNguyenId != taiNguyenId)
                throw new ArgumentException("Mã sự kiện đã được dùng cho tài nguyên khác.");
            return daCo.ThongBaoId;
        }
        var tin = new Mien.ThongBao { TieuDe = tieuDe, NoiDung = noiDung, Nguon = nguon,
            DuAnId = duAnId, TaiNguyenId = taiNguyenId, LoaiThongBao = duAnId.HasValue ? 3 : nguon == "NghiPhep" ? 4 : 1,
            NgayTao = thoiDiem };
        foreach (var id in nguoiNhanIds.Distinct()) tin.NguoiNhan.Add(new() { NhanVienId = id });
        duLieu.ThongBao.Add(tin);
        duLieu.SuKienDaXuLy.Add(new() { MaSuKien = maSuKien, ThongBaoId = tin.Id, Nguon = nguon });
        await phatSuKien.Publish(new ThongBaoDaLuuEvent(tin.Id), huy);
        await duLieu.SaveChangesAsync(huy);
        return tin.Id;
    }
}

/// <summary>Chuyển sự kiện đơn từ thành hộp thư, không gọi lại Nhân sự/Nghỉ phép khi tiêu thụ.</summary>
public sealed class DonTuConsumer(LuuThongBaoSuKien luu, DuLieuDichVu duLieu, IPublishEndpoint phatSuKien) : IConsumer<DonTuThayDoiEvent>
{
    /// <summary>Đơn mới đến người duyệt, kết quả đến người nộp theo danh sách đã được Nghỉ phép xác định.</summary>
    public async Task Consume(ConsumeContext<DonTuThayDoiEvent> nguCanh)
    {
        var s = nguCanh.Message;
        var tieuDe = s.HanhDong switch { "Tao" => "Có đơn từ chờ duyệt", "Duyet" => "Đơn từ đã được duyệt", "TuChoi" => "Đơn từ bị từ chối", "Huy" => "Đơn từ đã hủy", _ => throw new ArgumentException("Hành động đơn từ chưa hỗ trợ.") };
        var noiDung = s.HanhDong switch { "Tao" => "Bạn có đơn từ mới cần xét duyệt.", "Duyet" => "Đơn từ của bạn đã được phê duyệt.",
            "TuChoi" => "Đơn từ của bạn đã bị từ chối. Mở mục Đơn từ để xem chi tiết.", _ => "Đơn từ đã được người nộp hủy." };
        var thongBaoId = await luu.LuuAsync(s.MaSuKien, s.PhienBan, s.ThoiDiemPhatSinh, "NghiPhep", s.DonTuId, null,
            s.NguoiNhanIds, tieuDe, noiDung, nguCanh.CancellationToken);
        // Cả khi phát lại mã cũ, xác nhận kết quả cũ qua outbox; không tạo hộp thư mới.
        await phatSuKien.Publish(new ThongBaoDonTuDaLuuEvent(s.MaSuKien, 1, s.DonTuId,
            thongBaoId, DateTime.UtcNow), nguCanh.CancellationToken);
        await duLieu.SaveChangesAsync(nguCanh.CancellationToken);
    }
}

/// <summary>Tiêu thụ thay đổi dự án/công việc và danh sách người nhận từ producer.</summary>
public sealed class DuAnConsumer(LuuThongBaoSuKien luu) : IConsumer<DuAnThayDoiEvent>
{
    /// <summary>Lưu nội dung tối thiểu; báo cáo công việc vẫn thuộc quyền kiểm soát của Dự án.</summary>
    public Task Consume(ConsumeContext<DuAnThayDoiEvent> nguCanh)
    {
        var s = nguCanh.Message;
        var tieuDe = s.HanhDong switch { "TaoDuAn" => "Dự án đã được tạo", "ThemThanhVien" => "Bạn được thêm vào dự án",
            "XoaThanhVien" => "Thành viên dự án thay đổi", "DoiVaiTro" => "Vai trò dự án của bạn thay đổi",
            "CapNhatDuAn" => "Thông tin dự án đã cập nhật", "XoaDuAn" => "Dự án đã được xóa",
            "GiaoViec" => "Bạn được giao công việc", "NopBaoCao" => "Có báo cáo công việc chờ duyệt",
            "NhanHoacTraViec" => "Trạng thái công việc thay đổi", "DuyetDongViec" => "Công việc đã được duyệt đóng",
            _ => throw new ArgumentException("Hành động dự án chưa hỗ trợ.") };
        return luu.LuuAsync(s.MaSuKien, s.PhienBan, s.ThoiDiemPhatSinh, "DuAn", s.GiaoViecId ?? s.DuAnId, s.DuAnId,
            s.NguoiNhanIds, tieuDe, "Có thay đổi liên quan đến dự án hoặc công việc của bạn. Mở mục Dự án để xem chi tiết.", nguCanh.CancellationToken);
    }
}

/// <summary>Nhận sự kiện nhân sự an toàn thay cho payload tài khoản hoặc email chứa thông tin đăng nhập.</summary>
public sealed class NhanSuConsumer(LuuThongBaoSuKien luu) : IConsumer<NhanSuThayDoiEvent>
{
    /// <summary>Tạo hộp thư chào mừng hoặc thông báo hồ sơ thay đổi.</summary>
    public Task Consume(ConsumeContext<NhanSuThayDoiEvent> nguCanh)
    {
        var s = nguCanh.Message;
        var tieuDe = s.HanhDong switch { "Tao" => "Chào mừng bạn đến với hệ thống", "CapNhat" => "Hồ sơ nhân sự đã cập nhật",
            _ => throw new ArgumentException("Hành động nhân sự chưa hỗ trợ.") };
        return luu.LuuAsync(s.MaSuKien, s.PhienBan, s.ThoiDiemPhatSinh, "NhanSu", s.NhanVienId, null,
            s.NguoiNhanIds, tieuDe, "Mở Hồ sơ của tôi để kiểm tra thông tin nhân sự.", nguCanh.CancellationToken);
    }
}

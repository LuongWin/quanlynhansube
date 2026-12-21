using ThongBao.Api.UngDung.Interfaces;
using MassTransit;
using ThongBao.Api.Mien;
using ThongBao.Api.UngDung;
using NhanSuMoi.HopDong;
namespace ThongBao.Api.TiepNhan;

// Lưu inbox và dấu nhận sự kiện trước khi phát tín hiệu hiển thị qua outbox.
public sealed class LuuThongBaoSuKien(IThongBaoRepository khoThongBao, IDonViCongViec donViCongViec, IPublishEndpoint phatSuKien) : ILuuThongBaoSuKien
{
    // Chống nhận trùng bằng MaSuKien nghiệp vụ, kể cả khi broker gán MessageId mới.
    public async Task<Guid> LuuAsync(Guid maSuKien, int phienBan, DateTime thoiDiem, string nguon, Guid taiNguyenId,
        Guid? duAnId, Guid[] nguoiNhanIds, string tieuDe, string noiDung, CancellationToken huy)
    {
        if (phienBan != 1 || maSuKien == Guid.Empty || taiNguyenId == Guid.Empty || nguoiNhanIds == null ||
            nguoiNhanIds.Length is < 1 or > 10000 || nguoiNhanIds.Contains(Guid.Empty) || thoiDiem == default)
            throw new ArgumentException("Hợp đồng sự kiện không hợp lệ hoặc chưa được hỗ trợ.");
        var daCo = await khoThongBao.LayDauSuKienAsync(maSuKien, huy);
        if (daCo != null)
        {
            var tinCu = await khoThongBao.LayAsync(daCo.ThongBaoId, huy)
                ?? throw new InvalidOperationException("Thiếu thông báo của sự kiện đã xử lý.");
            if (daCo.Nguon != nguon || tinCu.TaiNguyenId != taiNguyenId)
                throw new ArgumentException("Mã sự kiện đã được dùng cho tài nguyên khác.");
            return daCo.ThongBaoId;
        }
        var tin = new Mien.ThongBao { TieuDe = tieuDe, NoiDung = noiDung, Nguon = nguon,
            DuAnId = duAnId, TaiNguyenId = taiNguyenId, LoaiThongBao = duAnId.HasValue ? 3 : nguon == "NghiPhep" ? 4 : 1,
            NgayTao = thoiDiem };
        foreach (var id in nguoiNhanIds.Distinct()) tin.NguoiNhan.Add(new() { NhanVienId = id });
        khoThongBao.Them(tin);
        khoThongBao.ThemDauSuKien(new() { MaSuKien = maSuKien, ThongBaoId = tin.Id, Nguon = nguon });
        await phatSuKien.Publish(new ThongBaoDaLuuEvent(tin.Id), huy);
        await donViCongViec.LuuAsync(huy);
        return tin.Id;
    }
}

public sealed class DonTuConsumer(ILuuThongBaoSuKien luu, IDonViCongViec donViCongViec, IPublishEndpoint phatSuKien) : IConsumer<DonTuThayDoiEvent>
{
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
        await donViCongViec.LuuAsync(nguCanh.CancellationToken);
    }
}

public sealed class DuAnConsumer(ILuuThongBaoSuKien luu) : IConsumer<DuAnThayDoiEvent>
{
    public Task Consume(ConsumeContext<DuAnThayDoiEvent> nguCanh)
    {
        var s = nguCanh.Message;
        var tieuDe = s.HanhDong switch { "TaoDuAn" => "Dự án đã được tạo", "ThemThanhVien" => "Bạn được thêm vào dự án",
            "XoaThanhVien" => "Thành viên dự án thay đổi", "DoiVaiTro" => "Vai trò dự án của bạn thay đổi",
            "CapNhatDuAn" => "Thông tin dự án đã cập nhật", "XoaDuAn" => "Dự án đã được xóa",
            "GiaoViec" => "Bạn được giao công việc", "NopBaoCao" => "Có báo cáo công việc chờ duyệt",
            "NhanHoacTraViec" => "Trạng thái công việc thay đổi", "DuyetDongViec" => "Công việc đã được duyệt đóng",
            _ => throw new ArgumentException("Hành động dự án chưa hỗ trợ.") };
        var tenDa = string.IsNullOrWhiteSpace(s.TenDuAn) ? "" : $" \"{s.TenDuAn.Trim()}\"";
        var tenViec = string.IsNullOrWhiteSpace(s.TenCongViec) ? "" : $" \"{s.TenCongViec.Trim()}\"";
        var trongDa = string.IsNullOrWhiteSpace(s.TenDuAn) ? "" : $" trong dự án \"{s.TenDuAn.Trim()}\"";
        var noiDung = s.HanhDong switch
        {
            "TaoDuAn" => $"Dự án{tenDa} vừa được khởi tạo. Mở mục Dự án để xem kế hoạch và thành viên.",
            "ThemThanhVien" => $"Bạn vừa được thêm vào dự án{tenDa}. Mở mục Dự án để xem vai trò và nhiệm vụ.",
            "XoaThanhVien" => $"Danh sách thành viên của dự án{tenDa} vừa thay đổi. Mở mục Dự án để kiểm tra.",
            "DoiVaiTro" => $"Vai trò của bạn trong dự án{tenDa} đã được cập nhật. Mở mục Dự án để xem quyền hạn mới.",
            "CapNhatDuAn" => $"Thông tin dự án{tenDa} đã được cập nhật. Mở mục Dự án để xem chi tiết.",
            "XoaDuAn" => $"Dự án{tenDa} đã được đóng hoặc hủy bỏ.",
            "GiaoViec" => $"Bạn được giao công việc{tenViec}{trongDa}. Mở mục Công việc để tiếp nhận và thực hiện.",
            "NopBaoCao" => $"Công việc{tenViec}{trongDa} đã nộp báo cáo kết quả và đang chờ duyệt. Mở mục Dự án để xét duyệt.",
            "NhanHoacTraViec" => $"Trạng thái công việc{tenViec}{trongDa} đã thay đổi. Mở mục Công việc để xem chi tiết.",
            "DuyetDongViec" => $"Công việc{tenViec}{trongDa} đã được duyệt đóng hoàn tất. Mở mục Công việc để xem nhận xét và đánh giá.",
            _ => "Có thay đổi liên quan đến dự án hoặc công việc của bạn. Mở mục Dự án để xem chi tiết."
        };
        return luu.LuuAsync(s.MaSuKien, s.PhienBan, s.ThoiDiemPhatSinh, "DuAn", s.GiaoViecId ?? s.DuAnId, s.DuAnId,
            s.NguoiNhanIds, tieuDe, noiDung, nguCanh.CancellationToken);
    }
}

public sealed class NhanSuConsumer(ILuuThongBaoSuKien luu) : IConsumer<NhanSuThayDoiEvent>
{
    public Task Consume(ConsumeContext<NhanSuThayDoiEvent> nguCanh)
    {
        var s = nguCanh.Message;
        var tieuDe = s.HanhDong switch { "Tao" => "Chào mừng bạn đến với hệ thống", "CapNhat" => "Hồ sơ nhân sự đã cập nhật",
            _ => throw new ArgumentException("Hành động nhân sự chưa hỗ trợ.") };
        return luu.LuuAsync(s.MaSuKien, s.PhienBan, s.ThoiDiemPhatSinh, "NhanSu", s.NhanVienId, null,
            s.NguoiNhanIds, tieuDe, "Mở Hồ sơ của tôi để kiểm tra thông tin nhân sự.", nguCanh.CancellationToken);
    }
}

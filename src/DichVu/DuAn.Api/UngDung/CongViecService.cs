using System.IO.Compression;
using System.Text;
using DuAn.Api.Mien;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
namespace DuAn.Api.UngDung;

public sealed partial class DuAnService
{
    /// <summary>PM/Lead giao việc cho thành viên; thành viên thường chỉ tự giao cho mình.</summary>
    public async Task<object> TaoGiaoViecAsync(Guid duAnId, TaoGiaoViecRequest yeuCau, CancellationToken huy)
    {
        var duAn = await LayDuAnAsync(duAnId, false, huy);
        var nhanVienId = NhanVienId;
        var nguoiGiao = duAn.DanhSachThanhVien.SingleOrDefault(t => !t.DaXoa && t.NhanVienId == nhanVienId);
        if (!CoQuyenQuanLy(duAn) && (nguoiGiao == null || yeuCau.NguoiNhanViecId != nhanVienId))
            throw new LoiNghiepVuException(403, "Chỉ quản lý được giao việc cho người khác; thành viên được tự giao cho mình.");
        var nguoiNhan = duAn.DanhSachThanhVien.SingleOrDefault(t => !t.DaXoa && t.NhanVienId == yeuCau.NguoiNhanViecId)
            ?? throw new LoiNghiepVuException(422, "Người nhận chưa tham gia dự án.");
        if (string.IsNullOrWhiteSpace(yeuCau.TieuDe) || yeuCau.NgayBatDau == default || yeuCau.NgayHanChot == default ||
            yeuCau.NgayHanChot < yeuCau.NgayBatDau || !Enum.IsDefined(yeuCau.MucDoUuTien))
            throw new LoiNghiepVuException(400, "Tiêu đề, khoảng ngày hoặc mức ưu tiên không hợp lệ.");
        var khoa = MaYeuCau;
        var bam = BamYeuCau(new { duAnId, yeuCau }, khoa);
        if (khoa != null)
        {
            var cu = await duLieu.GiaoViec.Include(g => g.DuAn).SingleOrDefaultAsync(g => g.NguoiGiaoViecId == nhanVienId && g.MaYeuCau == khoa, huy);
            if (cu != null) { KiemTraRetry(cu.DauVanTay, bam, cu.DuAn.DaXoa); return ChuyenGiaoViec(cu, true); }
        }
        KiemTraDuAnDangMo(duAn);
        var hoSo = await nhanSu.TraCuuAsync(new[] { nhanVienId, yeuCau.NguoiNhanViecId }.Distinct().ToArray(), huy);
        var giaoViec = new GiaoViec { DuAnId = duAnId, DuAn = duAn, NguoiGiaoViecId = nhanVienId,
            TenNguoiGiaoViec = hoSo.Single(n => n.Id == nhanVienId).HoTen, NguoiNhanViecId = nguoiNhan.NhanVienId,
            TenNguoiNhanViec = hoSo.Single(n => n.Id == nguoiNhan.NhanVienId).HoTen, TieuDe = yeuCau.TieuDe.Trim(),
            MoTa = yeuCau.MoTa?.Trim() ?? "", NgayBatDau = yeuCau.NgayBatDau, NgayHanChot = yeuCau.NgayHanChot,
            MucDoUuTien = yeuCau.MucDoUuTien, MaYeuCau = khoa, DauVanTay = bam };
        duLieu.GiaoViec.Add(giaoViec);
        await GhiNhanAsync(duAn, giaoViec, "GiaoViec", [nguoiNhan.NhanVienId], huy);
        try { await duLieu.SaveChangesAsync(huy); }
        catch (DbUpdateException loi) when (khoa != null && (loi is DbUpdateConcurrencyException || loi.InnerException is SqlException { Number: 2601 or 2627 }))
        {
            duLieu.ChangeTracker.Clear();
            var cu = await duLieu.GiaoViec.Include(g => g.DuAn).SingleOrDefaultAsync(g => g.NguoiGiaoViecId == nhanVienId && g.MaYeuCau == khoa, huy);
            if (cu == null) throw;
            KiemTraRetry(cu.DauVanTay, bam, cu.DuAn.DaXoa); return ChuyenGiaoViec(cu, true);
        }
        return ChuyenGiaoViec(giaoViec, true);
    }

    /// <summary>Danh sách việc của tôi không phụ thuộc Nhân sự, ẩn dự án đã xóa và thành viên bị gỡ.</summary>
    public async Task<object> LayViecCuaToiAsync(int trang, int soLuong, CancellationToken huy)
    {
        KiemTraPhanTrang(trang, soLuong);
        var nhanVienId = NhanVienId;
        var danhSach = await duLieu.GiaoViec.AsNoTracking().Include(g => g.DuAn).Where(g => !g.DuAn.DaXoa &&
            g.NguoiNhanViecId == nhanVienId && g.DuAn.DanhSachThanhVien.Any(t => !t.DaXoa && t.NhanVienId == nhanVienId))
            .OrderByDescending(g => g.NgayTao).ThenBy(g => g.Id).Skip((trang - 1) * soLuong).Take(soLuong).ToListAsync(huy);
        return danhSach.Select(g => ChuyenGiaoViec(g, false)).ToArray();
    }

    /// <summary>Chỉ người được xem dự án mới đọc công việc của dự án.</summary>
    public async Task<object> LayViecDuAnAsync(Guid duAnId, int trang, int soLuong, CancellationToken huy)
    {
        await LayDuAnAsync(duAnId, false, huy); KiemTraPhanTrang(trang, soLuong);
        var danhSach = await duLieu.GiaoViec.AsNoTracking().Include(g => g.DuAn).Where(g => g.DuAnId == duAnId)
            .OrderByDescending(g => g.NgayTao).ThenBy(g => g.Id).Skip((trang - 1) * soLuong).Take(soLuong).ToListAsync(huy);
        return danhSach.Select(g => ChuyenGiaoViec(g, false)).ToArray();
    }

    /// <summary>Chi tiết và báo cáo dùng cùng kiểm tra quyền như dự án.</summary>
    public async Task<object> LayChiTietViecAsync(Guid id, CancellationToken huy) => ChuyenGiaoViec(await LayGiaoViecAsync(id, huy), true);

    /// <summary>Chuyển trạng thái theo luồng; đóng việc phải qua API đánh giá có điểm.</summary>
    public async Task<object> CapNhatTrangThaiAsync(Guid id, CapNhatTrangThaiRequest yeuCau, CancellationToken huy)
    {
        var giaoViec = await LayGiaoViecAsync(id, huy);
        var quanLy = CoQuyenQuanLy(giaoViec.DuAn);
        if (giaoViec.NguoiNhanViecId != NhanVienId && !quanLy) throw new LoiNghiepVuException(403, "Bạn không được xử lý công việc này.");
        KiemTraPhienBan(giaoViec.PhienBan); KiemTraDuAnDangMo(giaoViec.DuAn);
        if (!Enum.IsDefined(yeuCau.TrangThaiMoi)) throw new LoiNghiepVuException(400, "Trạng thái công việc không hợp lệ.");
        if (yeuCau.TrangThaiMoi is TrangThaiViec.HoanThanh or TrangThaiViec.DaDong)
            throw new LoiNghiepVuException(403, "Hãy dùng chức năng duyệt và đóng công việc với điểm đánh giá.");
        var hopLe = (giaoViec.TrangThaiViec, yeuCau.TrangThaiMoi) switch
        {
            (TrangThaiViec.ChuaNhan, TrangThaiViec.DangLam) => true,
            (TrangThaiViec.DangLam, TrangThaiViec.DanhGia) => true,
            (TrangThaiViec.DanhGia, TrangThaiViec.DangLam) => quanLy,
            _ => false
        };
        if (!hopLe) throw new LoiNghiepVuException(409, "Không thể chuyển trạng thái từ bước hiện tại.");
        if (yeuCau.TrangThaiMoi == TrangThaiViec.DanhGia && string.IsNullOrWhiteSpace(yeuCau.BaoCaoKetQua))
            throw new LoiNghiepVuException(400, "Cần báo cáo kết quả trước khi gửi duyệt.");
        giaoViec.TrangThaiViec = yeuCau.TrangThaiMoi; giaoViec.NgayCapNhat = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(yeuCau.BaoCaoKetQua)) giaoViec.BaoCaoKetQuaNen = NenBaoCao(yeuCau.BaoCaoKetQua.Trim());
        var nguoiNhan = yeuCau.TrangThaiMoi == TrangThaiViec.DanhGia
            ? giaoViec.DuAn.DanhSachThanhVien.Where(t => !t.DaXoa && t.VaiTro is VaiTroDuAn.PM or VaiTroDuAn.TeamLead).Select(t => t.NhanVienId).ToArray()
            : new[] { giaoViec.NguoiNhanViecId };
        await GhiNhanAsync(giaoViec.DuAn, giaoViec, yeuCau.TrangThaiMoi == TrangThaiViec.DanhGia ? "NopBaoCao" : "NhanHoacTraViec", nguoiNhan, huy);
        await duLieu.SaveChangesAsync(huy); return ChuyenGiaoViec(giaoViec, true);
    }

    /// <summary>PM/Lead đánh giá từ 1 đến 5 và đóng việc đã nộp báo cáo; không tự duyệt.</summary>
    public async Task<object> DuyetDongAsync(Guid id, DuyetVaDongTaskRequest yeuCau, CancellationToken huy)
    {
        var giaoViec = await LayGiaoViecAsync(id, huy);
        if (!CoQuyenQuanLy(giaoViec.DuAn) || giaoViec.NguoiNhanViecId == NhanVienId)
            throw new LoiNghiepVuException(403, "Cần quản lý khác đánh giá và đóng công việc.");
        KiemTraPhienBan(giaoViec.PhienBan); KiemTraDuAnDangMo(giaoViec.DuAn);
        if (giaoViec.TrangThaiViec != TrangThaiViec.DanhGia || giaoViec.BaoCaoKetQuaNen == null)
            throw new LoiNghiepVuException(409, "Chỉ duyệt công việc đang chờ đánh giá.");
        giaoViec.TrangThaiViec = TrangThaiViec.DaDong; giaoViec.DiemDanhGia = yeuCau.DiemDanhGia;
        giaoViec.NhanXetPM = yeuCau.NhanXet?.Trim(); giaoViec.NgayHoanThanh = DateTime.UtcNow; giaoViec.NgayCapNhat = DateTime.UtcNow;
        await GhiNhanAsync(giaoViec.DuAn, giaoViec, "DuyetDongViec", [giaoViec.NguoiNhanViecId], huy);
        await duLieu.SaveChangesAsync(huy); return ChuyenGiaoViec(giaoViec, true);
    }

    /// <summary>Nạp công việc rồi kiểm tra quyền đối với dự án đang tồn tại.</summary>
    private async Task<GiaoViec> LayGiaoViecAsync(Guid id, CancellationToken huy)
    {
        var giaoViec = await duLieu.GiaoViec.SingleOrDefaultAsync(g => g.Id == id, huy)
            ?? throw new LoiNghiepVuException(404, "Không tìm thấy công việc.");
        giaoViec.DuAn = await LayDuAnAsync(giaoViec.DuAnId, false, huy); return giaoViec;
    }

    /// <summary>Định dạng tương thích FE, danh sách không giải nén báo cáo.</summary>
    private static object ChuyenGiaoViec(GiaoViec g, bool baoGomBaoCao) => new { g.Id, g.DuAnId, TenDuAn = g.DuAn.TenDuAn,
        g.NguoiGiaoViecId, g.TenNguoiGiaoViec, g.NguoiNhanViecId, g.TenNguoiNhanViec, g.TieuDe, g.MoTa,
        g.NgayBatDau, g.NgayHanChot, g.NgayHoanThanh, TrangThaiViec = g.TrangThaiViec.ToString(), MucDoUuTien = g.MucDoUuTien.ToString(),
        g.DiemDanhGia, g.NhanXetPM, g.NgayTao, g.NgayCapNhat, CoBaoCao = g.BaoCaoKetQuaNen != null,
        BaoCaoKetQua = baoGomBaoCao ? GiaiNenBaoCao(g.BaoCaoKetQuaNen) : null, PhienBan = Convert.ToBase64String(g.PhienBan) };

    /// <summary>Không ghi công việc khi dự án đang tạm dừng, hoàn thành hoặc hủy.</summary>
    private static void KiemTraDuAnDangMo(Mien.DuAn d)
    {
        if (d.TrangThaiDuAn is not (TrangThaiDuAn.KhoiTao or TrangThaiDuAn.DangThucHien))
            throw new LoiNghiepVuException(409, "Dự án đang tạm dừng hoặc đã kết thúc.");
    }

    /// <summary>Nén báo cáo UTF-8 trước khi lưu DB.</summary>
    private static byte[] NenBaoCao(string baoCao)
    {
        using var boNho = new MemoryStream();
        using (var nen = new GZipStream(boNho, CompressionLevel.Optimal, true)) nen.Write(Encoding.UTF8.GetBytes(baoCao));
        return boNho.ToArray();
    }

    /// <summary>Giải nén báo cáo chỉ khi đọc chi tiết.</summary>
    private static string? GiaiNenBaoCao(byte[]? baoCao)
    {
        if (baoCao == null) return null;
        using var boNho = new MemoryStream(baoCao);
        using var nen = new GZipStream(boNho, CompressionMode.Decompress);
        using var doc = new StreamReader(nen, Encoding.UTF8);
        return doc.ReadToEnd();
    }
}

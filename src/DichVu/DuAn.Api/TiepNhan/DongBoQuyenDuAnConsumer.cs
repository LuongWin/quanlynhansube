using System.Text.Json;
using DuAn.Api.Mien;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using NhanSuMoi.HopDong;

namespace DuAn.Api.TiepNhan;

public sealed class BoApDungSnapshotQuyen(DuLieuDichVu duLieu)
{
    public async Task<bool> ApDungAsync(SnapshotQuyenDuAnResponse snapshot, bool epGhiDe, CancellationToken huy)
    {
        // Khi chạy trong MassTransit EF Outbox consumer, kết nối đã mở transaction sẵn.
        var coGiaoDichSan = duLieu.Database.CurrentTransaction != null;
        await using var giaoDich = coGiaoDichSan ? null : await duLieu.Database.BeginTransactionAsync(huy);
        await duLieu.Database.ExecuteSqlRawAsync("""
            DECLARE @ketQua int;
            EXEC @ketQua = sys.sp_getapplock @Resource = N'DuAn_DongBoQuyen',
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @ketQua < 0 THROW 50001, N'Không lấy được khóa đồng bộ quyền Dự án.', 1;
            """, huy);

        var trangThai = await duLieu.TrangThaiDongBoQuyen.SingleOrDefaultAsync(t => t.Id == 1, huy);
        if (trangThai == null)
        {
            trangThai = new TrangThaiDongBoQuyen { Id = 1, PhienBanCuoi = 0 };
            duLieu.TrangThaiDongBoQuyen.Add(trangThai);
            await duLieu.SaveChangesAsync(huy);
        }

        if (!epGhiDe && snapshot.PhienBan <= trangThai.PhienBanCuoi)
        {
            if (giaoDich != null) await giaoDich.CommitAsync(huy);
            return false;
        }

        await duLieu.BangTaiKhoanQuyen.ExecuteDeleteAsync(huy);
        await duLieu.BangQuyenHeThong.ExecuteDeleteAsync(huy);

        foreach (var tk in snapshot.TaiKhoan)
        {
            duLieu.BangTaiKhoanQuyen.Add(new BangTaiKhoanQuyen
            {
                TaiKhoanId = tk.TaiKhoanId,
                NhanVienId = tk.NhanVienId,
                HoatDong = tk.HoatDong,
                LaAdminGoc = tk.LaAdminGoc,
                LaQuanTriHeThong = tk.LaQuanTriHeThong,
                VaiTroIdsJson = JsonSerializer.Serialize(tk.VaiTroIds),
                PhongBanId = tk.PhongBanId,
                PhongBanPhuTrachIdsJson = JsonSerializer.Serialize(tk.PhongBanPhuTrachIds),
                PhienBanDongBo = snapshot.PhienBan
            });
        }

        foreach (var q in snapshot.QuyenHeThong)
        {
            duLieu.BangQuyenHeThong.Add(new BangQuyenHeThong
            {
                VaiTroId = q.VaiTroId,
                MaVaiTro = q.MaVaiTro,
                MaChucNang = q.MaChucNang,
                HoatDong = q.HoatDong,
                PhamVi = q.PhamVi
            });
        }

        trangThai.PhienBanCuoi = Math.Max(trangThai.PhienBanCuoi, snapshot.PhienBan);
        trangThai.LanDongBoCuoi = DateTime.UtcNow;
        await duLieu.SaveChangesAsync(huy);
        if (giaoDich != null) await giaoDich.CommitAsync(huy);
        return true;
    }
}

public sealed class DongBoQuyenDuAnConsumer(BoApDungSnapshotQuyen apDung) : IConsumer<QuyenDuAnThayDoiEvent>
{
    public async Task Consume(ConsumeContext<QuyenDuAnThayDoiEvent> nguCanh)
    {
        if (nguCanh.Message.PhienBan != 1 || nguCanh.Message.Snapshot == null)
            throw new ArgumentException("Hợp đồng đồng bộ quyền Dự án không hợp lệ.");
        await apDung.ApDungAsync(nguCanh.Message.Snapshot, false, nguCanh.CancellationToken);
    }
}

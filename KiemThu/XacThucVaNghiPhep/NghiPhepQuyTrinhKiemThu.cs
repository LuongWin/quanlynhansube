using MassTransit;
using Microsoft.EntityFrameworkCore;
using NghiPhep.Api.DuLieu;
using NghiPhep.Api.HaTang;
using NghiPhep.Api.HaTang.Repositories;
using NghiPhep.Api.Mien;
using NghiPhep.Api.UngDung;
using NghiPhep.Api.UngDung.Interfaces;
using NhanSuMoi.HopDong;
using NUnit.Framework;

namespace KiemThu.XacThucVaNghiPhep;

[TestFixture]
public class NghiPhepQuyTrinhKiemThu
{
    private DuLieuDichVu _db = null!;
    private DonTuService _service = null!;
    private Guid _nhanVienId;
    private Guid _nguoiDuyetId;
    private Guid _nguoiLaId;

    [SetUp]
    public void ThietLap()
    {
        _nhanVienId = Guid.NewGuid();
        _nguoiDuyetId = Guid.NewGuid();
        _nguoiLaId = Guid.NewGuid();

        var options = new DbContextOptionsBuilder<DuLieuDichVu>()
            .UseInMemoryDatabase($"NghiPhep_{Guid.NewGuid()}")
            .Options;
        _db = new DuLieuDichVu(options);

        var repo = new DonTuRepository(_db);
        var uow = new DonViCongViec(_db);
        var nhanSu = new NhanSuClientGia(_nhanVienId, _nguoiDuyetId);
        var bus = new PublishEndpointGia();
        _service = new DonTuService(repo, uow, nhanSu, bus);
    }

    [TearDown]
    public void DonDep() => _db.Dispose();

    [Test]
    public async Task TaoDonVaXemChiTietLocTrangThaiHoatDongDung()
    {
        var tuNgay = DateTime.UtcNow.Date.AddDays(2);
        var denNgay = tuNgay.AddDays(1);

        var tao = await _service.TaoAsync(
            _nhanVienId,
            new TaoDonTuRequest(LoaiDon.NghiPhep, tuNgay, denNgay, "Nghỉ phép năm có kế hoạch"),
            null,
            CancellationToken.None);

        Assert.That(tao.TrangThaiDon, Is.EqualTo("ChoXetDuyet"));
        Assert.That(tao.SoNgayNghi, Is.EqualTo(2));

        var chiTiet = await _service.LayChiTietAsync(tao.Id, _nhanVienId, false, CancellationToken.None);
        Assert.That(chiTiet.Id, Is.EqualTo(tao.Id));

        var loiQuyen = Assert.ThrowsAsync<LoiNghiepVuException>(() =>
            _service.LayChiTietAsync(tao.Id, _nguoiLaId, false, CancellationToken.None));
        Assert.That(loiQuyen!.MaHttp, Is.EqualTo(403));

        var trungNgay = Assert.ThrowsAsync<LoiNghiepVuException>(() =>
            _service.TaoAsync(
                _nhanVienId,
                new TaoDonTuRequest(LoaiDon.NghiOm, tuNgay, denNgay, "Trùng khoảng ngày đã nộp"),
                null,
                CancellationToken.None));
        Assert.That(trungNgay!.MaHttp, Is.EqualTo(409));
    }

    [Test]
    public void TaoDonKhoangNgayKhongHopLeBiTuChoi()
    {
        var tuNgay = DateTime.UtcNow.Date.AddDays(5);
        var denNgay = DateTime.UtcNow.Date.AddDays(3);

        var loi = Assert.ThrowsAsync<LoiNghiepVuException>(() =>
            _service.TaoAsync(
                _nhanVienId,
                new TaoDonTuRequest(LoaiDon.NghiPhep, tuNgay, denNgay, "Khoảng ngày ngược"),
                null,
                CancellationToken.None));
        Assert.That(loi!.MaHttp, Is.EqualTo(400));
    }

    [Test]
    public async Task DuyetTuChoiVaLichSuKiemTraQuyenVaChongXuLyLap()
    {
        var tuNgay = DateTime.UtcNow.Date.AddDays(10);
        var don = await _service.TaoAsync(
            _nhanVienId,
            new TaoDonTuRequest(LoaiDon.NghiPhep, tuNgay, tuNgay, "Xin nghỉ giải quyết việc riêng"),
            null,
            CancellationToken.None);

        var loiTuChoiThieuLyDo = Assert.ThrowsAsync<LoiNghiepVuException>(() =>
            _service.DuyetAsync(don.Id, _nguoiDuyetId, false,
                new DuyetDonTuRequest(TrangThaiDon.TuChoi, "   "), null, CancellationToken.None));
        Assert.That(loiTuChoiThieuLyDo!.MaHttp, Is.EqualTo(400));

        var loiKhongQuyen = Assert.ThrowsAsync<LoiNghiepVuException>(() =>
            _service.DuyetAsync(don.Id, _nguoiLaId, false,
                new DuyetDonTuRequest(TrangThaiDon.DaDuyet, "Duyệt"), null, CancellationToken.None));
        Assert.That(loiKhongQuyen!.MaHttp, Is.EqualTo(403));

        var daDuyet = await _service.DuyetAsync(
            don.Id,
            _nguoiDuyetId,
            false,
            new DuyetDonTuRequest(TrangThaiDon.DaDuyet, "Đồng ý duyệt"),
            null,
            CancellationToken.None);

        Assert.That(daDuyet.TrangThaiDon, Is.EqualTo("DaDuyet"));
        Assert.That(daDuyet.NgayDuyet, Is.Not.Null);

        var loiXuLyLap = Assert.ThrowsAsync<LoiNghiepVuException>(() =>
            _service.DuyetAsync(don.Id, _nguoiDuyetId, false,
                new DuyetDonTuRequest(TrangThaiDon.TuChoi, "Từ chối lại"), null, CancellationToken.None));
        Assert.That(loiXuLyLap!.MaHttp, Is.EqualTo(409));

        var lichSu = await _service.LayLichSuAsync(don.Id, _nhanVienId, false, CancellationToken.None);
        Assert.That(lichSu.Length, Is.EqualTo(2));
        Assert.That(lichSu[0].HanhDong, Is.EqualTo("Tao"));
        Assert.That(lichSu[1].HanhDong, Is.EqualTo("Duyet"));
        Assert.That(lichSu[1].TenNguoiThucHien, Is.EqualTo("Trưởng phòng B"));

        var loiLichSu = Assert.ThrowsAsync<LoiNghiepVuException>(() =>
            _service.LayLichSuAsync(don.Id, _nguoiLaId, false, CancellationToken.None));
        Assert.That(loiLichSu!.MaHttp, Is.EqualTo(403));
    }

    private sealed class NhanSuClientGia(Guid nhanVienId, Guid nguoiDuyetId) : INhanSuClient
    {
        public Task<NguoiNopDonResponse> LayNguoiNopAsync(CancellationToken huy) =>
            Task.FromResult(new NguoiNopDonResponse(
                nhanVienId, "Nguyễn Văn A", "NV001", "Phòng Kỹ thuật", "Nhân viên",
                false, nguoiDuyetId, "Trưởng phòng B"));
    }

    private sealed class PublishEndpointGia : IPublishEndpoint
    {
        public ConnectHandle ConnectPublishObserver(IPublishObserver observer) => throw new NotImplementedException();
        public Task Publish<T>(T message, CancellationToken cancellationToken = default) where T : class => Task.CompletedTask;
        public Task Publish<T>(T message, IPipe<PublishContext<T>> publishPipe, CancellationToken cancellationToken = default) where T : class => Task.CompletedTask;
        public Task Publish<T>(T message, IPipe<PublishContext> publishPipe, CancellationToken cancellationToken = default) where T : class => Task.CompletedTask;
        public Task Publish(object message, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task Publish(object message, IPipe<PublishContext> publishPipe, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task Publish(object message, Type messageType, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task Publish(object message, Type messageType, IPipe<PublishContext> publishPipe, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task Publish<T>(object values, CancellationToken cancellationToken = default) where T : class => Task.CompletedTask;
        public Task Publish<T>(object values, IPipe<PublishContext<T>> publishPipe, CancellationToken cancellationToken = default) where T : class => Task.CompletedTask;
        public Task Publish<T>(object values, IPipe<PublishContext> publishPipe, CancellationToken cancellationToken = default) where T : class => Task.CompletedTask;
    }
}

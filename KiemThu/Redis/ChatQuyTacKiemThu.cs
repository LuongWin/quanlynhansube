using NUnit.Framework;
using ThongBao.Api.Chat;
using ThongBao.Api.UngDung;

namespace KiemThu.Chat;

[TestFixture]
public class ChatQuyTacKiemThu
{
    [TestCase(null)] [TestCase("")] [TestCase("   ")]
    public void TenNhomKhongDuocRong(string? ten) => Assert.That(Assert.Throws<LoiNghiepVuException>(() => QuyTacChat.TenNhom(ten))!.MaHttp, Is.EqualTo(400));

    [TestCase(VaiTroChat.ThanhVien, VaiTroChat.ThanhVien, 403)]
    [TestCase(VaiTroChat.PhoNhom, VaiTroChat.ThanhVien, 0)]
    [TestCase(VaiTroChat.PhoNhom, VaiTroChat.PhoNhom, 403)]
    [TestCase(VaiTroChat.PhoNhom, VaiTroChat.TruongNhom, 403)]
    [TestCase(VaiTroChat.TruongNhom, VaiTroChat.PhoNhom, 0)]
    [TestCase(VaiTroChat.TruongNhom, VaiTroChat.TruongNhom, 403)]
    public void MaTranXoaThanhVien(VaiTroChat role, VaiTroChat targetRole, int loi)
    {
        var h = new HoiThoaiChat { LaNhom = true };
        var a = new ThanhVienChat { HoiThoaiId = h.Id, TaiKhoanId = Guid.NewGuid(), VaiTro = role };
        var t = new ThanhVienChat { HoiThoaiId = h.Id, TaiKhoanId = Guid.NewGuid(), VaiTro = targetRole };
        if (loi == 0) Assert.DoesNotThrow(() => QuyTacChat.XoaThanhVien(h, a, t));
        else Assert.That(Assert.Throws<LoiNghiepVuException>(() => QuyTacChat.XoaThanhVien(h, a, t))!.MaHttp, Is.EqualTo(loi));
    }

    [TestCase(14, true)] [TestCase(15, true)] [TestCase(16, false)] [TestCase(-1, false)]
    public void CuaSoSuaThuHoi(int phut, bool hopLe)
    {
        var now = DateTime.UtcNow;
        var h = new HoiThoaiChat(); var tv = new ThanhVienChat { HoiThoaiId = h.Id, TaiKhoanId = Guid.NewGuid() };
        var tin = new TinNhanChat { HoiThoaiId = h.Id, NguoiGuiId = tv.TaiKhoanId, NgayGui = now.AddMinutes(-phut) };
        if (hopLe) Assert.DoesNotThrow(() => QuyTacChat.SuaTin(h, tv, tin, now));
        else Assert.Throws<LoiNghiepVuException>(() => QuyTacChat.SuaTin(h, tv, tin, now));
    }

    [TestCase(false, false, true)] [TestCase(false, true, false)] [TestCase(true, false, false)]
    public void KhoaGhiTheoTrangThaiNhom(bool luuTru, bool chiQuanTri, bool duoc)
    {
        var h = new HoiThoaiChat { LaNhom = true, LuuTru = luuTru, ChiQuanTriNhanTin = chiQuanTri };
        var tv = new ThanhVienChat { HoiThoaiId = h.Id, VaiTro = VaiTroChat.ThanhVien };
        if (duoc) Assert.DoesNotThrow(() => QuyTacChat.Ghi(h, tv, true));
        else Assert.Throws<LoiNghiepVuException>(() => QuyTacChat.Ghi(h, tv, true));
    }

    [Test]
    public void ThanhVienBiXoaVaLichSuTruocKhiThamGia()
    {
        var h = new HoiThoaiChat(); var tv = new ThanhVienChat { HoiThoaiId = h.Id, XemLichSuCu = false };
        var tin = new TinNhanChat { HoiThoaiId = h.Id, NgayGui = tv.NgayThamGia.AddMinutes(-1) };
        Assert.That(QuyTacChat.XemTin(tv, tin), Is.False);
        tv.XemLichSuCu = true; Assert.That(QuyTacChat.XemTin(tv, tin), Is.True);
        tv.HoatDong = false; Assert.That(Assert.Throws<LoiNghiepVuException>(() => QuyTacChat.Doc(h, tv))!.MaHttp, Is.EqualTo(403));
    }
}

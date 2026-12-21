using System.Reflection;
using System.Security.Claims;
using DuAn.Api.Mien;
using DuAn.Api.UngDung;
using DuAn.Api.UngDung.Interfaces;
using Microsoft.AspNetCore.Http;
using NhanSuMoi.HopDong;
using NUnit.Framework;

namespace KiemThu.TepTin;

[TestFixture]
public class KiemTraQuyenTepCongViec
{
    [TestCase("Member", false, false, false, 0)]
    [TestCase("Member", false, false, true, 403)]
    [TestCase("Member", true, false, true, 0)]
    [TestCase("PM", false, false, true, 0)]
    [TestCase("TeamLead", false, false, true, 0)]
    [TestCase("NgoaiDuAn", false, false, false, 403)]
    [TestCase("NgoaiDuAn", false, true, false, 403)]
    [TestCase("NgoaiDuAn", false, true, true, 403)]
    public async Task PhamViDocVaGhiTheoQuyenDuAnAsync(string vaiTro, bool laNguoiNhan, bool congKhai, bool canGhi, int maLoi)
    {
        var (dichVu, duAn, viec) = TaoDichVu(vaiTro, laNguoiNhan, congKhai);
        if (maLoi == 0) await dichVu.KiemTraQuyenTepViecAsync(viec.Id, canGhi, CancellationToken.None);
        else Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(() => dichVu.KiemTraQuyenTepViecAsync(viec.Id, canGhi, CancellationToken.None))!.MaHttp, Is.EqualTo(maLoi));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ChanGhiKhiDuAnTamDungHoacViecDaDong(bool tamDung)
    {
        var (dichVu, duAn, viec) = TaoDichVu("Member", true, false);
        if (tamDung) duAn.TrangThaiDuAn = TrangThaiDuAn.TamDung;
        else viec.TrangThaiViec = TrangThaiViec.DaDong;
        Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(() => dichVu.KiemTraQuyenTepViecAsync(viec.Id, true, CancellationToken.None))!.MaHttp, Is.EqualTo(409));
    }

    private static (DuAnService DichVu, DuAn.Api.Mien.DuAn DuAn, GiaoViec Viec) TaoDichVu(string vaiTro, bool laNguoiNhan, bool congKhai)
    {
        var nguoiDung = Guid.NewGuid();
        var duAn = new DuAn.Api.Mien.DuAn
        {
            NguoiTaoId = Guid.NewGuid(),
            LoaiDuAn = congKhai ? LoaiDuAn.CongKhai : LoaiDuAn.RiengTu,
            TrangThaiDuAn = TrangThaiDuAn.DangThucHien
        };
        if (Enum.TryParse<VaiTroDuAn>(vaiTro, out var quyen))
            duAn.DanhSachThanhVien.Add(new ThanhVienDuAn { NhanVienId = nguoiDung, VaiTro = quyen });
        var viec = new GiaoViec { DuAnId = duAn.Id, DuAn = duAn, NguoiNhanViecId = laNguoiNhan ? nguoiDung : Guid.NewGuid() };
        var kho = DispatchProxy.Create<IDuAnRepository, KhoDuAnThu>();
        ((KhoDuAnThu)(object)kho).DuAn = duAn;
        ((KhoDuAnThu)(object)kho).Viec = viec;
        var nguCanh = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, nguoiDung.ToString()),
                    new Claim("NhanVienId", nguoiDung.ToString())
                }, "Thu"))
            }
        };
        var kiemQuyen = new BoKiemQuyenDuAn(null!, nguCanh);
        var quyenHeThong = new Dictionary<(string MaChucNang, int HoatDong), PhamViQuyenDuAn>
        {
            [(MaChucNangDuAn.DU_AN, MaHoatDongDuAn.Xem)] = PhamViQuyenDuAn.DuAnThamGiaHoacCongKhai,
            [(MaChucNangDuAn.GIAI_DOAN_DU_AN, MaHoatDongDuAn.Xem)] = PhamViQuyenDuAn.DuAnThamGiaHoacCongKhai,
            [(MaChucNangDuAn.CONG_VIEC_CA_NHAN, MaHoatDongDuAn.Xem)] = PhamViQuyenDuAn.DuAnThamGiaHoacCongKhai,
            [(MaChucNangDuAn.CONG_VIEC_CA_NHAN, MaHoatDongDuAn.TuTao)] = PhamViQuyenDuAn.DuAnThamGiaHoacCongKhai,
            [(MaChucNangDuAn.CONG_VIEC_CA_NHAN, MaHoatDongDuAn.NhanViec)] = PhamViQuyenDuAn.DuAnThamGiaHoacCongKhai,
            [(MaChucNangDuAn.CONG_VIEC_CA_NHAN, MaHoatDongDuAn.NopBaoCao)] = PhamViQuyenDuAn.DuAnThamGiaHoacCongKhai
        };
        var quyenVaiTro = Enum.GetValues<VaiTroDuAn>()
            .ToDictionary(v => v, v => MaHoatDongDuAn.MacDinhVaiTroDuAn(v).ToHashSet());
        var boQuyen = new BoQuyenNguoiDung(
            nguoiDung, nguoiDung, false, false, null, Array.Empty<Guid>(), quyenHeThong, quyenVaiTro);
        typeof(BoKiemQuyenDuAn)
            .GetField("_cacheTrongRequest", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(kiemQuyen, boQuyen);
        return (new DuAnService(kho, null!, null!, null!, nguCanh, kiemQuyen), duAn, viec);
    }
}

public class KhoDuAnThu : DispatchProxy
{
    public DuAn.Api.Mien.DuAn DuAn { get; set; } = null!;
    public GiaoViec Viec { get; set; } = null!;
    protected override object? Invoke(MethodInfo? ham, object?[]? thamSo) => ham?.Name switch
    {
        "LayAsync" => Task.FromResult<DuAn.Api.Mien.DuAn?>(DuAn),
        "LayViecAsync" => Task.FromResult<GiaoViec?>(Viec),
        _ => throw new InvalidOperationException("Kiểm thử quyền không được ghi dữ liệu hoặc gọi nghiệp vụ khác.")
    };
}

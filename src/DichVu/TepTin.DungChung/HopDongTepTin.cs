using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Http.Features;

namespace TepTin.DungChung;

public sealed class LoiTepTinException(int maHttp, string thongBao) : Exception(thongBao)
{
    public int MaHttp { get; } = maHttp;
}

public sealed record PhamViTepTin(string Nhom, Guid DoiTuongId);
public sealed record QuyenTepDinhKemResponse(bool CoQuyenTaiLen, bool CoQuyenXoa);
public sealed record TepTinResponse(Guid Id, string TenTep, string ContentType, long DungLuong,
    DateTime NgayTaiLen, Guid NguoiTaiLenId, string DuongDan = "");
public sealed record NoiDungTepTin(Stream NoiDung, TepTinResponse ThongTin);

public interface IQuetTepTin
{
    Task QuetAsync(Stream noiDung, CancellationToken huy);
}

public interface IKhoTepTin
{
    Task<TepTinResponse> LuuAsync(PhamViTepTin phamVi, Guid nguoiTaiLenId, Stream noiDung,
        string tenTep, long dungLuong, bool chiNhanAnh, CancellationToken huy,
        Func<CancellationToken, Task>? kiemTraTruocLuu = null);
    Task<TepTinResponse[]> LayDanhSachAsync(PhamViTepTin phamVi, CancellationToken huy);
    Task<NoiDungTepTin> MoAsync(PhamViTepTin phamVi, Guid id, CancellationToken huy);
    Task XoaAsync(PhamViTepTin phamVi, Guid id, Guid nguoiTaiLenId, bool coQuyenQuanLy, CancellationToken huy);
    Task<string> LuuAnhCongKhaiAsync(Guid nguoiTaiLenId, Stream noiDung, string tenTep,
        long dungLuong, string nhomAnh, CancellationToken huy);
}

public sealed class XuLyLoiTepTin : IExceptionFilter
{
    public void OnException(ExceptionContext nguCanh)
    {
        if (nguCanh.Exception is not LoiTepTinException loi) return;
        nguCanh.Result = new ObjectResult(new { message = loi.Message }) { StatusCode = loi.MaHttp };
        nguCanh.ExceptionHandled = true;
    }
}

public static class DangKyTepTin
{
    public static IServiceCollection ThemTepTinDungChung(this IServiceCollection dichVu)
    {
        dichVu.AddSingleton<IQuetTepTin, QuetTepTin>();
        dichVu.AddSingleton<IKhoTepTin, KhoTepTin>();
        dichVu.Configure<MvcOptions>(cauHinh => cauHinh.Filters.Add<XuLyLoiTepTin>());
        dichVu.Configure<FormOptions>(cauHinh => cauHinh.MultipartBodyLengthLimit = 26 * 1024 * 1024);
        dichVu.AddControllers().AddApplicationPart(typeof(TepTinController).Assembly);
        return dichVu;
    }
}

namespace HRM.Application.Exceptions;

public sealed class LoiNghiepVuException(int maHttp, string thongDiep) : Exception(thongDiep)
{
    public int MaHttp { get; } = maHttp;
}

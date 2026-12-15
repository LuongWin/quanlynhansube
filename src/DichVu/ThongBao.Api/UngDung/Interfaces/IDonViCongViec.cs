namespace ThongBao.Api.UngDung.Interfaces;
public interface IDonViCongViec
{
    Task<int> LuuAsync(CancellationToken huy);
    void XoaTheoDoi();
}

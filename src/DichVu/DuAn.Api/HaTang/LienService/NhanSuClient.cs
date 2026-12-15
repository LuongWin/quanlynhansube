using DuAn.Api.UngDung.Interfaces;
using System.Net;
using System.Net.Http.Headers;
using NhanSuMoi.HopDong;
namespace DuAn.Api.UngDung;

public sealed class NhanSuClient(HttpClient http, IHttpContextAccessor nguCanh, IConfiguration cauHinh) : INhanSuClient
{
    public async Task<NhanSuDuAnResponse[]> TraCuuAsync(Guid[] ids, CancellationToken huy)
    {
        var danhSach = await GuiAsync<NhanSuDuAnResponse[]>("tra-cuu", ids.Distinct().ToArray(), huy);
        if (danhSach.Length != ids.Distinct().Count()) throw new LoiNghiepVuException(422, "Có hồ sơ nhân viên không tồn tại hoặc đã ngừng hoạt động.");
        return danhSach;
    }

    public Task<TimNhanSuDuAnResponse> TimKiemAsync(TimNhanSuDuAnRequest yeuCau, CancellationToken huy) =>
        GuiAsync<TimNhanSuDuAnResponse>("tim-kiem", yeuCau, huy);

    public async Task<PhongBanNoiBoResponse> LayPhongBanAsync(Guid phongBanId, CancellationToken huy)
    {
        var yeuCau = nguCanh.HttpContext!.Request;
        var token = yeuCau.Headers.Authorization.ToString();
        if (string.IsNullOrEmpty(token)) token = "Bearer " + yeuCau.Cookies["AccessToken"];
        using var gui = new HttpRequestMessage(HttpMethod.Get, $"noi-bo/du-an/phong-ban/{phongBanId}");
        gui.Headers.Authorization = AuthenticationHeaderValue.Parse(token);
        gui.Headers.Add("X-Khoa-Dich-Vu", cauHinh["LienService:KhoaDuAn"] ??
            throw new LoiNghiepVuException(503, "Chưa cấu hình kết nối Nhân sự."));
        try
        {
            using var phanHoi = await http.SendAsync(gui, huy);
            if (phanHoi.StatusCode == HttpStatusCode.NotFound) throw new LoiNghiepVuException(422, "Phòng ban chủ trì không tồn tại hoặc đã bị xóa.");
            if ((int)phanHoi.StatusCode == 401) throw new LoiNghiepVuException(401, "Phiên đăng nhập không hợp lệ.");
            if (!phanHoi.IsSuccessStatusCode) throw new LoiNghiepVuException(503, "Không xác nhận được phòng ban từ Nhân sự.");
            return await phanHoi.Content.ReadFromJsonAsync<PhongBanNoiBoResponse>(huy)
                ?? throw new LoiNghiepVuException(503, "Phản hồi phòng ban từ Nhân sự không hợp lệ.");
        }
        catch (HttpRequestException) { throw new LoiNghiepVuException(503, "Service Nhân sự tạm thời không sẵn sàng."); }
        catch (TaskCanceledException) when (!huy.IsCancellationRequested)
        { throw new LoiNghiepVuException(504, "Hết thời gian chờ Nhân sự."); }
    }

    // Dùng riêng cho đồng bộ snapshot khởi động/thủ công bằng khóa nội bộ, không phụ thuộc phiên người dùng.
    public async Task<SnapshotQuyenDuAnResponse> LaySnapshotQuyenAsync(CancellationToken huy)
    {
        using var gui = new HttpRequestMessage(HttpMethod.Get, "noi-bo/du-an/dong-bo-quyen");
        gui.Headers.Add("X-Khoa-Dich-Vu", cauHinh["LienService:KhoaDuAn"] ??
            throw new LoiNghiepVuException(503, "Chưa cấu hình kết nối Nhân sự."));
        try
        {
            using var phanHoi = await http.SendAsync(gui, huy);
            if (!phanHoi.IsSuccessStatusCode) throw new LoiNghiepVuException(503, "Không tải được snapshot quyền từ Nhân sự.");
            return await phanHoi.Content.ReadFromJsonAsync<SnapshotQuyenDuAnResponse>(huy)
                ?? throw new LoiNghiepVuException(503, "Dữ liệu snapshot quyền không hợp lệ.");
        }
        catch (HttpRequestException) { throw new LoiNghiepVuException(503, "Service Nhân sự tạm thời không sẵn sàng."); }
        catch (TaskCanceledException) when (!huy.IsCancellationRequested)
        { throw new LoiNghiepVuException(504, "Hết thời gian chờ đồng bộ quyền từ Nhân sự."); }
    }

    private async Task<T> GuiAsync<T>(string duongDan, object noiDung, CancellationToken huy)
    {
        var yeuCau = nguCanh.HttpContext!.Request;
        var token = yeuCau.Headers.Authorization.ToString();
        if (string.IsNullOrEmpty(token)) token = "Bearer " + yeuCau.Cookies["AccessToken"];
        using var gui = new HttpRequestMessage(HttpMethod.Post, "noi-bo/du-an/" + duongDan);
        gui.Content = JsonContent.Create(noiDung);
        gui.Headers.Authorization = AuthenticationHeaderValue.Parse(token);
        gui.Headers.Add("X-Khoa-Dich-Vu", cauHinh["LienService:KhoaDuAn"] ??
            throw new LoiNghiepVuException(503, "Chưa cấu hình kết nối Nhân sự."));
        try
        {
            using var phanHoi = await http.SendAsync(gui, huy);
            if ((int)phanHoi.StatusCode == 401) throw new LoiNghiepVuException(401, "Phiên đăng nhập không hợp lệ.");
            if ((int)phanHoi.StatusCode == 400) throw new LoiNghiepVuException(400, "Điều kiện tra cứu nhân viên không hợp lệ.");
            if (!phanHoi.IsSuccessStatusCode) throw new LoiNghiepVuException(503, "Không xác nhận được hồ sơ từ Nhân sự.");
            return await phanHoi.Content.ReadFromJsonAsync<T>(huy) ?? throw new LoiNghiepVuException(503, "Phản hồi Nhân sự không hợp lệ.");
        }
        catch (HttpRequestException) { throw new LoiNghiepVuException(503, "Service Nhân sự tạm thời không sẵn sàng."); }
        catch (TaskCanceledException) when (!huy.IsCancellationRequested)
        { throw new LoiNghiepVuException(504, "Hết thời gian chờ Nhân sự."); }
    }
}

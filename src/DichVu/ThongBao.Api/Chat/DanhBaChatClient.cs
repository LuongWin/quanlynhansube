using System.Net.Http.Headers;
using NhanSuMoi.HopDong;
using ThongBao.Api.UngDung;

namespace ThongBao.Api.Chat;

public sealed class DanhBaChatClient(HttpClient http, IHttpContextAccessor accessor, IConfiguration config) : IDanhBaChatClient
{
    public async Task<TaiKhoanChatDto[]> TimAsync(string? q, CancellationToken ct)
    {
        var url = config["LienService:NhanSuUrl"] ?? throw new LoiNghiepVuException(503, "Chưa cấu hình Nhân sự.");
        using var req = new HttpRequestMessage(HttpMethod.Get, new Uri(new Uri(url), "noi-bo/chat/danh-ba?q=" + Uri.EscapeDataString(q ?? "")));
        var goc = accessor.HttpContext!.Request;
        var token = goc.Headers.Authorization.ToString();
        if (string.IsNullOrEmpty(token)) token = "Bearer " + goc.Cookies["AccessToken"];
        req.Headers.Authorization = AuthenticationHeaderValue.Parse(token);
        req.Headers.Add("X-Khoa-Dich-Vu", config["LienService:KhoaThongBao"] ?? throw new LoiNghiepVuException(503, "Thiếu khóa liên service."));
        try
        {
            using var res = await http.SendAsync(req, ct);
            if (!res.IsSuccessStatusCode) throw new LoiNghiepVuException((int)res.StatusCode is 400 or 401 or 403 ? (int)res.StatusCode : 503, "Không tải được danh bạ.");
            return await res.Content.ReadFromJsonAsync<TaiKhoanChatDto[]>(ct) ?? [];
        }
        catch (HttpRequestException) { throw new LoiNghiepVuException(503, "Nhân sự chưa sẵn sàng."); }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested) { throw new LoiNghiepVuException(504, "Hết thời gian tải danh bạ."); }
    }
    public async Task<XacNhanChatResponse> XacNhanAsync(Guid[] ids, CancellationToken ct)
    {
        var url = config["LienService:NhanSuUrl"] ?? throw new LoiNghiepVuException(503, "Chưa cấu hình Nhân sự.");
        using var req = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(url), "noi-bo/chat/tai-khoan"));
        var goc = accessor.HttpContext!.Request;
        var token = goc.Headers.Authorization.ToString();
        if (string.IsNullOrEmpty(token)) token = "Bearer " + goc.Cookies["AccessToken"];
        req.Headers.Authorization = AuthenticationHeaderValue.Parse(token);
        req.Headers.Add("X-Khoa-Dich-Vu", config["LienService:KhoaThongBao"] ?? throw new LoiNghiepVuException(503, "Thiếu khóa liên service."));
        req.Content = JsonContent.Create(new XacNhanChatRequest(ids));
        try
        {
            using var res = await http.SendAsync(req, ct);
            if (!res.IsSuccessStatusCode)
                throw new LoiNghiepVuException((int)res.StatusCode is 400 or 401 or 403 or 422 ? (int)res.StatusCode : 503,
                    "Không xác nhận được tài khoản chat đang hoạt động.");
            return await res.Content.ReadFromJsonAsync<XacNhanChatResponse>(ct) ?? throw new LoiNghiepVuException(503, "Dữ liệu danh bạ không hợp lệ.");
        }
        catch (HttpRequestException) { throw new LoiNghiepVuException(503, "Nhân sự chưa sẵn sàng; chưa thực hiện thao tác chat."); }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested) { throw new LoiNghiepVuException(504, "Hết thời gian xác nhận tài khoản chat."); }
    }
}

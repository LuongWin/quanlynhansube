using System.Net;
using System.Net.Http.Headers;
using NhanSuMoi.HopDong;
namespace NghiPhep.Api.UngDung;

/// <summary>Tra cứu danh tính bằng API có JWT người dùng và khóa service; không truy cập DB Nhân sự.</summary>
public sealed class NhanSuClient(HttpClient http, IHttpContextAccessor nguCanh, IConfiguration cauHinh)
{
    /// <summary>Lấy người nộp hiện tại; không retry POST hoặc tự dùng dữ liệu mặc định khi phụ thuộc lỗi.</summary>
    public async Task<NguoiNopDonResponse> LayNguoiNopAsync(CancellationToken huy)
    {
        var yeuCau = nguCanh.HttpContext!.Request;
        var token = yeuCau.Headers.Authorization.ToString();
        if (string.IsNullOrEmpty(token)) token = "Bearer " + yeuCau.Cookies["AccessToken"];
        using var gui = new HttpRequestMessage(HttpMethod.Get, "noi-bo/nghi-phep/nguoi-nop");
        gui.Headers.Authorization = AuthenticationHeaderValue.Parse(token);
        gui.Headers.Add("X-Khoa-Dich-Vu", cauHinh["LienService:KhoaNghiPhep"] ??
            throw new LoiNghiepVuException(503, "Chưa cấu hình kết nối Nhân sự."));
        try
        {
            using var phanHoi = await http.SendAsync(gui, huy);
            if (phanHoi.StatusCode == HttpStatusCode.UnprocessableEntity)
            {
                var loi = await phanHoi.Content.ReadFromJsonAsync<ThongBaoLoiResponse>(huy);
                throw new LoiNghiepVuException(422, loi?.Message ?? "Không xác định được người duyệt hợp lệ.");
            }
            if (phanHoi.StatusCode == HttpStatusCode.Unauthorized)
                throw new LoiNghiepVuException(401, "Phiên đăng nhập không còn hợp lệ.");
            if (!phanHoi.IsSuccessStatusCode)
                throw new LoiNghiepVuException(503, "Không xác nhận được thông tin từ Nhân sự.");
            return await phanHoi.Content.ReadFromJsonAsync<NguoiNopDonResponse>(huy)
                ?? throw new LoiNghiepVuException(503, "Nhân sự trả thông tin không hợp lệ.");
        }
        catch (HttpRequestException) { throw new LoiNghiepVuException(503, "Service Nhân sự tạm thời không sẵn sàng."); }
        catch (TaskCanceledException) when (!huy.IsCancellationRequested)
        { throw new LoiNghiepVuException(504, "Hết thời gian chờ service Nhân sự."); }
    }

    private sealed record ThongBaoLoiResponse(string Message);
}

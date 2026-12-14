using System.Net.Http.Headers;
using NhanSuMoi.HopDong;
namespace DuAn.Api.UngDung;

/// <summary>Tra cứu Nhân sự qua HTTP với danh tính người dùng và khóa riêng của Dự án.</summary>
public sealed class NhanSuClient(HttpClient http, IHttpContextAccessor nguCanh, IConfiguration cauHinh)
{
    /// <summary>Xác nhận tất cả hồ sơ được yêu cầu đang hoạt động.</summary>
    public async Task<NhanSuDuAnResponse[]> TraCuuAsync(Guid[] ids, CancellationToken huy)
    {
        var danhSach = await GuiAsync<NhanSuDuAnResponse[]>("tra-cuu", ids.Distinct().ToArray(), huy);
        if (danhSach.Length != ids.Distinct().Count()) throw new LoiNghiepVuException(422, "Có hồ sơ nhân viên không tồn tại hoặc đã ngừng hoạt động.");
        return danhSach;
    }

    /// <summary>Tra cứu danh sách đã loại thành viên hiện tại trước khi phân trang.</summary>
    public Task<TimNhanSuDuAnResponse> TimKiemAsync(TimNhanSuDuAnRequest yeuCau, CancellationToken huy) =>
        GuiAsync<TimNhanSuDuAnResponse>("tim-kiem", yeuCau, huy);

    /// <summary>Gửi yêu cầu có thời hạn; trả lỗi phụ thuộc rõ ràng, không dùng DB hoặc hồ sơ mặc định.</summary>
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

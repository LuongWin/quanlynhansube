using System.Net.Http.Headers;
using NhanSuMoi.HopDong;
namespace ThongBao.Api.UngDung;

/// <summary>Gọi API nguồn với JWT người thao tác và khóa nội bộ, không truy cập DB service khác.</summary>
public sealed class NguoiNhanClient(HttpClient http, IHttpContextAccessor nguCanh, IConfiguration cauHinh)
{
    /// <summary>Nhân sự xác nhận danh tính; dự án tự xác định quyền và nhóm thành viên của mình.</summary>
    public async Task<NguoiNhanThongBaoResponse> PhanGiaiAsync(int loai, Guid[] ids, CancellationToken huy)
    {
        var nhanSu = await GoiAsync("NhanSuUrl", new(loai == 3 ? 0 : loai, loai == 3 ? [] : ids), huy);
        if (loai != 3) return nhanSu;
        var duAn = await GoiAsync("DuAnUrl", new(3, ids), huy);
        if (duAn.NguoiGuiId != nhanSu.NguoiGuiId) throw new LoiNghiepVuException(503, "Danh tính giữa các service không khớp.");
        return nhanSu with { NguoiNhanIds = duAn.NguoiNhanIds };
    }

    /// <summary>Chuyển tiếp danh tính và giữ đúng lỗi quyền/validation từ nguồn, không tự retry thao tác gửi tin.</summary>
    private async Task<NguoiNhanThongBaoResponse> GoiAsync(string tenUrl, PhanGiaiThongBaoRequest noiDung, CancellationToken huy)
    {
        var url = cauHinh["LienService:" + tenUrl] ?? throw new LoiNghiepVuException(503, "Chưa cấu hình service nguồn.");
        using var yeuCau = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(url), "noi-bo/thong-bao/nguoi-nhan"));
        var goc = nguCanh.HttpContext!.Request;
        var token = goc.Headers.Authorization.ToString();
        if (string.IsNullOrEmpty(token)) token = "Bearer " + goc.Cookies["AccessToken"];
        yeuCau.Headers.Authorization = AuthenticationHeaderValue.Parse(token);
        yeuCau.Headers.Add("X-Khoa-Dich-Vu", cauHinh["LienService:KhoaThongBao"] ??
            throw new LoiNghiepVuException(503, "Chưa cấu hình khóa Thông báo."));
        yeuCau.Content = JsonContent.Create(noiDung);
        try
        {
            using var traLoi = await http.SendAsync(yeuCau, huy);
            var ma = (int)traLoi.StatusCode;
            if (ma == 401) throw new LoiNghiepVuException(401, "Phiên đăng nhập không còn hợp lệ.");
            if (ma == 403) throw new LoiNghiepVuException(403, "Bạn không có quyền gửi tới phạm vi đã chọn.");
            if (ma is 400 or 422) throw new LoiNghiepVuException(ma, "Đối tượng không hợp lệ, không tồn tại hoặc không còn hoạt động.");
            if (!traLoi.IsSuccessStatusCode) throw new LoiNghiepVuException(503, "Không xác nhận được người nhận từ service nguồn.");
            return await traLoi.Content.ReadFromJsonAsync<NguoiNhanThongBaoResponse>(huy) ??
                throw new LoiNghiepVuException(503, "Dữ liệu người nhận không hợp lệ.");
        }
        catch (HttpRequestException) { throw new LoiNghiepVuException(503, "Service nguồn tạm thời không sẵn sàng."); }
        catch (TaskCanceledException) when (!huy.IsCancellationRequested)
        { throw new LoiNghiepVuException(504, "Hết thời gian chờ xác nhận người nhận."); }
    }
}

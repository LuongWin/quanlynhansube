using System.Text.Json;
using System.Text.Json.Nodes;

internal static class TaiLieuApi
{
    private record DichVu(string Cum, string TienTo, string Ten)
    {
        public string Ma => Cum.ToLowerInvariant();
    }

    private static readonly DichVu[] DanhSach =
    [
        new("NhanSu", "nhan-su", "Nhân sự"),
        new("NghiPhep", "nghi-phep", "Nghỉ phép"),
        new("DuAn", "du-an", "Dự án và công việc"),
        new("ThongBao", "thong-bao", "Thông báo và trò chuyện")
    ];

    public static void DangKy(IServiceCollection services, IConfiguration config)
    {
        foreach (var dv in DanhSach)
        {
            services.AddHttpClient("swagger-" + dv.Ma, client =>
            {
                client.BaseAddress = new Uri(config[$"ReverseProxy:Clusters:{dv.Cum}:Destinations:chinh:Address"]!);
                client.Timeout = TimeSpan.FromSeconds(5);
            }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AllowAutoRedirect = false, UseCookies = false
            });
        }
    }

    public static void AnhXa(WebApplication app)
    {
        app.UseSwaggerUI(ui =>
        {
            ui.DocumentTitle = "HRM • Tài liệu API";
            ui.EnableFilter();
            ui.DisplayRequestDuration();
            ui.DefaultModelsExpandDepth(-1);
            foreach (var dv in DanhSach)
                ui.SwaggerEndpoint($"./{dv.Ma}/swagger.json", dv.Ten);
        });
        foreach (var dv in DanhSach)
            app.MapGet($"/swagger/{dv.Ma}/swagger.json",
                (IHttpClientFactory factory, CancellationToken ct) => LayTaiLieu(factory, dv, ct));
    }

    private static async Task<IResult> LayTaiLieu(IHttpClientFactory factory, DichVu dv, CancellationToken ct)
    {
        using var client = factory.CreateClient("swagger-" + dv.Ma);
        try
        {
            JsonObject? doc = null;
            for (var lan = 0; lan < 2; lan++)
            {
                try
                {
                    doc = await client.GetFromJsonAsync<JsonObject>("/swagger/v1/swagger.json", ct);
                    break;
                }
                catch (HttpRequestException ex) when (lan == 0 && (ex.StatusCode is null || (int)ex.StatusCode >= 500))
                {
                    await Task.Delay(200, ct);
                }
            }
            if (doc?["paths"] is not JsonObject paths || doc["info"] is not JsonObject info ||
                doc["components"] is not JsonObject components)
                return Results.Problem("Tài liệu OpenAPI không hợp lệ.", statusCode: 502);

            // Chỉ hiển thị các đường dẫn mà trình duyệt có thể gọi qua Gateway.
            var congKhai = new JsonObject();
            foreach (var (path, methods) in paths)
            {
                var url = path switch
                {
                    "/health/ready" => "/health/" + dv.Ma,
                    "/api/tep-tin" or "/api/tep-tin/{id}" => "/api/" + dv.TienTo + path[4..],
                    _ when path.StartsWith("/api/", StringComparison.Ordinal) => path,
                    _ => null
                };
                if (url is null || methods is not JsonObject operations) continue;
                foreach (var (method, node) in operations)
                {
                    if (node is not JsonObject op) continue;
                    if (path == "/health/ready" || (path == "/api/chuc-vu" && method == "get") ||
                        path is "/api/xac-thuc/dang-nhap" or "/api/xac-thuc/dang-nhap-google"
                            or "/api/xac-thuc/lam-moi-token" or "/api/xac-thuc/quen-mat-khau"
                            or "/api/xac-thuc/dat-lai-mat-khau")
                        op["security"] = new JsonArray();
                }
                congKhai[url] = operations.DeepClone();
            }
            doc["paths"] = congKhai;
            info["title"] = "HRM • " + dv.Ten;
            info["description"] = "Các API qua Gateway. Đăng nhập tại Nhân sự, sao chép accessToken và dán vào Authorize của dịch vụ cần thử. Chỉ nhập token, bỏ tiền tố Bearer.";
            doc["servers"] = JsonNode.Parse("""[{"url":"/","description":"API Gateway"}]""");
            components["securitySchemes"] = JsonNode.Parse("""{"Bearer":{"type":"http","scheme":"bearer","bearerFormat":"JWT"}}""");
            doc["security"] = JsonNode.Parse("""[{"Bearer":[]}]""");
            return Results.Json(doc);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return Results.Problem($"Hết thời gian tải tài liệu {dv.Ten}.", statusCode: 504);
        }
        catch (HttpRequestException)
        {
            return Results.Problem($"Chưa tải được tài liệu {dv.Ten}. Kiểm tra dịch vụ và cấu hình Swagger.", statusCode: 503);
        }
        catch (JsonException)
        {
            return Results.Problem($"OpenAPI của {dv.Ten} không hợp lệ.", statusCode: 502);
        }
    }
}

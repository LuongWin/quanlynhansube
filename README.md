# Quản lý nhân sự — Backend

## Swagger qua API Gateway

Mở [Swagger UI](http://localhost:5214/swagger) sau khi Docker khởi động. Nếu máy còn dùng image Gateway cũ và bốn service đã chạy, cập nhật riêng bằng `docker compose up -d --build --no-deps --wait gateway`.

Chọn dịch vụ ở **Select a definition** để xem [Nhân sự](http://localhost:5214/swagger/nhansu/swagger.json), [Nghỉ phép](http://localhost:5214/swagger/nghiphep/swagger.json), [Dự án](http://localhost:5214/swagger/duan/swagger.json) hoặc [Thông báo](http://localhost:5214/swagger/thongbao/swagger.json). Gateway lấy OpenAPI trực tiếp từ dịch vụ tương ứng. Các tệp đầy đủ dùng để nộp nằm trong [TaiLieu-Doc/OpenAPI](TaiLieu-Doc/OpenAPI).

Để thử API cần quyền, chọn Nhân sự, mở `POST /api/xac-thuc/dang-nhap`, chọn **Try it out**, điền tài khoản thử và chọn **Execute**. Sao chép riêng giá trị accessToken, chọn dịch vụ cần thử và dán vào **Authorize**. Dùng GET để minh họa. Che token, mật khẩu và dữ liệu cá nhân khi chụp màn hình.

Swagger UI chỉ liệt kê thao tác đi qua Gateway. Đường dẫn tệp cá nhân được thêm tiền tố phân hệ và health/ready được ánh xạ sang health/{service}. Các route nội bộ và health trực tiếp vẫn nằm trong đặc tả riêng. Compose cục bộ bật `Swagger__Enabled` cho Gateway và chạy các API ở Development. Đặt `Swagger__Enabled=false` để tắt giao diện và các đặc tả tại Gateway.

Backend hiện chạy bằng bốn service Nhân sự, Nghỉ phép, Dự án/công việc, Thông báo và Gateway trong [`src/DichVu`](src/DichVu). Mã backend nguyên khối cũ đã được bỏ khỏi cây nguồn hiện tại; có thể tra cứu trong lịch sử Git và tag `ban-nen-chay-on`.

## Chạy trên máy mới

Cần PowerShell 7 và Docker Desktop ở chế độ Linux containers. Tại thư mục gốc dự án:

```powershell
./Scripts/KhoiTaoMoiTruong.ps1
./Scripts/KhoiTaoBonService.ps1 -ChiTaoCauHinh
docker compose up -d --build --wait --wait-timeout 600
```

Hai script tạo mật khẩu và cấu hình riêng cho máy. Các tệp `.env`, `.env.bon-service`, `appsettings.Development.json` và dữ liệu trong `KiemTraChay` được Git bỏ qua. Không đưa những tệp này lên Git. Trên máy đã có dữ liệu, giữ nguyên cấu hình hiện có; xem [hướng dẫn chạy Docker](TaiLieu-Doc/ChayDocker.md) và [hướng dẫn bốn service](TaiLieu-Doc/HuongDanBonService.md) trước khi khởi tạo lại.

Gateway: `http://localhost:5214`; giao diện từ repo `quanlynhanfe`: `http://localhost:4200`. Để kiểm tra mã nguồn bằng .NET SDK 8:

```powershell
dotnet restore src/DichVu/BonService.sln
dotnet build src/DichVu/BonService.sln --no-restore
```

Các Dockerfile và `docker-compose.yml` chỉ dùng mã trong `src/DichVu`. Tài liệu cũ trỏ vào `src/Backend` mô tả bản nguyên khối lịch sử và không còn là lệnh chạy dự án hiện tại.

## Làm việc qua Git

Cập nhật `main`, tạo nhánh theo công việc, commit và mở Pull Request. Không đẩy mật khẩu, token, `.env`, bản sao lưu database, tệp tải lên, `bin/` hoặc `obj/`.

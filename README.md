# Quản lý nhân sự — Backend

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

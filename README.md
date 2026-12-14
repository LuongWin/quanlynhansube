# Quản lý nhân sự — Backend

> **Cập nhật 14/12/2026:** đã tạo Gateway, bốn API/database riêng và chuyển Nhân sự, Nghỉ phép, Dự án/công việc. Dùng [hướng dẫn chạy bốn service](TaiLieu-Doc/HuongDanBonService.md) cho mã mới và xem [kết quả Dự án/công việc](TaiLieu-Doc/KetQuaTachDuAnCongViec.md). Các lệnh và trạng thái bên dưới mô tả **bản nền nguyên khối trước khi tách**, được giữ để đối chiếu; không chạy API nền cổng 5214 đồng thời với Gateway.

Bản nền dự án mới của nhóm 4 người, kế thừa mã nguồn HRM. Backend hiện vẫn dùng một API và database nền; **chưa tách 4 service**. Kiến trúc đích gồm Nhân sự, Nghỉ phép, Dự án và công việc, Thông báo, cùng API Gateway.

Bản phân chia đã đối chiếu code/database và thứ tự triển khai nằm tại [Phân chia bốn service](TaiLieu-Doc/PhanChiaBonService.md). Tài liệu ghi rõ phần đã rà soát và các bước triển khai còn lại.

## Chuẩn bị trên từng máy

Cần Git, .NET SDK 8 và runtime ASP.NET Core 8, PowerShell 7, Docker Desktop chạy Linux containers. Clone BE và repo `quanlynhanfe` thành hai thư mục cạnh nhau. Mỗi máy tự tạo dữ liệu và mật khẩu; không sao chép `.env` hoặc database của người khác.

Tại thư mục gốc BE, chạy bằng PowerShell:

```powershell
./Scripts/KhoiTaoMoiTruong.ps1
docker compose up -d --wait
dotnet restore src/Backend/QuanLyNhanSuHRM.sln
dotnet build src/Backend/QuanLyNhanSuHRM.sln --no-restore
Set-Location src/Backend/HRM.Api
dotnet run --launch-profile http
```

Script sinh mật khẩu/khóa ngẫu nhiên, tạo `.env`, `appsettings.Development.json` và `turnserver.local.conf`. Chạy lại không đổi cấu hình đã tạo. Cấu hình Development cũ được sao lưu vào `KiemTraChay/` trước khi tạo mới. Không commit các file local này.

Để chạy giao diện, mở terminal thứ hai tại thư mục `quanlynhanfe`, chạy `npm ci` rồi `npm start`. FE dùng cổng `4200`, API dùng cổng `5214`; hai địa chỉ này đã được cấu hình CORS cho nhau.

API: `http://localhost:5214`; Swagger: `http://localhost:5214/swagger`. Khi khởi động, API tự chạy migration và seed; cấu hình mới dùng database `NhanSuMoiNen`. Tài khoản demo được seed là `admin` / `Admin@123`, chỉ phục vụ phát triển cục bộ.

| Thành phần | Địa chỉ trên máy |
| --- | --- |
| SQL Server | `127.0.0.1,14335` |
| Redis | `127.0.0.1:6381` |
| RabbitMQ | `127.0.0.1:5673` |
| RabbitMQ quản trị | `http://127.0.0.1:15674`, tài khoản `nhansu`, mật khẩu trong `.env` |

Compose dùng project `nhansu-moi` và volume riêng. Nếu cổng bị chiếm, đổi đồng thời cổng trong Compose và cấu hình Development. `docker compose stop` dừng container và giữ dữ liệu. Không dùng `down -v` nếu muốn giữ dữ liệu.

SQL Server, Redis và RabbitMQ đều có healthcheck. Lệnh `docker compose up -d --wait` chỉ hoàn tất khi cả ba sẵn sàng. Xem trạng thái bằng `docker compose ps`. Backend chạy migration và seed khi khởi động; đã xác nhận database `NhanSuMoiNen` được tạo, tài khoản demo đăng nhập được và dữ liệu mẫu có sẵn.

Compose hiện chỉ khởi động hạ tầng; BE và FE chạy bằng SDK/Node. Đóng gói toàn bộ 4 service và Gateway thuộc giai đoạn sau. Coturn là chức năng cũ tùy chọn: `docker compose --profile cuoc-goi up -d`; chưa kiểm chứng cuộc gọi khác máy. Google OAuth, SMTP và sao lưu tự động chưa cấu hình cho dự án mới. Các script/tài liệu cũ có thể mô tả máy và chức năng của base trước; dùng README này để chạy bản mới.

## Làm việc qua Git

Mỗi người cấu hình đúng tên/email, cập nhật `main`, tạo nhánh theo công việc, commit và mở Pull Request. Không đẩy mật khẩu, token, `.env`, backup database, file upload, `bin/`, `obj/` hay thư viện tải về. Giữ migration và cấu hình mẫu trong Git.

## Trạng thái

## Kiểm tra bản nền trước khi tách service

Chạy API trước, sau đó từ thư mục gốc backend có thể kiểm tra các luồng qua HTTP:

```powershell
pwsh -NoProfile -File ./Scripts/KiemTraNen.ps1
```

Kịch bản tạo dữ liệu thử có mã `KN...` trong database hiện tại và lưu báo cáo cùng thông tin tài khoản thử trong thư mục local bị Git bỏ qua `KiemTraChay/`. Dùng database phát triển riêng; không chạy trên dữ liệu thật. Kết quả kiểm tra và các giới hạn đã biết được ghi tại [TaiLieu-Doc/BaoCaoKiemThuNen.md](TaiLieu-Doc/BaoCaoKiemThuNen.md).

Đây vẫn là một backend, một database HRM nền. API Gateway và bốn bounded service là giai đoạn tiếp theo; chưa triển khai trong repo này.

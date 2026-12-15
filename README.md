Tải file/ảnh: [hướng dẫn dùng chung cho bốn service](TaiLieu-Doc/TaiLenTepDungChung.md).

# Quản lý nhân sự — Backend

> **Chạy dự án bằng Docker.** Mở Docker Desktop ở chế độ Linux containers rồi chạy `./Scripts/ChayDocker.ps1` hoặc lệnh Compose bên dưới. Backend, SQL Server, Redis, RabbitMQ và ClamAV chạy trong Docker. Máy khác không cần cài SQL Server hay .NET riêng. Xem [hướng dẫn chạy Docker](TaiLieu-Doc/ChayDocker.md). Máy hiện tại đã chuyển dữ liệu mới nhất từ Windows về Docker và giữ bản sao lưu hai phía.
>
> **Cập nhật 15/12/2026:** cả bốn nghiệp vụ Nhân sự, Nghỉ phép, Dự án/công việc và Thông báo cùng Gateway đã đóng gói bằng `Dockerfile` riêng từng service trong `docker-compose.yml` mặc định. Từ clone sạch chỉ cần chạy 1 lệnh:
>
> ```powershell
> docker compose up -d --wait --wait-timeout 600
> ```
>
> (Hoặc chạy trước `Scripts/KhoiTaoMoiTruong.ps1` và `Scripts/KhoiTaoBonService.ps1 -ChiTaoCauHinh` nếu muốn sinh bộ mật khẩu riêng cho máy local.) Xem thêm [hướng dẫn chạy bốn service](TaiLieu-Doc/HuongDanBonService.md) và [kết quả Thông báo](TaiLieu-Doc/KetQuaTachThongBao.md). Nội dung nguyên khối bên dưới được giữ để đối chiếu; không chạy API nền cổng 5214 đồng thời với Gateway.

> **Lưu ý bản đang sửa ngày 15/12/2026.** Code Dự án hiện có lỗi CS0535 do chưa triển khai đủ hàm trong `DuAnService`. Máy hiện tại chạy bằng bộ image đã kiểm tra hoạt động. Để chạy cùng phiên bản trên máy khác, dùng bộ `Backups/BoDockerChayOn-20261215/` và làm theo `HUONG-DAN.md` trong bộ đó. Bộ này được Git bỏ qua nên cần chuyển riêng. Lệnh `--build` hoặc máy clone sạch chưa có image sẽ cần code Dự án được hoàn thiện trước.

Luồng [Nghỉ phép – Thông báo](TaiLieu-Doc/LuongNghiPhepThongBao.md) đã có PENDING/COMPLETED, xác nhận qua RabbitMQ, API tra cứu và thử lại khi mất kết quả. Xem tài liệu này để demo lỗi giữa chừng và đối chiếu số liệu kiểm thử.

[Rà soát logic cũ–mới ngày 15/12/2026](TaiLieu-Doc/RaSoatLogicCuMoiBonService.md) phân biệt phần nên giữ khi tách service, các lệch nghiệp vụ cần xử lý và ma trận quyền/trạng thái cần chốt; chưa tự động thay đổi logic theo kết quả rà soát.

Bản nền ban đầu của dự án mới dành cho nhóm 4 người kế thừa mã nguồn HRM. Bản nền nguyên khối nằm trong src/Backend; bản đang phát triển theo bốn service nằm trong src/DichVu.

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

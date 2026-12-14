# Chạy Gateway và bốn API — mốc chuyển Nhân sự

Cập nhật 14/12/2026. Đã chuyển đăng nhập, tài khoản, hồ sơ, phòng ban, chức vụ và cấu hình tổ chức sang API Nhân sự; đã chuyển nộp/duyệt/từ chối/hủy đơn và lịch sử sang API Nghỉ phép. Dự án và Thông báo còn là khung, route nghiệp vụ trả 501. Bản nền nguyên khối vẫn ở `src/Backend/` và tag `ban-nen-chay-on`.

## Dựng bằng Docker

Cần Git, PowerShell 7 và Docker Desktop đang chạy Linux containers. Clone BE/FE cạnh nhau. Từ gốc BE:

```powershell
pwsh -NoProfile -File ./Scripts/KhoiTaoMoiTruong.ps1
docker compose up -d --wait --wait-timeout 180
pwsh -NoProfile -File ./Scripts/KhoiTaoBonService.ps1
docker compose --env-file .env.bon-service -f docker-compose.yml -f docker-compose.bon-service.yml up -d --build --wait --wait-timeout 180
```

Script đầu tạo mật khẩu hạ tầng; script tiếp theo sinh khóa JWT riêng, tám SQL login (bốn API, bốn migration), tạo DB nếu thiếu và cấu hình local. Chạy lại giữ mật khẩu. Nếu volume còn dữ liệu thì giữ cấu hình local tương ứng. Không sao chép `.env` hoặc DB của thành viên khác.

Compose chạy bốn container migration một lần, seed Nhân sự, rồi khởi động bốn API và Gateway. Tài khoản API chỉ đọc/ghi DB của mình; tài khoản migration có quyền triển khai trên đúng DB đó. Chỉ Gateway mở cổng API ra host. Không chạy bản SDK/API nguyên khối cổng 5214 cùng Gateway Docker.

Tại repo FE:

```powershell
npm ci
npm start
```

Mở **http://localhost:4200**, demo **admin / Admin@123** (chỉ phát triển). FE gọi **http://localhost:5214/api** qua Gateway. `chiNhanSu: true` vẫn giữ chế độ chuyển từng phần (không gọi dashboard/SignalR chưa có); `moNghiPhep: true` mở trang Đơn từ. Muốn thử nộp đơn, tạo nhân viên có quản lý trực tiếp hoặc trưởng phòng hợp lệ; tài khoản admin seed chưa có người duyệt nên không dùng làm người nộp mẫu.

## Dữ liệu và cấu hình

| API | Database | Trạng thái |
| --- | --- | --- |
| Nhân sự | `NhanSuMoiNhanSu` | 9 bảng ứng dụng + 3 bảng MassTransit + lịch sử migration; seed demo riêng |
| Nghỉ phép | `NhanSuMoiNghiPhep` | DonTu, LichSuDonTu, ba bảng MassTransit và lịch sử migration; hai migration |
| Dự án | `NhanSuMoiDuAn` | Chỉ migration khởi tạo, chưa có bảng nghiệp vụ |
| Thông báo | `NhanSuMoiThongBao` | Chỉ migration khởi tạo, chưa có bảng nghiệp vụ |

Giữ `NhanSuMoiNen` để đối chiếu; đợt này không chuyển dữ liệu thử từ DB nền sang DB mới. Không chạy nguyên bộ 23 migration cũ trên bốn DB mới.

SQL Server local `127.0.0.1,14335`; Redis `127.0.0.1:6381`; RabbitMQ `127.0.0.1:5673`; quản trị RabbitMQ `http://127.0.0.1:15674`. Secrets nằm trong `.env`, `.env.bon-service`, `KiemTraChay/BonService/CauHinh.json` và các `appsettings.Development.json`; Git và Docker build context đều bỏ qua chúng. API container nhận secrets từ biến môi trường và không nhận mật khẩu migration.

Ảnh Nhân sự lưu volume `anh-nhan-su`; SQL/Redis/RabbitMQ giữ volume của môi trường dự án mới. Không dùng `down -v` để dừng thông thường.

## Health, log và kiểm tra

```powershell
docker compose --env-file .env.bon-service -f docker-compose.yml -f docker-compose.bon-service.yml ps -a
docker compose --env-file .env.bon-service -f docker-compose.yml -f docker-compose.bon-service.yml logs --tail 80 nhansu gateway
pwsh -NoProfile -File ./Scripts/KiemTraNhanSu.ps1
pwsh -NoProfile -File ./Scripts/KiemTraNghiPhep.ps1
```

Gateway: `/health/live`; `/health/nhansu`, `/health/nghiphep`, `/health/duan`, `/health/thongbao` đi tới probe DB từng API. Probe xác nhận HTTP/database, không thay thế kiểm tra toàn bộ bus/cache/nghiệp vụ. Script smoke tạo dữ liệu thử `KN...` trong DB Nhân sự; lưu kết quả local ở `KiemTraChay/KetQuaKiemTraNhanSu.json`. Không dùng trên dữ liệu thật.

Kịch bản Nghỉ phép tạo cả dữ liệu giả lập trong DB Nhân sự và DB Nghỉ phép, lưu kết quả tại `KiemTraChay/KetQuaKiemTraNghiPhep.json`. Sau khi chạy kịch bản đó, có thể thử ngắt riêng các phụ thuộc trên stack Docker phát triển:

```powershell
pwsh -NoProfile -File ./Scripts/KiemTraPhuThuocNghiPhep.ps1 -ThuNgatPhuThuoc
```

Script tạm dừng Nhân sự/RabbitMQ của project `nhansu-moi` và tự khôi phục trong `finally`; chỉ chạy khi không ai đang dùng môi trường này. Không chạy đồng thời với các bộ test khác. Kết quả nằm ở `KiemTraChay/KetQuaPhuThuocNghiPhep.json`; fixture/tokens ở `NghiPhepLocal.json` không commit.

Dừng các API Docker, giữ hạ tầng/dữ liệu:

```powershell
docker compose --env-file .env.bon-service -f docker-compose.yml -f docker-compose.bon-service.yml stop gateway nhansu nghiphep duan thongbao
```

## Debug bằng SDK

Cần .NET SDK/runtime ASP.NET Core 8; thử thực tế trên SDK 10.0.404 target net8.0. Sau khi chuẩn bị SQL/cấu hình và dừng API Docker:

```powershell
dotnet build src/DichVu/BonService.sln -m:1 /nodeReuse:false
pwsh -NoProfile -File ./Scripts/CapNhatDatabaseBonService.ps1
pwsh -NoProfile -File ./Scripts/ChayBonService.ps1
```

Gateway 5214; Nhân sự 5215; Nghỉ phép 5216; Dự án 5217; Thông báo 5218. Script chạy từ chối khi cổng bị chiếm. PID/log ở `KiemTraChay/BonService/`. Dừng đúng tiến trình SDK bằng `Scripts/DungBonService.ps1`; script xác minh đường dẫn DLL trước khi dừng.

Muốn tạo migration tiếp theo, vào `src/DichVu`, chạy `dotnet tool restore`, rồi `dotnet dotnet-ef migrations add TenMigration --project NhanSu.Api`. `dotnet-tools.json` ghim EF CLI 8.0.0. API thường không tự chạy migration; dùng script/container triển khai. Với Docker, rebuild và chạy lại lệnh Compose đầy đủ khi bổ sung migration.

## Cấu trúc và phạm vi

- `src/DichVu/BonService.sln`: solution năm API, không tham chiếu project nguyên khối.
- `NhanSu.Api/`: Controllers, UngDung, Mien, HaTang, DuLieu, Migrations. Giữ namespace HRM của base nhưng biên dịch mã riêng, bỏ entity/navigation xuyên biên.
- `NghiPhep.Api/`: xử lý đơn/lịch sử/outbox trên DB riêng. `HopDong.LienService/` chỉ chứa DTO và sự kiện, không chứa entity/repository.
- `docker-compose.bon-service.yml`, `docker/Dockerfile.DichVu`: đóng gói cùng Compose hạ tầng.
- [Kết quả kiểm chứng](KetQuaTachNhanSu.md); [bản chia dữ liệu/API](PhanChiaBonService.md).

Chưa chuyển Dự án/Thông báo, dashboard tổng hợp hoặc chat/cuộc gọi/chấm công/sao lưu. Chưa kiểm thử đầy đủ upload/Excel, SMTP/OAuth thật hay scan file trên Linux. Nghỉ phép đã tích hợp JWT/thu hồi token; khi mở hai API còn lại phải tích hợp tương tự và kiểm tra quyền theo tài nguyên.

`KhoiTaoBonService.ps1` bổ sung khóa nội bộ Nghỉ phép nếu chưa có, giữ khóa/mật khẩu đã tạo. Nếu cập nhật từ mốc Nhân sự, chạy lại script này rồi rebuild Compose. Nhân sự và Nghỉ phép nhận `LienService__KhoaNghiPhep`; riêng Nghỉ phép nhận `LienService__NhanSuUrl`. Gateway không proxy `/noi-bo/*`. Chỉ người có cả JWT hợp lệ và khóa service mới gọi được endpoint nội bộ.

Chi tiết quy tắc, idempotency, rowversion, lịch sử và giới hạn outbox: [kết quả chuyển Nghỉ phép](KetQuaTachNghiPhep.md).

Mỗi thành viên dùng danh tính Git của mình, làm việc trên nhánh và commit phần mình. Mốc `khung-bon-service-nhan-su` đã push GitHub; phần Nghỉ phép mới lưu cục bộ theo yêu cầu, chưa push.

# Chạy Gateway và bốn API — mốc Dự án và công việc

Cập nhật 14/12/2026. Nhân sự, Nghỉ phép, Dự án/công việc đã chạy API và database riêng. Thông báo còn là khung, route nghiệp vụ trả 501. Bản nền nguyên khối vẫn ở `src/Backend/` và tag `ban-nen-chay-on`.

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
| Dự án | `NhanSuMoiDuAn` | DuAn, ThanhVienDuAn, GiaoViec, TepDinhKem, LichSuDuAn, ba bảng MassTransit và lịch sử migration |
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

Chưa chuyển Thông báo, dashboard tổng hợp hoặc chat/cuộc gọi/chấm công/sao lưu. Chưa kiểm thử đầy đủ upload/Excel, SMTP/OAuth thật hay scan file trên Linux. Nghỉ phép và Dự án đã tích hợp JWT/thu hồi token; khi mở Thông báo phải tích hợp tương tự và kiểm tra quyền theo tài nguyên.

`KhoiTaoBonService.ps1` bổ sung khóa nội bộ Nghỉ phép nếu chưa có, giữ khóa/mật khẩu đã tạo. Nếu cập nhật từ mốc Nhân sự, chạy lại script này rồi rebuild Compose. Nhân sự và Nghỉ phép nhận `LienService__KhoaNghiPhep`; riêng Nghỉ phép nhận `LienService__NhanSuUrl`. Gateway không proxy `/noi-bo/*`. Chỉ người có cả JWT hợp lệ và khóa service mới gọi được endpoint nội bộ.

Chi tiết quy tắc, idempotency, rowversion, lịch sử và giới hạn outbox: [kết quả chuyển Nghỉ phép](KetQuaTachNghiPhep.md).

Mỗi thành viên dùng danh tính Git của mình, làm việc trên nhánh và commit phần mình. Mốc Nhân sự và Nghỉ phép đã push GitHub. Đợt Dự án/công việc lưu cục bộ theo yêu cầu.

## Dự án và công việc

Cập nhật từ mốc Nghỉ phép: chạy lại `Scripts/KhoiTaoBonService.ps1` để bổ sung khóa nội bộ Dự án, sau đó chạy lệnh Compose đầy đủ với `--build`. Script giữ các mật khẩu/khóa cũ. Nhân sự và Dự án nhận `LienService__KhoaDuAn`; Dự án nhận URL Nhân sự qua HTTP. Các API `/noi-bo/du-an/*` yêu cầu cả JWT lẫn khóa service và không được Gateway công khai.

FE bật `moDuAn: true` trong hai file môi trường; vẫn chạy cổng 4200. Luồng: tạo dự án → thêm thành viên → giao việc → nhận việc → nộp báo cáo → quản lý khác đánh giá 1–5 và đóng việc. Thành viên thường chỉ tự giao cho mình; PM/Team Lead hoặc quản trị được giao cho người khác. Quản lý được trả báo cáo về Đang làm qua API trạng thái. Không tự duyệt việc của mình. Không gỡ người tạo; không gỡ thành viên còn việc chưa đóng. Dự án tạm dừng/hoàn thành/hủy không nhận thao tác ghi công việc. Xóa dự án là xóa mềm, ẩn cả công việc nhưng giữ lịch sử.

Dự án công khai cho phép người đăng nhập xem dự án/thành viên/công việc dưới vai trò Viewer; không được ghi. Dự án riêng kiểm tra thành viên/người tạo/quản trị ở mọi endpoint đọc, bao gồm báo cáo và lịch sử. Tạo dự án, thêm thành viên và giao việc xác nhận hồ sơ hoạt động qua Nhân sự. Đọc và xử lý việc đã giao sử dụng snapshot/ID trong DB Dự án.

`Idempotency-Key` cho tạo dự án/việc: khóa tùy chọn, tối đa 128 ký tự; cùng người tạo và cùng payload trả cùng ID; đổi payload với khóa cũ trả 409. Gửi `If-Match: "<phienBan>"` khi sửa để phát hiện dữ liệu cũ. EF rowversion bảo vệ thao tác đồng thời kể cả khi client không gửi header. Lịch sử, dữ liệu và sự kiện lưu cùng transaction. Outbox gửi lại khi RabbitMQ trở lại; chưa có consumer Thông báo, chưa có thông báo/email đến người dùng ở mốc này.

```powershell
pwsh -NoProfile -File ./Scripts/KiemTraDuAn.ps1
pwsh -NoProfile -File ./Scripts/KiemTraPhuThuocDuAn.ps1 -ThuNgatPhuThuoc
```

Chạy bộ phụ thuộc sau bộ Dự án, trên môi trường phát triển không có người khác đang dùng. Script thử request đồng thời, quyền DB, ngắt Nhân sự/RabbitMQ và khôi phục trong `finally`. Kết quả và tài khoản thử chỉ lưu trong `KiemTraChay/`, không lên Git. Bảng TepDinhKem là metadata dự phòng; chưa mở API upload tệp công việc.

Chi tiết: [Kết quả tách Dự án và công việc](KetQuaTachDuAnCongViec.md).

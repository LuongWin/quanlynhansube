# Chạy Gateway và bốn API — mốc đủ bốn nghiệp vụ

Đợt phân quyền Phòng ban đã có [hướng dẫn sử dụng, kiểm thử và triển khai](HuongDanPhanQuyen.md) cùng [kết quả mốc D, E và lỗi còn tồn tại](KetQuaPhanQuyenMocDE.md). Backend và frontend của đợt này cần phát hành cùng nhau.

Cập nhật 14/12/2026. Nhân sự, Nghỉ phép, Dự án/công việc và Thông báo đã chạy API, database riêng. Thông báo nhận sự kiện, lưu hộp thư, hỗ trợ gửi tin và SignalR. Bản nền nguyên khối vẫn ở `src/Backend/` và tag `ban-nen-chay-on`.

## Dựng bằng Docker

Cần Git, PowerShell 7 và Docker Desktop đang chạy Linux containers. Clone BE/FE cạnh nhau. Từ gốc BE:

**Cách 1 — Chạy nhanh 1 lệnh từ clone sạch (tự khởi tạo 4 DB, 8 SQL login, migration, seed và 5 container API/Gateway):**

```powershell
docker compose up -d --build --wait --wait-timeout 180
```

**Cách 2 — Sinh bộ khóa/mật khẩu ngẫu nhiên riêng cho máy local rồi chạy:**

```powershell
pwsh -NoProfile -File ./Scripts/KhoiTaoMoiTruong.ps1
pwsh -NoProfile -File ./Scripts/KhoiTaoBonService.ps1 -ChiTaoCauHinh
docker compose up -d --build --wait --wait-timeout 180
```

Mỗi dịch vụ có `Dockerfile` riêng tại `src/DichVu/<TenDichVu>.Api/Dockerfile`. Container `khoi-tao-sql` chạy idempotent để tạo 4 database và 8 SQL login phân quyền tối thiểu (`api_*`, `migration_*`), sau đó 4 container `migration-*` chạy EF migration và seed Nhân sự trước khi khởi động 4 API và Gateway. Chỉ Gateway mở cổng API `5214` ra host; kiểm tra sức khỏe tại `GET http://localhost:5214/health` và `GET /health/{nhansu|nghiphep|duan|thongbao}`. Không chạy bản SDK/API nguyên khối cổng 5214 cùng Gateway Docker.

Tại repo FE:

```powershell
npm ci
npm start
```

Mở **http://localhost:4200**, demo **admin / Admin@123** (chỉ phát triển). FE gọi **http://localhost:5214/api** qua Gateway. `chiNhanSu: true` giữ dashboard tổng hợp và các nghiệp vụ ngoài phạm vi ở chế độ chờ; `moNghiPhep`, `moDuAn`, `moThongBao` mở ba phân hệ tương ứng, gồm SignalR Thông báo. Muốn thử nộp đơn, tạo nhân viên có quản lý trực tiếp hoặc trưởng phòng hợp lệ; tài khoản admin seed chưa có người duyệt nên không dùng làm người nộp mẫu.

## Dữ liệu và cấu hình

| API | Database | Trạng thái |
| --- | --- | --- |
| Nhân sự | `NhanSuMoiNhanSu` | 9 bảng ứng dụng + 3 bảng MassTransit + lịch sử migration; seed demo riêng |
| Nghỉ phép | `NhanSuMoiNghiPhep` | DonTu, LichSuDonTu, ba bảng MassTransit và lịch sử migration; hai migration |
| Dự án | `NhanSuMoiDuAn` | DuAn, ThanhVienDuAn, GiaoViec, TepDinhKem, LichSuDuAn, ba bảng MassTransit và lịch sử migration |
| Thông báo | `NhanSuMoiThongBao` | ThongBao, ThongBaoNguoiNhan, PhamViThongBao, SuKienDaXuLy, ba bảng MassTransit và lịch sử migration |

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
- Nghỉ phép, Dự án và Thông báo cùng bố cục: `Controllers/`, `UngDung/DTOs/`, `UngDung/Interfaces/` (gồm hợp đồng repository), `UngDung/Services/`, `Mien/`, `HaTang/Repositories/`, `HaTang/LienService/`, `DuLieu/`, `Migrations/`. Service giữ quy tắc và quyền; repository giữ truy vấn EF, không trả IQueryable ra service. `IDonViCongViec` lưu bằng cùng DbContext scoped với repository/outbox; không commit riêng trong từng repository. Consumer cũng dùng các hợp đồng này.
- `docker-compose.bon-service.yml`, `docker/Dockerfile.DichVu`: đóng gói cùng Compose hạ tầng.
- [Kết quả kiểm chứng](KetQuaTachNhanSu.md); [bản chia dữ liệu/API](PhanChiaBonService.md).

Giữ script dựng môi trường, migration, chạy/dừng và hồi quy trong `Scripts/`. Đã bỏ 15 script sửa tài liệu/chat một lần của base (các `append_*.py`, `fix_docs.py`, `fix-chat-errors.ps1`, `restart-backend.ps1`, `run_migration.ps1`); các script đó không thuộc quy trình dựng bốn service. Quy ước chú thích đã bỏ yêu cầu gắn summary cho mọi hàm.

Kiểm chứng refactor 15/12/2026: build thành công; 430 kiểm tra đạt gồm Nghỉ phép 67 + phụ thuộc 14, Dự án 93 + phụ thuộc 42, Thông báo 98 + phụ thuộc 41, tiến trình PENDING 37, SignalR 21 và nền sạch 17. OpenAPI ba API giống bản trước; EF xác nhận không đổi model DB. Đã sao lưu bốn DB rồi dọn fixture, giữ admin/danh mục. Kết quả chi tiết cục bộ: `KiemTraChay/KetQuaTachTang.json`. Không thay các chính sách nghiệp vụ còn chờ chốt trong báo cáo rà soát.

Chưa chuyển dashboard tổng hợp hoặc chat/cuộc gọi/chấm công/sao lưu. Chưa kiểm thử đầy đủ upload/Excel, SMTP/OAuth thật hay scan file trên Linux. Cả bốn API đều tích hợp xác thực; Nghỉ phép/Dự án/Thông báo kiểm tra JWT và cùng namespace thu hồi token của Nhân sự, kèm quyền tài nguyên.

`KhoiTaoBonService.ps1` bổ sung khóa nội bộ Nghỉ phép nếu chưa có, giữ khóa/mật khẩu đã tạo. Nếu cập nhật từ mốc Nhân sự, chạy lại script này rồi rebuild Compose. Nhân sự và Nghỉ phép nhận `LienService__KhoaNghiPhep`; riêng Nghỉ phép nhận `LienService__NhanSuUrl`. Gateway không proxy `/noi-bo/*`. Chỉ người có cả JWT hợp lệ và khóa service mới gọi được endpoint nội bộ.

Chi tiết quy tắc, idempotency, rowversion, lịch sử và giới hạn outbox: [kết quả chuyển Nghỉ phép](KetQuaTachNghiPhep.md).

Đã bổ sung [luồng Nghỉ phép – Thông báo có trạng thái chờ](LuongNghiPhepThongBao.md): mỗi thay đổi đơn lưu PENDING cùng outbox, chuyển COMPLETED sau xác nhận bền từ Thông báo. API tra cứu/thử lại và nút Tiến trình thông báo trên FE cho phép kiểm tra sau lỗi. Cập nhật cả Nghỉ phép và Thông báo bằng Compose đầy đủ với `--build` để chạy migration `ThemTienTrinhThongBao` và dựng queue xác nhận.

Mỗi thành viên dùng danh tính Git của mình, làm việc trên nhánh và commit phần mình. Các mốc Nhân sự, Nghỉ phép, Dự án/công việc và Thông báo đã push GitHub. Kiểm tra sau dọn và phần còn thiếu so với đề bài: [DoiChieuDeBaiBonService.md](DoiChieuDeBaiBonService.md).

## Dự án và công việc

Cập nhật từ mốc Nghỉ phép: chạy lại `Scripts/KhoiTaoBonService.ps1` để bổ sung khóa nội bộ Dự án, sau đó chạy lệnh Compose đầy đủ với `--build`. Script giữ các mật khẩu/khóa cũ. Nhân sự và Dự án nhận `LienService__KhoaDuAn`; Dự án nhận URL Nhân sự qua HTTP. Các API `/noi-bo/du-an/*` yêu cầu cả JWT lẫn khóa service và không được Gateway công khai.

FE bật `moDuAn: true` trong hai file môi trường; vẫn chạy cổng 4200. Luồng: tạo dự án → thêm thành viên → giao việc → nhận việc → nộp báo cáo → quản lý khác đánh giá 1–5 và đóng việc. Thành viên thường chỉ tự giao cho mình; PM/Team Lead hoặc quản trị được giao cho người khác. Quản lý được trả báo cáo về Đang làm qua API trạng thái. Không tự duyệt việc của mình. Không gỡ người tạo; không gỡ thành viên còn việc chưa đóng. Dự án tạm dừng/hoàn thành/hủy không nhận thao tác ghi công việc. Xóa dự án là xóa mềm, ẩn cả công việc nhưng giữ lịch sử.

Dự án công khai cho phép người đăng nhập xem dự án/thành viên/công việc dưới vai trò Viewer; không được ghi. Dự án riêng kiểm tra thành viên/người tạo/quản trị ở mọi endpoint đọc, bao gồm báo cáo và lịch sử. Tạo dự án, thêm thành viên và giao việc xác nhận hồ sơ hoạt động qua Nhân sự. Đọc và xử lý việc đã giao sử dụng snapshot/ID trong DB Dự án.

`Idempotency-Key` cho tạo dự án/việc: khóa tùy chọn, tối đa 128 ký tự; cùng người tạo và cùng payload trả cùng ID; đổi payload với khóa cũ trả 409. Gửi `If-Match: "<phienBan>"` khi sửa để phát hiện dữ liệu cũ. EF rowversion bảo vệ thao tác đồng thời kể cả khi client không gửi header. Lịch sử, dữ liệu và sự kiện lưu cùng transaction. Outbox gửi lại khi RabbitMQ trở lại; Thông báo đã có consumer lưu hộp thư và SignalR. Email/SMTP chưa triển khai trong mốc này.

```powershell
pwsh -NoProfile -File ./Scripts/KiemTraDuAn.ps1
pwsh -NoProfile -File ./Scripts/KiemTraPhuThuocDuAn.ps1 -ThuNgatPhuThuoc
```

Chạy bộ phụ thuộc sau bộ Dự án, trên môi trường phát triển không có người khác đang dùng. Script thử request đồng thời, quyền DB, ngắt Nhân sự/RabbitMQ và khôi phục trong `finally`. Kết quả và tài khoản thử chỉ lưu trong `KiemTraChay/`, không lên Git. Bảng TepDinhKem là metadata dự phòng; chưa mở API upload tệp công việc.

Chi tiết: [Kết quả tách Dự án và công việc](KetQuaTachDuAnCongViec.md).

## Thông báo

Cập nhật từ mốc Dự án: chạy lại `Scripts/KhoiTaoBonService.ps1`, rồi chạy lệnh Compose đầy đủ với `--build`. Script bổ sung khóa `KhoaNoiBoThongBao` và giữ khóa/mật khẩu cũ. Nhân sự, Dự án và Thông báo nhận `LienService__KhoaThongBao`; Thông báo nhận URL Nhân sự/Dự án. Gateway không mở `/noi-bo/*`.

FE bật `moThongBao: true` để mở hộp thư/chuông/dòng thời gian. Giữ `chiNhanSu: true` để dashboard tổng hợp và các chức năng ngoài bốn service tiếp tục chờ triển khai. Thông báo không ghi trực tiếp vào database khác. Tin thủ công được nguồn xác định người nhận: công ty chỉ ADMIN/DIRECTOR; phòng ban do quản trị hoặc trưởng phòng đó; dự án do quản trị/PM/Team Lead của mọi dự án được chọn; cá nhân do quản trị hoặc trưởng phòng quản lý người đó. Hồ sơ người gửi phải đang hoạt động. Mỗi tin giới hạn 10000 người nhận và tối đa 200 đối tượng chọn; FE hiện có lựa chọn công ty/phòng ban/dự án.

Hộp thư và timeline chỉ chứa tin đã nhận hoặc tự gửi. Người nhận được chụp tại thời điểm gửi, nên đọc tin cũ không cần nguồn online. Gửi nhiều phòng/dự án vẫn lưu đủ phạm vi và chỉ tạo một hộp thư cho mỗi người. Đánh dấu đọc chỉ nhận ID hộp thư của chính người dùng; gọi lặp không đổi ngày đọc đầu tiên. Hỗ trợ Idempotency-Key cho gửi tin, cùng khóa/cùng người/cùng payload trả cùng ID; khác payload trả 409.

Ba hàng đợi `nhansu-moi-thongbao-nhansu`, `nhansu-moi-thongbao-nghiphep`, `nhansu-moi-thongbao-duan` lưu bền trên RabbitMQ. Consumer có retry giới hạn, inbox/outbox EF cùng transaction; thêm SuKienDaXuLy theo MaSuKien nghiệp vụ để chống trùng cả khi MessageId thay đổi. Tin lỗi sau retry chuyển sang queue `_error`; cần kiểm tra nguyên nhân và đưa lại đúng sự kiện sau khi sửa, không xóa/purge hàng đợi khi còn sự kiện chưa xử lý.

Sự kiện hiển thị đi qua outbox tới queue `nhansu-moi-thongbao-hienthi` sau khi hộp thư commit. SignalR `/thongbaohub` yêu cầu đăng nhập; client không tự chọn nhóm người khác. Trước khi phát tới kết nối hiện tại, service kiểm tra thời hạn và blacklist token, ngắt kết nối đã thu hồi. SignalR chỉ gửi ID; FE tải lại dữ liệu/số đếm từ DB. Người dùng offline xem lại qua hộp thư khi đăng nhập; kết nối lại không cần phát lại mọi tín hiệu cũ.

```powershell
pwsh -NoProfile -File ./Scripts/KiemTraThongBao.ps1
pwsh -NoProfile -File ./Scripts/KiemTraPhuThuocThongBao.ps1 -ThuNgatPhuThuoc
node ./Scripts/KiemTraSignalRThongBao.cjs
```

Bộ SignalR cần repo FE cạnh repo BE và đã chạy `npm ci` để dùng đúng thư viện hiện có. Bộ phụ thuộc dừng tạm service nguồn/Thông báo/RabbitMQ và tự khôi phục trong `finally`; chạy riêng trên stack phát triển. Fixture, token và kết quả chỉ ở KiemTraChay. Bộ phụ thuộc cố ý phát một sự kiện phiên bản 99 để xác nhận hàng đợi lỗi, đây là dữ liệu kiểm thử.

Đã kiểm tra một instance Thông báo. Khi scale nhiều instance cần thiết kế backplane và chia sẻ trạng thái kết nối; hộp thư SQL vẫn là dữ liệu chuẩn. SMTP/email và push ngoài trình duyệt chưa cấu hình. Sự kiện chỉ bắt đầu được giữ cho Thông báo sau khi topology hàng đợi đã được dựng; dữ liệu thử của các mốc trước không tự tạo lại hộp thư.

Chi tiết kiểm chứng và mốc Git: [Kết quả tách Thông báo](KetQuaTachThongBao.md).

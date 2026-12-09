# Báo cáo kiểm thử bản nền

Ngày kiểm tra: 09/12/2026  
Phạm vi: backend và frontend HRM trước khi tách bốn service.  
Môi trường: Windows, SQL Server 2022, Redis 7, RabbitMQ 3.13, .NET 8, Angular 17; API `http://localhost:5214`, FE `http://localhost:4200`.

## Kết quả

- Ba container SQL Server, Redis và RabbitMQ chạy healthy. Xác thực SQL, Redis `PING` và RabbitMQ thành công.
- Backend build solution từ clone sạch thành công: 0 lỗi, 18 cảnh báo có sẵn (nullable reference, thuộc tính `DuAn.NguoiTaoId` che khuất thuộc tính lớp cha và gọi `BuildServiceProvider` trong `Program.cs`).
- API khởi động được, tự áp dụng migration và seed database mới `NhanSuMoiNen`. Tài khoản demo `admin` đăng nhập được.
- Frontend build Angular thành công. Đã đăng nhập giao diện tại cổng `4200` và tải danh sách phòng ban từ API; CORS hoạt động.
- Kịch bản `Scripts/KiemTraNen.ps1`: **43/43 kiểm tra đạt**.

Kịch bản API tạo dữ liệu riêng có mã ngẫu nhiên `KN...`, rồi kiểm tra đăng nhập và định danh nhân viên, quyền xem danh sách tài khoản/tạo phòng ban, hồ sơ cá nhân, tạo và duyệt/hủy đơn nghỉ, tạo dự án/thành viên, giao/nhận/nộp/duyệt công việc, gửi thông báo phòng ban/toàn công ty, hộp thư và trạng thái đã đọc. Nhân viên thường bị từ chối (403) khi thử thao tác quản trị hoặc gửi thông báo diện rộng.

## Lỗi phát hiện và đã sửa

1. Tạo dự án lưu ID tài khoản vào `DuAn.NguoiTaoId`, trong khi khóa ngoại trỏ tới hồ sơ nhân viên, gây lỗi SQL 500. Đã chuyển sang ID nhân viên, đồng bộ kiểm tra quyền/thống kê và tạo dự án cùng thành viên PM trong một transaction.
2. Resolver thông báo toàn công ty và phòng ban không kiểm tra quyền người gửi. Đã giới hạn gửi toàn công ty cho quản trị/nhân sự/giám đốc; gửi phòng ban cho các vai trò này hoặc trưởng phòng của phòng ban được chọn.

## Việc cần xử lý khi thiết kế service

- `DonTuMoiEventConsumer` có mã nhưng chưa được đăng ký trong cấu hình MassTransit ở `HRM.Api/Program.cs`. Tạo đơn nghỉ vẫn chạy, nhưng không nên coi thông báo thời gian thực cho người duyệt là đã được kiểm chứng. Cần quyết định lại luồng sự kiện và nơi lưu thông báo khi tách service.
- Việc nộp đơn lưu dữ liệu rồi mới publish event. Nếu RabbitMQ lỗi sau khi lưu, API có thể báo lỗi dù đơn đã tồn tại; retry có thể tạo đơn trùng. Cần xử lý bằng outbox/idempotency trong thiết kế mới.
- 18 cảnh báo biên dịch chưa chặn build nhưng nên được xử lý có kế hoạch.
- `npm ci` từ lockfile thành công nhưng audit đi kèm báo 83 vấn đề dependency: 4 low, 42 moderate, 31 high, 6 critical. Chưa tự nâng major version; cần rà soát phạm vi ảnh hưởng và nâng thư viện có kiểm chứng.
- Angular build còn cảnh báo CSS sinh ra có khai báo `-: T;`; không chặn development hoặc production build.
- Chưa kiểm tra Google OAuth, SMTP/email thật, TURN/cuộc gọi, sao lưu, tải đồng thời hoặc toàn bộ ma trận phân quyền API. Bộ smoke test tập trung các luồng chính đã nêu, không thay thế kiểm thử bảo mật toàn diện.

## Dựng lại từ clone sạch

Đã clone hai repo local vào `.analysis-context/KiemTraClone/2026-12-09/`, không mang theo `.env`, cấu hình Development, `node_modules`, `bin` hoặc `obj`. Clone BE kiểm tra commit `f647248`; FE kiểm tra đến commit `5ef9fa2`.

1. Script khởi tạo tạo mật khẩu và khóa mới riêng. Dùng `docker compose -p nhansu-moi-clone up -d --wait --wait-timeout 180` để có volume riêng; môi trường chính được dừng tạm nhằm dùng đúng các cổng trong README.
2. `dotnet restore` và build solution thành công. API tạo database mới `NhanSuMoiNen`, áp dụng **23 migration** và seed thành công.
3. Chạy lại `Scripts/KiemTraNen.ps1` trên database clone: **43 đạt, 0 lỗi**.
4. FE chạy `npm ci` và `npm run build:dev` thành công. Đã đăng nhập UI và xem phòng ban từ database clone tại cổng `4200`. Production build trên repo chính cũng thành công sau khi tắt inline Google Fonts để không cần tải font lúc biên dịch.
5. Đã dừng API/FE/container clone; giữ nguyên volume thử. Môi trường chính được khởi động lại để dùng tiếp.

Máy kiểm tra thực tế dùng Node `24.0.2`, npm `11.3.0` và .NET SDK `10.0.404` biên dịch target `net8.0`. Việc clone sạch xác nhận không phụ thuộc file local thiếu trên Git; chưa thay thế việc xác nhận lại trên máy và hệ điều hành khác của thành viên.

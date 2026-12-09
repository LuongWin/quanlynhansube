# Báo cáo kiểm thử bản nền

Ngày kiểm tra: 09/12/2026  
Phạm vi: backend và frontend HRM trước khi tách bốn service.  
Môi trường: Windows, SQL Server 2022, Redis 7, RabbitMQ 3.13, .NET 8, Angular 17; API `http://localhost:5214`, FE `http://localhost:4200`.

## Kết quả

- Ba container SQL Server, Redis và RabbitMQ chạy healthy. Xác thực SQL, Redis `PING` và RabbitMQ thành công.
- Backend build solution thành công: 0 lỗi, 17 cảnh báo có sẵn (nullable reference và gọi `BuildServiceProvider` trong `Program.cs`).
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
- 17 cảnh báo biên dịch còn lại là cảnh báo nullable và `BuildServiceProvider`; chưa chặn build nhưng nên được xử lý có kế hoạch.
- Chưa kiểm tra Google OAuth, SMTP/email thật, TURN/cuộc gọi, sao lưu, tải đồng thời hoặc toàn bộ ma trận phân quyền API. Bộ smoke test tập trung các luồng chính đã nêu, không thay thế kiểm thử bảo mật toàn diện.

## Dựng lại từ clone sạch

Đang thực hiện kiểm chứng clone sạch theo hướng dẫn trong README. Cập nhật kết quả tại đây trước khi gắn mốc Git `ban-nen-chay-on`.

# Đồng bộ quyền Dự án qua RabbitMQ Read-Model thay vì gọi HTTP đồng bộ

`DuAn.Api` cần kiểm tra quyền hệ thống, trạng thái tài khoản, cờ `Admin gốc` và danh sách phòng ban mà người dùng đang là `Trưởng phòng` do `NhanSu.Api` sở hữu. Chúng ta quyết định đồng bộ các thay đổi quyền và cơ cấu tổ chức từ `NhanSu.Api` sang một Read-Model cục bộ trong DB của `DuAn.Api` thông qua MassTransit Outbox/Inbox và RabbitMQ, thay vì gọi HTTP đồng bộ trên mỗi request vào `DuAn.Api`.

## Considered Options

- **Gọi HTTP đồng bộ (`POST /noi-bo/du-an/quyen-hien-tai`) trên mỗi request:** Đơn giản và nhất quán tức thời, nhưng biến `NhanSu.Api` thành điểm chết cứng (khi `NhanSu.Api` tắt, toàn bộ API đọc/nhận việc của `DuAn.Api` trả `503`), vi phạm tính tự chủ dịch vụ đã kiểm chứng trong bộ thử ngắt phụ thuộc.
- **Nhét toàn bộ quyền và phạm vi vào JWT:** Không cần đồng bộ DB nhưng làm phình token và không thu hồi được quyền/vai trò/phòng phụ trách trước khi JWT hết hạn.

## Consequences

- `DuAn.Api` kiểm quyền hoàn toàn trên dữ liệu cục bộ, giữ nguyên khả năng đọc và xử lý công việc khi `NhanSu.Api` gián đoạn.
- Khi `DuAn.Api` khởi động trên DB chưa có dữ liệu quyền, một tác vụ nền kéo snapshot khởi tạo một lần qua API nội bộ từ `NhanSu.Api` (có retry nền và hỗ trợ Admin kích hoạt đồng bộ lại thủ công khi cần); mọi thay đổi tiếp theo đi qua Outbox/Inbox RabbitMQ với độ trễ nhất quán cuối cùng dưới 1 giây.

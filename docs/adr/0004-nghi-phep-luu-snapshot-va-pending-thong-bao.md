# Lưu snapshot người duyệt và theo dõi PENDING thông báo trong NghiPhep.Api

`NghiPhep.Api` quản lý vòng đời đơn từ (`DonTu`, `LichSuDonTu`) trên database riêng `NhanSuMoiNghiPhep`, nhưng cần thông tin người nộp, phòng ban, chức vụ và người duyệt từ `NhanSu.Api`, đồng thời phải gửi thông báo bất đồng bộ sang `ThongBao.Api` khi có đơn mới hoặc quyết định duyệt/từ chối/hủy. Chúng ta quyết định lưu snapshot định danh/người duyệt ngay tại thời điểm nộp qua lời gọi HTTP nội bộ có timeout 5 giây, và theo dõi bước gửi thông báo bằng bảng `TienTrinhThongBaoDonTu` (`PENDING` / `COMPLETED`) kết hợp MassTransit Outbox và queue xác nhận bền từ `ThongBao.Api`, thay vì dùng transaction phân tán hoặc đọc liên service ở mọi thao tác.

## Considered Options

- **Gọi `NhanSu.Api` ở mọi API đọc/duyệt và giữ 2PC hoặc rollback đơn nếu lỗi thông báo:** Gây phụ thuộc cứng vào `NhanSu.Api` khi xem hoặc xử lý các đơn đã nộp, đồng thời làm mất đơn nghỉ hợp lệ của nhân viên chỉ vì service Thông báo hoặc RabbitMQ tạm gián đoạn.
- **Phát event RabbitMQ dạng fire-and-forget không lưu tiến trình:** Đơn giản hơn nhưng không có cơ sở kiểm chứng xem `ThongBao.Api` đã lưu hộp thư thành công hay bị rơi ACK giữa chừng, cũng không hỗ trợ người dùng tra cứu và thử lại đúng sự kiện gốc.

## Consequences

- Đọc danh sách đơn, lịch sử (`GET /api/don-tu/{id}/lich-su`) và xử lý duyệt/hủy đơn đã lưu hoạt động độc lập ngay cả khi `NhanSu.Api` tạm ngưng; chỉ thao tác nộp đơn mới (`POST /api/don-tu/tao-moi`) cần gọi `GET /noi-bo/nghi-phep/nguoi-nop` với JWT + `X-Khoa-Dich-Vu` (trả `503`/`504` khi `NhanSu.Api` gián đoạn).
- Mỗi thay đổi đơn ghi đồng thời bản ghi nghiệp vụ, `LichSuDonTu`, bước `TienTrinhThongBaoDonTu` (`PENDING`) và `OutboxMessage` trong một transaction SQL duy nhất, chỉ chuyển `COMPLETED` khi consumer nhận `ThongBaoDonTuDaLuuEvent` trên queue `nhansu-moi-nghiphep-xacnhan-thongbao`.
- Khi mất phản hồi hoặc mất ACK, người nộp/người duyệt/quản trị có thể tra cứu và thử lại cùng `MaSuKien` (`POST /api/don-tu/{id}/tien-trinh-thong-bao/{maSuKien}/thu-lai`, giới hạn tối thiểu 5 giây/lần và bảo vệ đồng thời bằng `rowversion`) mà không tạo trùng đơn hay thông báo.

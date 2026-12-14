# Kết quả mốc Gateway và Nhân sự

Ngày thực hiện: 14/12/2026.

## Đã triển khai

- Solution gồm `Gateway.Api`, `NhanSu.Api`, `NghiPhep.Api`, `DuAn.Api`, `ThongBao.Api`, không tham chiếu solution nguyên khối.
- Gateway YARP 2.3.0 theo [hướng dẫn Microsoft](https://learn.microsoft.com/aspnet/core/fundamentals/servers/yarp/getting-started), định tuyến từng nhóm API, chuyển tiếp cookie/Authorization; CORS cho FE 4200. Không fallback về API nguyên khối.
- Bốn DB và tám SQL login riêng. Cả bốn user ứng dụng được kiểm chứng: quyền CREATE TABLE = 0; truy cập DB nền và DB service khác = 0.
- DB Nhân sự có đúng 13 bảng: chín bảng ứng dụng, ba bảng outbox/inbox và lịch sử migration. Không có DonTu/DuAn/GiaoViec/ThongBao.
- Migration mới và seed Nhân sự; ba DB còn lại chỉ có lịch sử migration khởi tạo. Đợt này tạo dữ liệu seed mới, không tự chuyển các tài khoản thử từ DB nền.
- Docker build/run thực tế: Gateway, bốn API, SQL/Redis/RabbitMQ healthy; bốn container migration exit 0. Nhân sự lưu ảnh bằng volume riêng.
- FE chạy 4200, gọi Gateway 5214; đăng nhập vào màn Nhân sự, các trang chưa chuyển hiển thị đang chuẩn bị.

## Sửa trong phần Nhân sự kế thừa

- Seed phòng ban/chức vụ trước admin để demo có hồ sơ nhân viên ngay trên DB mới.
- Cookie localhost HTTP ở Development; môi trường khác giữ Secure/SameSite None.
- Thống nhất hash SHA256 Base64 ở nơi thu hồi và kiểm tra token để logout chặn Bearer cũ.
- Cache prefix riêng cho Nhân sự, tránh va chạm với bản nền dùng cùng Redis.
- Quản trị/giám đốc không bị ép lọc danh sách theo phòng ban; quản lý vẫn được giới hạn theo phòng ban.
- Hợp đồng sự kiện tài khoản mới không mang mật khẩu. Bật bus outbox; consumer thông báo nghiệp vụ chưa được triển khai ở mốc này.

## Kiểm chứng và giới hạn

Build solution .NET thành công, 0 lỗi; còn 13 cảnh báo nullable kế thừa. Build Angular development thành công, còn cảnh báo CSS cũ. Script `KiemTraNhanSu.ps1` đạt **33/33**, xác nhận tài khoản/hồ sơ, phân quyền, scope quản trị, bốn DB qua Gateway, cookie/refresh/logout, thu hồi Bearer và CORS. Kết quả cuối nằm ở `KiemTraChay/KetQuaKiemTraNhanSu.json`.

UI đã đăng nhập admin, tải danh sách Nhân sự/phòng ban qua API container và mở trang trạng thái Đơn từ. Chưa lặp lại clone sạch trên máy khác; README mô tả bootstrap không sao chép secrets. Cần kiểm chứng clone sạch toàn hệ thống khi đủ bốn nghiệp vụ.

Nghỉ phép, Dự án, Thông báo chỉ là khung có process/DB độc lập, route nghiệp vụ trả 501; chưa có bảng nghiệp vụ. Chưa kiểm thử toàn bộ CRUD/Excel/upload/OAuth/email/ma trận quyền hoặc tải đồng thời. Model còn cảnh báo precision lương kế thừa; chưa thay chính sách lương.

Bước sau: chuyển DonTu và quy tắc người duyệt sang Nghỉ phép; thêm API tra cứu Nhân sự có xác thực, transaction/outbox và consumer lưu thông báo bền vững. Giữ DB/tag nền để đối chiếu và chỉ push khi đến mốc đã thống nhất.

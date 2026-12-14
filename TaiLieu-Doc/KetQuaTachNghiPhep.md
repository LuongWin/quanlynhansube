# Kết quả chuyển service Nghỉ phép

Ngày thực hiện: 14/12/2026. Mốc đầu vào `khung-bon-service-nhan-su` đã push GitHub; phần Nghỉ phép mới chỉ lưu Git cục bộ theo yêu cầu.

## Git đã công bố

Đã chia thay đổi mốc Gateway/Nhân sự thành bảy commit BE và một commit FE, giữ nguyên cây mã cuối so với bản đã kiểm tra. Đã push `main`, `ban-nen-chay-on`, `khung-bon-service-nhan-su` ở cả hai repo. Các commit nền cũ chưa push trước đó cũng được đồng bộ; không force push lịch sử công bố. Nhánh local `luu-tru/truoc-chia-commit-nhan-su-20261214` giữ commit gộp cũ để đối chiếu.

## Phần đã chuyển

- API Nghỉ phép sở hữu `DonTu`, `LichSuDonTu` và ba bảng MassTransit; DB `NhanSuMoiNghiPhep` có thêm `__EFMigrationsHistory` (tổng sáu bảng, hai migration).
- Không có entity/bảng `NhanVien`, `TaiKhoan`, `PhongBan` trong DB Nghỉ phép, không FK hoặc JOIN xuyên DB.
- `HopDong.LienService` chỉ chứa DTO/sự kiện; hai service không tham chiếu entity hoặc repository của nhau.
- Khi nộp đơn, Nghỉ phép hỏi endpoint Nhân sự `GET /noi-bo/nghi-phep/nguoi-nop` bằng JWT người dùng và khóa service riêng. Endpoint chỉ trả thông tin tối thiểu của chính người đăng nhập, chặn hồ sơ/người duyệt không hoạt động hoặc tự duyệt; Gateway không mở route này.
- Lưu ID/tên/mã nhân viên, tên phòng ban/chức vụ, người duyệt tại thời điểm nộp. Đọc danh sách/lịch sử và xử lý theo phân công đã lưu không cần JOIN hoặc gọi lại Nhân sự.
- API `/api/don-tu` giữ route và DTO tương thích FE; bổ sung `GET /{id}/lich-su`, trường `phienBan` và phân trang giới hạn 1–100 dòng.
- JWT được xác minh issuer/audience/chữ ký/hạn; đọc cookie HttpOnly hoặc Bearer. Kiểm tra thu hồi token dùng cùng namespace Redis của Nhân sự.

## Quy tắc và độ tin cậy

Người nộp chỉ xem/hủy đơn của mình. Người được phân công được duyệt/từ chối; admin/giám đốc có phạm vi công ty, nhưng không tự duyệt. Chỉ xử lý đơn đang chờ; hàng chờ không lẫn lịch sử đã kết thúc. Giá trị enum không hợp lệ, khoảng ngày ngược, lý do rỗng hoặc phân trang sai trả 400; không có người duyệt trả 422; sai quyền 403; đơn đã xử lý hoặc xung đột phiên bản trả 409.

`Idempotency-Key` tùy chọn để tương thích client cũ. FE mới luôn gửi khóa cho một lần nộp; retry cùng nội dung giữ khóa, đổi nội dung tạo khóa mới. Khóa được ràng buộc theo nhân viên, có unique index và fingerprint payload: cùng khóa/nội dung trả cùng đơn, khác nội dung trả 409. Client không gửi khóa chưa có bảo đảm chống nộp trùng.

SQL rowversion chặn hai quyết định đồng thời ghi đè nhau. FE gửi `If-Match` khi duyệt/hủy; API kiểm tra nếu header có mặt. Mọi lần thay đổi lưu lịch sử và sự kiện outbox trong **cùng một SaveChanges/transaction**; quyết định thua không lưu lịch sử/sự kiện thừa. Cơ chế bus outbox dựa trên [MassTransit transactional outbox](https://github.com/MassTransit/MassTransit/discussions/4325).

Sự kiện `DonTuThayDoiEvent` có mã sự kiện, phiên bản, thời điểm, ID đơn/người thao tác/người nhận, trạng thái và mã liên kết; không gửi lý do nghỉ, mật khẩu hoặc hồ sơ cá nhân đầy đủ. Service Thông báo chưa có consumer/inbox ở mốc này: outbox gửi thành công tới broker không đồng nghĩa người dùng đã nhận thông báo. Việc lưu hộp thư và chống consumer xử lý trùng thuộc bước Thông báo.

## Kiểm chứng đã chạy

| Phần kiểm tra | Kết quả |
| --- | --- |
| Solution .NET, migration mới | Build thành công, 0 lỗi; 13 cảnh báo nullable Nhân sự kế thừa |
| Angular development | Build thành công; cảnh báo CSS cũ còn |
| Docker Nhân sự/Nghỉ phép và migration | Build/run thành công; toàn stack healthy sau kiểm tra |
| `Scripts/KiemTraNghiPhep.ps1` | **67 đạt, 0 lỗi** |
| `Scripts/KiemTraPhuThuocNghiPhep.ps1 -ThuNgatPhuThuoc` | **14 đạt, 0 lỗi** |
| FE 4200 | Đăng nhập nhân viên thử, nộp đơn, đăng nhập quản lý, duyệt đúng đơn; hàng chờ giảm sau quyết định |

Bộ 67 kiểm tra bao gồm CRUD luồng đơn, quyền, trạng thái/ngày/enum, retry, nộp đồng thời, hai quyết định đồng thời, lịch sử không trùng, token bị sửa/thu hồi và route nội bộ không công khai.

Bộ 14 kiểm tra phụ thuộc đã dừng **riêng** Nhân sự/RabbitMQ của stack phát triển rồi tự khôi phục: khi Nhân sự tắt, đọc/duyệt đơn cũ vẫn chạy, nộp mới trả 503/504 và không lưu dở; khi broker tắt, đơn/lịch sử/sự kiện được lưu, retry không trùng; sau khôi phục outbox gửi được sự kiện đang chờ, đơn vẫn tồn tại. Endpoint nội bộ thiếu khóa service trả 403 ngay cả khi có JWT.

Báo cáo chi tiết ở thư mục local bị Git bỏ qua: `KiemTraChay/KetQuaKiemTraNghiPhep.json`, `KetQuaPhuThuocNghiPhep.json`. Fixture dùng dữ liệu giả lập `KN...`; file `NghiPhepLocal.json` có token/tài khoản thử, không commit.

## Giới hạn

Đợt này chưa tính phép năm, trùng khoảng nghỉ, nửa ngày, lịch ngày lễ hoặc lương; ngày hiển thị là số ngày lịch bao gồm hai đầu. Không tự chuyển dữ liệu đơn từ database nền. Tên/phân công duyệt là snapshot lúc nộp; điều chuyển người duyệt cần nghiệp vụ riêng.

Chưa kiểm chứng clone trên máy thành viên khác, tải lớn, toàn bộ ma trận quyền hoặc việc consumer nhận/thông báo tới hộp thư. Dự án và Thông báo vẫn là khung. Xác thực liên service hiện dùng khóa riêng và JWT cùng hệ; hạ tầng production/rotation không nằm trong mốc chạy local này.

Bước tiếp theo: chuyển Dự án/công việc, sau đó Thông báo và ghép consumer/inbox. Phần Nghỉ phép mới **chưa push**; mốc Git local `nghi-phep-chay-on` dùng để tiếp tục.

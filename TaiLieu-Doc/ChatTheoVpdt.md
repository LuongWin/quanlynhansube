# Module nhắn tin theo quy tắc VPDT

Module nằm trong `ThongBao.Api`, mở rộng phạm vi logic của service thành Truyền thông nội bộ. Giữ bốn service, không tạo service thứ năm và không đưa chat vào bảng ThongBao. Backend nguyên khối và hai dự án nguồn trên Desktop không bị sửa.

## Nguồn đối chiếu và phạm vi

Đã đọc các file trong dự án `C:/Users/Dell/Desktop/TECA PRO/Văn phòng điện tử/VPDT`:

- `Application.Infrastructure/Utilities/ChatRules.cs`.
- `Application.Infrastructure/Utilities/ChatGroupRules.cs`.
- `Application.Infrastructure/Utilities/ChatInteractionRules.cs`.
- `Application.Infrastructure/Services/Implementations/Chat/ChatService.cs`, `ChatService.Groups.cs`.

Chuyển quy tắc sang định danh tài khoản Guid, UTC và database riêng của service. Không sao chép AppDbContext, bảng Users/OrganizationUnits hoặc transaction tạo công việc dùng chung DB của VPDT.

Đã triển khai:

- Chat riêng có khóa cặp tài khoản duy nhất; hai request mở cùng cặp không tạo hai hội thoại.
- Nhóm tối đa 200 thành viên; tên 1–255 ký tự, mô tả tối đa 1000. Người tạo là trưởng nhóm, thêm ít nhất một tài khoản khác.
- Vai trò thành viên/phó nhóm/trưởng nhóm. Trưởng/phó được sửa thông tin và thêm người. Phó chỉ xóa thành viên thường. Không tự xóa hoặc tự đổi vai trò; dùng chức năng rời nhóm.
- Chỉ trưởng nhóm đổi vai trò/chuyển quyền. Chuyển quyền hạ trưởng cũ thành thành viên. Khi rời nhóm, trưởng phải có người kế nhiệm: chỉ định hoặc ưu tiên phó nhóm rồi người tham gia sớm nhất, bỏ qua tài khoản đã ngừng hoạt động. Nếu là người cuối, hội thoại được giải tán.
- Trưởng nhóm lưu trữ/mở lại, giải tán, bật/tắt chế độ chỉ ban quản trị gửi tin. Nhóm lưu trữ chỉ đọc, vẫn cho phép rời nhóm và chuyển quyền kế nhiệm trong luồng rời nhóm.
- Thành viên bị xóa/rời không đọc lịch sử, gửi, tham gia phòng hoặc tải tệp. Thêm lại thành viên có mốc tham gia mới; mặc định không được xem lịch sử trước mốc này. Quản trị có thể cho phép xem lịch sử cũ khi thêm.
- Gửi văn bản tối đa 4000 ký tự, trả lời trích dẫn, phân trang bằng thứ tự tin nhắn. Không trả lời tin bị thu hồi, tin hội thoại khác hoặc tin trước mốc lịch sử được phép.
- Chỉ người gửi sửa/thu hồi trong 15 phút. Chỉ sửa tin văn bản. Nội dung tin và tệp bị thu hồi không trả về qua API.
- Đánh dấu đọc theo thứ tự tin đã nhận; mốc đọc không lùi và không tự đánh dấu các tin đến sau.
- Gửi tin với Idempotency-Key, phát hiện cùng khóa khác nội dung; index SQL bảo vệ retry đồng thời.
- Tải tệp qua kho tệp dùng chung, có quét mã độc bắt buộc và kiểm tra lại quyền trước lưu. Chỉ gửi tệp do chính người gửi đã tải lên trong đúng hội thoại. Download kiểm tra tài khoản, thành viên, phạm vi lịch sử và trạng thái thu hồi. Không nhận đường dẫn file tùy ý từ client.

Danh bạ chỉ trả tên, ID, ảnh đại diện và ID phòng ban; không trả email/điện thoại/CCCD. Nhân sự xác nhận tài khoản hoạt động qua API nội bộ có JWT và khóa service; không JOIN database. Trong phạm vi này mọi tài khoản hoạt động được tạo nhóm; chưa nhập hệ mã quyền riêng của VPDT, nhóm phòng ban, bình chọn, ghim, biểu cảm, nhắc hẹn hoặc tạo công việc từ tin nhắn. Các phần đó không được ngầm bật.

## Dữ liệu và sự kiện

Migration `ThemChatVpdt` thêm bốn bảng `Chat_HoiThoai`, `Chat_ThanhVien`, `Chat_TinNhan`, `Chat_NhatKy`. Không import lịch sử chat từ dự án nguồn, không sửa/xóa dữ liệu ThongBao hiện có.

Mọi thao tác ghi nhóm/tin nhắn thay đổi rowversion hội thoại; thay đổi thành viên/tin nhắn cũng có rowversion riêng. EF transaction bảo vệ thay đổi nghiệp vụ và outbox trong cùng lần SaveChanges. Xung đột trả 409; client tải lại thay vì ghi đè. Điều này bảo vệ cả tình huống gửi tin đồng thời với bị xóa khỏi nhóm hoặc hai lần chuyển quyền.

`ChatThayDoiEvent` chỉ chứa mã sự kiện, ID hội thoại/tin nhắn, loại thao tác và ID người cần cập nhật. Consumer RabbitMQ `nhansu-moi-chat-hienthi` gửi SignalR `ChatCapNhat` tới kết nối của đúng tài khoản, kiểm tra token hết hạn/blacklist trước khi gửi. Thành viên vừa bị xóa chỉ nhận tín hiệu, không có nội dung; API sẽ từ chối khi họ đọc lại.

Nội dung được bảo vệ bằng ASP.NET Data Protection, purpose riêng. Key ring được lưu bền tại `DuLieuTep/KhoaChat` trong volume tệp Thông báo hiện có. Cần sao lưu và bảo vệ quyền truy cập key ring cùng dữ liệu; mất khóa thì không giải mã được tin nhắn. Không lưu nội dung chat trong Redis hoặc payload RabbitMQ. Đây là bảo vệ phía máy chủ, không phải mã hóa đầu cuối.

## Giao diện và API

Menu **Nhắn tin nội bộ** mở `/tin-nhan`, dùng component mới `pages/tro-chuyen`. Có danh sách hội thoại, tìm đồng nghiệp, tạo nhóm, quản lý thành viên, chuyển/rời nhóm, trạng thái lưu trữ, soạn/trả lời/sửa/thu hồi, gửi và tải tệp. Gửi lỗi mạng giữ khóa retry khi nội dung không đổi. SignalR trùng sự kiện được bỏ qua; reconnect và polling 15 giây đọc lại dữ liệu bền khi mất tín hiệu.

Gateway đưa `/api/chat/{**con}` và `/chathub/{**con}` vào cluster ThongBao. API `/api/chat` gồm:

- `GET danh-ba?q=...`; `GET cuoc-tro-chuyen`; `GET cuoc-tro-chuyen/{id}`.
- `POST cuoc-tro-chuyen/truc-tiep`, `POST cuoc-tro-chuyen/nhom`.
- `PUT cuoc-tro-chuyen/{id}`, `POST .../thanh-vien`, `DELETE .../thanh-vien/{target}`.
- `PUT .../thanh-vien/{target}/vai-tro` (0 thành viên, 1 phó, 2 trưởng).
- `POST .../roi-nhom`, `PUT .../luu-tru`, `PUT .../chi-quan-tri-nhan-tin`, `DELETE cuoc-tro-chuyen/{id}`.
- `GET .../tin-nhan?take=50&truoc={thuTu}`; `POST tin-nhan` với Idempotency-Key; `GET/PUT/DELETE tin-nhan/{id}`.
- `POST .../danh-dau-da-doc?den={thuTu}`; `POST upload` dạng multipart; `GET .../tep/{tepId}`.

Hiện thiết kế một replica Thông báo, tương tự registry kết nối thông báo có sẵn. Nếu chạy nhiều replica, cần thiết kế fanout/backplane cho kết nối SignalR; một queue RabbitMQ có nhiều consumer không tự broadcast đến mọi replica. Polling vẫn hỗ trợ phục hồi số liệu nhưng không thay thế thiết kế scale realtime.

## Kiểm tra và áp dụng

```powershell
dotnet build src/DichVu/BonService.sln --no-restore
dotnet ef migrations has-pending-model-changes --project src/DichVu/ThongBao.Api --no-build
dotnet test KiemThu/Redis/Redis.csproj
```

Các file `Chat*KiemThu.cs` trong bộ kiểm thử này kiểm tra quy tắc, SQL Server thật, rowversion, retry, mốc đọc, lịch sử, chuyển quyền, quyền tệp, outbox và SignalR đúng người nhận. Để chạy phần SQL, đặt `CHAT_SQL_KIEM_THU` trỏ database riêng có tiền tố `ChatKiemThu`; fixture chạy migration rồi xóa database kiểm thử sau lượt chạy. Không dùng database ứng dụng. `REDIS_KIEM_THU` chạy hai kiểm thử Redis tích hợp đã có.

FE kiểm tra bằng `npm run build:dev` trong repo `quanlynhanfe`. Có cảnh báo CSS sẵn có ở `src/styles.css`.

Kết quả tại máy phát triển: build backend và Angular development thành công; 46/46 kiểm thử đạt, không bỏ qua, với SQL Server 2022 và Redis 7 trong container riêng. Migration áp dụng thành công trên database kiểm thử và không còn thay đổi model chưa có migration. Container kiểm thử đã được dọn. Sau đó đã áp dụng migration và image lên stack phát triển như ghi nhận bên dưới. Chưa kiểm chứng giao diện bằng trình duyệt hoặc gửi tin nhắn giữa hai phiên người dùng trên stack thật.

Để đưa code vào stack phát triển: rebuild Nhân sự, Thông báo và Gateway, chạy migration Thông báo bằng quy trình Compose đang có, rồi restart các API tương ứng. Không cần sửa nguồn VPDT hoặc tạo database service thứ năm. Volume `tep-thongbao` hiện có giữ key ring và tệp chat. Các thay đổi Redis từ lượt trước còn cần rebuild Dự án nếu chưa áp dụng.

## Đã áp dụng trên stack phát triển — 16/12/2026

- Sao lưu COPY_ONLY + CHECKSUM và RESTORE VERIFYONLY thành công cả bốn database. Bản sao cục bộ: `Backups/TruocChat-20261216-155046`, kèm SHA256. Giữ tag image cũ `truoc-chat-20261216-155046` của Nhân sự, Dự án, Thông báo và Gateway.
- Build lại bốn API/Gateway liên quan và image migration Thông báo. Chạy `docker compose run --rm --no-deps migration-thongbao`; migration `20261216082922_ThemChatVpdt` thành công.
- Recreate/restart `nhansu`, `duan`, `thongbao`, `gateway` bằng image mới; mọi service và hạ tầng hiện healthy. Không restart hoặc xóa volume SQL/Redis/RabbitMQ; Nghỉ phép tiếp tục chạy.
- Kiểm tra năm health endpoint qua Gateway: HTTP 200. API chat/danh bạ và SignalR negotiate không đăng nhập trả 401.
- Với phiên đăng nhập seed phát triển: API hội thoại, danh bạ, số chưa đọc, Dự án và SignalR negotiate trả 200. Đã đăng xuất phiên thử; dùng lại token gọi chat trả 401. Không gửi tin nhắn tới người dùng thật.
- Đối chiếu database: thông báo cũ vẫn 40 bản ghi, người nhận 41; có đủ bốn bảng Chat và migration trong lịch sử. Key ring ghi được trên volume tệp Thông báo. Queue `nhansu-moi-chat-hienthi` có một consumer, không có tin chờ hoặc đang xử lý tại lúc kiểm tra; không thấy lỗi khởi động trong log các service mới.
- Bằng chứng HTTP và đối chiếu SQL giữ cục bộ trong `KiemTraChay/TrienKhaiChat-*`, không chứa token/mật khẩu.
- Frontend đã được khởi động nền tại http://localhost:4200; kiểm tra /tin-nhan trả HTTP 200. Log trong KiemTraChay/TrienKhaiChat-Frontend.*.log.

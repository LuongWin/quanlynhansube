# Kết quả tách service Thông báo

Ngày kiểm chứng: 14/12/2026. Mốc Dự án/công việc đã push GitHub ở cả BE và FE trước khi bắt đầu đợt này. Đợt Thông báo gồm **11 commit cục bộ: 9 BE + 2 FE**, có tag `thong-bao-chay-on` ở cả hai repo; phần mới chưa push.

Cập nhật sau mốc trên: đã push BE `19de988`, FE `4e79ed2` và tag `thong-bao-chay-on` lên GitHub theo yêu cầu. Kết quả dọn dữ liệu, đo Redis/RabbitMQ và đối chiếu đề bài nằm tại [DoiChieuDeBaiBonService.md](DoiChieuDeBaiBonService.md).

## Phạm vi hoàn thành

ThongBao.Api đã chạy độc lập, chỉ tham chiếu HopDong.LienService cho DTO/sự kiện. Không dùng entity, repository hoặc DbContext của service khác. Gateway giữ route `/api/thong-bao/*` và `/thongbaohub/*` cho FE. Cả bốn phân hệ trong kiến trúc đề tài đã có API và database riêng.

Database NhanSuMoiThongBao có 8 bảng: ThongBao, ThongBaoNguoiNhan, PhamViThongBao, SuKienDaXuLy, InboxState, OutboxMessage, OutboxState và __EFMigrationsHistory. Giữ migration đánh dấu khung và bổ sung migration TachThongBao. SQL login ứng dụng chỉ đọc/ghi DB Thông báo; không đọc Nhân sự/Dự án và không có quyền ALTER schema. Migration dùng login riêng. Không có khóa ngoại xuyên database.

Đã có hộp thư cá nhân, đếm chưa đọc, đọc từng tin/đọc tất cả, gửi tin theo công ty/phòng ban/dự án/cá nhân, lịch sử gửi và timeline theo phạm vi. FE mở trung tâm Thông báo, chuông, hộp thư phân trang, gửi tin và dòng thời gian dự án. Trạng thái đã đọc chỉ đổi sau khi API xác nhận; lỗi tải không bị coi là hộp thư rỗng. Thời gian API xuất UTC rõ ràng để các máy hiển thị đúng múi giờ.

## Quyền và dữ liệu

- Nhân sự xác nhận hồ sơ người gửi đang hoạt động; người nhận công ty/phòng ban/cá nhân được xác định tại Nhân sự. Toàn công ty chỉ ADMIN/DIRECTOR; trưởng phòng chỉ gửi phòng mình hoặc nhân viên mình quản lý.
- Dự án xác định quyền PM/Team Lead/quản trị và thành viên tại mọi dự án được chọn. Chỉ có vai trò MANAGER toàn hệ thống không tự tạo quyền gửi vào dự án khác.
- Lời gọi nội bộ truyền JWT người thao tác và khóa Thông báo, timeout 5 giây; Gateway không công khai `/noi-bo/*`. Service Thông báo không tự lấy toàn bộ hồ sơ Nhân sự hoặc đọc bảng thành viên Dự án.
- Danh sách người nhận được chụp khi gửi. Hộp thư và timeline chỉ mở cho người nhận/người gửi đã lưu; lọc bằng ID phòng/dự án không mở rộng quyền. Đọc tin cũ và đánh dấu đọc không cần service nguồn online.
- Gửi nhiều phạm vi giữ đầy đủ PhamViThongBao, mỗi người chỉ có một hộp thư cho một tin. Idempotency-Key hỗ trợ retry và gửi đồng thời; cùng khóa khác nội dung trả 409. Giới hạn 200 đối tượng chọn, 10000 người nhận/tin, 100 dòng/trang.

## Sự kiện và SignalR

Thông báo nhận DonTuThayDoiEvent, DuAnThayDoiEvent và NhanSuThayDoiEvent qua ba queue durable cố định. Các producer lưu outbox cùng dữ liệu nghiệp vụ. Tạo tài khoản/hồ sơ ở Nhân sự lưu cùng sự kiện chào mừng; thay đổi hồ sơ phát sự kiện không chứa mật khẩu, token hoặc email. Đã bỏ gửi email chào mừng trực tiếp chứa mật khẩu khỏi luồng tạo Nhân viên. Email phục hồi xác thực vẫn thuộc phạm vi Nhân sự.

Consumer lưu nội dung, hộp thư và SuKienDaXuLy trong cùng transaction EF inbox/outbox. MaSuKien nghiệp vụ ngăn trùng cả khi cùng sự kiện có MessageId mới; khóa duy nhất ThongBaoId/NhanVienId bảo vệ hộp thư. Retry giới hạn rồi chuyển queue `_error` cho hợp đồng lỗi. Bộ thử chủ động phát phiên bản 99 để xác nhận cơ chế này; các message thử ở queue lỗi không phải lỗi của luồng nghiệp vụ hợp lệ.

Sau commit, sự kiện hiển thị tiếp tục qua outbox tới queue riêng. SignalR chỉ gửi ID thông báo cho kết nối của đúng người nhận. Kết nối lấy NhanVienId từ JWT, không có API cho client tự gia nhập nhóm người khác. Trước lúc phát, service kiểm tra thời hạn/hash blacklist token và ngắt kết nối đã thu hồi. FE đổi/ngắt kết nối khi đổi người dùng hoặc đăng xuất, tải lại số đếm từ DB sau tín hiệu/reconnect. Tin gửi lúc người nhận offline vẫn có trong hộp thư.

## Kết quả kiểm chứng

| Bộ kiểm tra | Kết quả cuối |
| --- | --- |
| Build solution Gateway + bốn API + hợp đồng | Thành công, 0 lỗi biên dịch |
| Build Docker và migration Thông báo | Thành công |
| Build Angular development | Thành công |
| Scripts/KiemTraThongBao.ps1 | 93 đạt, 0 lỗi |
| Scripts/KiemTraPhuThuocThongBao.ps1 -ThuNgatPhuThuoc | 41 đạt, 0 lỗi |
| Scripts/KiemTraSignalRThongBao.cjs | 21 đạt, 0 lỗi |
| Hồi quy Dự án/công việc | 93 đạt, 0 lỗi |
| Hồi quy Nghỉ phép | 67 đạt, 0 lỗi |
| Hồi quy Nhân sự | 33 đạt, 0 lỗi |
| Gateway live + bốn probe database | Cả 5 trả HTTP 200 |
| Compose sau khôi phục | 8 container healthy, 4 migration kết thúc mã 0 |

Tổng **348 kiểm tra tự động đạt**, gồm các bước tạo fixture và xác nhận phân quyền. JSON/log trong KiemTraChay được Git bỏ qua. Một lượt hồi quy bị gián đoạn nhiều giờ nên token 15 phút hết hạn giữa bài; đã chạy lại bằng phiên mới trước khi chốt mốc. Kiểm tra queue có chờ theo chu kỳ cập nhật thống kê của RabbitMQ, không dựa vào một lần đọc số đếm ngay sau publish.

Bộ phụ thuộc xác nhận nhận lặp không tạo hộp thư trùng, sự kiện sai phiên bản đi hàng đợi lỗi và không lưu dở; service nguồn ngắt vẫn đọc/đánh dấu được tin cũ, gửi mới lỗi rõ ràng và không ghi nửa yêu cầu. Khi Thông báo dừng, Nghỉ phép vẫn tạo đơn và sự kiện chờ trong queue; Thông báo chạy lại chỉ tạo đúng một tin. Khi RabbitMQ ngắt, gửi thủ công vẫn lưu hộp thư/outbox; broker trở lại thì sự kiện hiển thị được gửi tiếp.

SignalR đã kiểm tra kết nối thật qua Gateway, đúng người nhận, không lộ sang tài khoản ngoài phòng, đọc lại lúc offline, reconnect, token giả, token thu hồi ở kết nối mới và kết nối cũ đang mở. Ngay khi nhận tín hiệu đã có hộp thư trong SQL. Hộp thư và lịch sử gửi trả thời gian có hậu tố UTC.

## Kiểm tra giao diện

Đã đăng nhập trưởng phòng giả lập, mở hộp thư/chuông, đánh dấu một tin làm số đếm 24 → 23. Gửi “Kiểm thử Thông báo trên giao diện 14-12” tới dự án có hai thành viên: lịch sử ghi 2 người nhận; hộp thư tăng 24 → 25 tin và chuông 23 → 24 trực tiếp, không tải lại trang. Đọc tất cả làm chuông về 0 và các tin hiển thị Đã đọc.

Bản xem thử tại `http://127.0.0.1:4202/thong-bao` dùng bản build và proxy API/SignalR cùng nguồn. Cấu hình chuẩn trong Git giữ FE 4200 → Gateway 5214; cổng 4200 trên máy này đang thuộc ứng dụng khác trong lượt chuẩn bị. Tiến trình xem thử lưu tại KiemTraChay/GiaoDienDuAn.json. Các máy thành viên clone hai repo cạnh nhau, chạy script môi trường BE rồi npm ci/npm start như hướng dẫn.

## Giới hạn hiện tại

Đã kiểm chứng một instance Thông báo. Scale nhiều instance cần backplane và cơ chế chia sẻ trạng thái kết nối. SQL là nguồn dữ liệu hộp thư; SignalR là tín hiệu cập nhật, không thay thế lưu bền. SMTP/email hoặc push ngoài trình duyệt chưa cấu hình. Dữ liệu thử trước lúc dựng topology consumer không tự tạo lại thông báo. Dashboard tổng hợp, chat/cuộc gọi/chấm công/sao lưu vẫn ngoài đợt này.

Hướng dẫn chạy/cập nhật và lệnh kiểm thử: [HuongDanBonService.md](HuongDanBonService.md). Tham khảo cấu hình inbox/outbox: [mẫu chính thức MassTransit](https://github.com/MassTransit/Sample-Outbox/blob/master/src/Sample.Components/Consumers/ValidateRegistrationConsumerDefinition.cs).

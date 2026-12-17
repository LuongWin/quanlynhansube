# Nâng cấp nhắn tin — đợt 1 và 2, ngày 17/12/2026

## Phạm vi

Hoàn thiện nền đồng bộ và giao diện nhắn tin đang chạy tại `/tin-nhan` (`pages/tro-chuyen`), tham khảo trải nghiệm VPDT. Giữ phân quyền và các quy tắc nhóm HRM. Không sửa dự án VPDT nguồn.

Không thay đổi entity, bảng, migration hoặc nhập lại dữ liệu. Các form giữ tên nhóm, mô tả, chọn người, tùy chọn lịch sử, người kế nhiệm, nội dung tin và giới hạn kiểm tra hiện tại. Giữ gửi một tệp cho mỗi tin như nghiệp vụ cũ.

## Backend

- `GET /api/chat/cuoc-tro-chuyen/phan-trang?boQua=0&soLuong=30&q=...`: tìm và phân trang hội thoại của người đang đăng nhập; không dừng ở 100 hội thoại.
- `GET /api/chat/cuoc-tro-chuyen/{id}/dong-bo?tu=...&sau=...&phienBan=...&soLuong=100`: đọc lại cửa sổ lịch sử đã tải theo thứ tự tăng. Bỏ `tu` khi vào hội thoại lần đầu để lấy trang mới nhất.
- `phienBan` là rowversion hội thoại sẵn có. Các trang phải thuộc cùng phiên bản; nếu có gửi/sửa/thu hồi/đổi thành viên trong lúc đọc thì trả 409. Client bỏ kết quả dở và đọc lại. Mỗi trang vẫn xác thực tài khoản và quyền thành viên/lịch sử.
- Đọc lại cả cửa sổ đã tải giúp sửa nội dung cũ, trích dẫn và thu hồi khi bỏ lỡ sự kiện realtime. Không chỉ gộp trang mới nhất vào bộ nhớ cũ.
- DTO hội thoại bổ sung `daDocDen`. DTO tin bổ sung `maYeuCau` chỉ cho chính người gửi để đối chiếu trường hợp máy chủ đã nhận tin nhưng phản hồi POST bị mất.
- Giữ các endpoint cũ và payload ghi cũ; không thay cơ chế SignalR/RabbitMQ metadata-only, lưu tệp hoặc mã hóa nội dung.

## Frontend

- Bố cục danh sách hội thoại / nội dung / thông tin tùy mở; màu và chữ theo hệ giao diện HRM.
- Tìm hội thoại trên BE, tải thêm, lọc chưa đọc trong phần danh sách đã tải.
- Chặn phản hồi cũ bằng cả ID và lượt chọn, bao gồm A → B → A. Lỗi 403 của A không xóa B.
- Nhận đủ các trang cùng phiên bản rồi thay cửa sổ tin; tối đa ba lượt thử khi có 409, lượt polling tiếp theo tiếp tục phục hồi nếu hội thoại còn thay đổi liên tục.
- Bản nháp riêng từng hội thoại trong bộ nhớ của màn hình, không lưu nội dung chat vào localStorage. Bản nháp và hàng đợi chưa gửi không tồn tại qua reload trang.
- Hàng đợi hiển thị đang gửi/gửi lỗi, thử lại với đúng Idempotency-Key và đối chiếu khóa khi đồng bộ. Bỏ bản lỗi chỉ bỏ ở giao diện; không xóa tin đã được máy chủ nhận.
- Không tự đánh dấu tin mới là đã đọc khi cuộn lên hoặc tab/cửa sổ không hoạt động. Chỉ gửi mốc cuối đã hiển thị khi đang xem cuối hội thoại.
- Giữ vị trí khi tải lịch sử; nút tin mới khi đang đọc phía trên; phân cách ngày, mốc chưa đọc, gom tin cùng người gửi, menu thao tác có thể dùng trên màn hình nhỏ.
- Quản lý nhóm chuyển sang các tab Thành viên / Tệp / Cài đặt, xác nhận thao tác nhạy cảm; giữ trưởng/phó/thành viên và nghiệp vụ hiện tại.
- Thẻ tệp có dung lượng, tải qua API xác thực; xem trước JPG/PNG/WebP bằng blob tạm, giải phóng khi đóng, chuyển hội thoại hoặc nhận thu hồi. Giới hạn FE khớp BE: ảnh 5 MB, tài liệu 25 MB.
- Tab Tệp chỉ liệt kê tệp trong lịch sử đã tải, chưa phải API kho tệp toàn hội thoại.

## Kiểm chứng

- Build `ThongBao.Api`: thành công, không lỗi/cảnh báo ở lượt build riêng service.
- Angular development build: thành công. Cảnh báo CSS cũ tại `src/styles.css` (`-: T`) không thuộc thay đổi chat.
- Kiểm thử BE nhóm `KiemThu.Chat`: 32 đạt, không bỏ qua; dùng SQL Server thật với database riêng `ChatKiemThu_DongBo_20261217`, fixture dọn database sau kiểm thử. Bao gồm 151 tin nhiều trang, tin cũ thu hồi, phiên bản lỗi thời, người bị xóa, mốc lịch sử, khóa gửi riêng tư và 105 hội thoại.
- Kiểm thử FE: 12 tình huống, gồm đổi hội thoại nhanh, nhiều trang, bỏ bản đồng bộ dở, thu hồi/trích dẫn tin cũ, mốc đọc, bản nháp, thử lại, đối chiếu tin đã nhận, tìm liên hệ và dựng template thật. Lệnh chạy ở dưới.
- Build image và recreate riêng `thongbao`, không chạy migration mới. Giữ image trước tại `nhansu-moi-thongbao:truoc-dong-bo-20261217`.
- Container Thông báo healthy; Gateway `/health` trả 200; hai endpoint mới không đăng nhập trả 401.
- Chưa hoàn tất kiểm thử tay hai tài khoản trên dữ liệu ứng dụng: tài khoản admin được cung cấp trước đây bị API báo sai thông tin đăng nhập. Không đặt lại mật khẩu, thay quyền hoặc gửi tin cho tài khoản thật để vượt bước này.

```powershell
# Tại quanlynhanfe (có thể thay node ... bằng npm run/ng tương ứng)
node node_modules/@angular/cli/bin/ng.js build --configuration development
$env:CHROME_BIN = 'C:\Program Files\Google\Chrome\Application\chrome.exe'
node node_modules/@angular/cli/bin/ng.js test --watch=false --browsers=ChromeHeadless --include=src/app/pages/tro-chuyen/tro-chuyen.component.spec.ts

# Tại quanlynhansube: chỉ dùng database kiểm thử với tiền tố ChatKiemThu
$env:CHAT_SQL_KIEM_THU = 'Server=.;Database=ChatKiemThu_DongBo_20261217;Integrated Security=True;TrustServerCertificate=True'
dotnet test KiemThu/Redis/Redis.csproj --filter 'FullyQualifiedName~KiemThu.Chat'
```

## Chưa thuộc đợt này

Tìm kiếm nội dung tin và nhảy tới kết quả, kho ảnh/tệp toàn hội thoại, nhiều tệp/tin, ghim, biểu cảm, chuyển tiếp, tắt thông báo, đánh dấu chưa đọc thủ công, read receipt, typing/presence, bình chọn, nhắc hẹn, nhãn, trả lời nhanh và liên kết nhiệm vụ thuộc các đợt sau.

Thiết kế realtime vẫn một replica Thông báo như hiện tại. Đồng bộ theo rowversion ưu tiên tính đúng, cần đọc lại toàn bộ phần lịch sử đã tải khi phiên bản thay đổi; khi lượng lịch sử hoặc lưu lượng tăng lớn có thể chuyển sang nhật ký thay đổi có cursor và fanout nhiều replica riêng.

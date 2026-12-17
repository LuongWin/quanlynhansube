# Bản sửa các lỗi tìm thấy khi kiểm thử tay chat

## Phạm vi và dữ liệu

Sửa bốn lỗi ở checkpoint kiểm thử thủ công 17/12/2026. Giữ nguyên dữ liệu, tài khoản, phân quyền và các trường nhập. Bản sửa này không cần migration.

| Lỗi | Thay đổi | Kiểm tra hồi quy |
|---|---|---|
| F01: giờ tin đọc lại lệch 7 giờ, mất sửa/thu hồi | Chuẩn hóa Kind UTC cho giờ gửi và giờ cập nhật trước khi trả DTO; SQL datetime2 không giữ Kind | SQL thật: gửi → bỏ tracking → đọc lại giữ cùng thời điểm và JSON có Z; sửa rồi đọc lại cũng UTC |
| F02: polling đóng menu thành viên | TrackBy taiKhoanId cho danh sách thành viên và lựa chọn kế nhiệm | Dựng template thật, mở details, thay toàn bộ object từ bản tải mới; giữ nguyên node/menu mở |
| F03: người cuối rời nhưng cảnh báo chuyển quyền | Cảnh báo riêng người cuối sẽ giải tán và không hoàn tác; các nhánh trưởng/thành viên và người kế nhiệm có nội dung đúng | Kiểm tra hộp xác nhận, chưa phát request ghi trước khi xác nhận |
| F04: sidebar bó hẹp chat trên điện thoại | Khởi tạo sidebar thu gọn dưới 768 px, xử lý thay breakpoint và khôi phục lựa chọn desktop | Kiểm tra responsive trên trình duyệt sau cập nhật |

## Kiểm tra tự động

- Nhóm kiểm thử BE `KiemThu.Chat`: **33 đạt, không bỏ qua**, gồm database SQL Server riêng `ChatKiemThu_SuaLoi_20261217`, fixture tự dọn.
- FE chat: **14 đạt**, gồm hai kiểm thử hồi quy mới cho menu và cảnh báo, cùng 12 ca đồng bộ/gửi/đọc/bản nháp trước đó.
- Không chép mật khẩu, token, tệp upload hoặc database phát triển vào Git.

## Quy trình Git

Hai repository FE/BE hiện trên `main`; fetch trước thay đổi xác nhận không lệch `origin/main`. Commit các thay đổi giao diện đã được yêu cầu trong phiên cùng bản nâng cấp chat; pull main rồi push thường, không force push.

Các tính năng mở rộng phần 3–4 được thực hiện sau checkpoint bản sửa để có mốc quay lui rõ ràng.

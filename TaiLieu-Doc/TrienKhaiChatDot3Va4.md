# Tiến độ nhắn tin phần 3–4

Mốc trước mở rộng: FE main `5193e2a`, BE main `fc31e7b`, đã pull/push. Các sửa F01–F04 có 33 kiểm thử BE và 14 kiểm thử FE đạt. Không nhập hệ mã quyền VPDT; giữ chính sách HRM và quyền thành viên nhóm.

## Danh mục triển khai

- [x] Tìm kiếm tin theo nội dung, mở cửa sổ ngữ cảnh; có nút trở về tin mới nếu còn phần lịch sử phía sau.
- [x] Thư viện ảnh/tệp/liên kết toàn hội thoại theo mốc phân trang; gửi tối đa 10 tệp với trạng thái và thử lại từng tệp.
- [x] Ghim tối đa 5 tin và 5 hội thoại; tắt toast tin mới, đánh dấu chưa đọc và thoát hội thoại đang xem.
- [x] Biểu cảm; chuyển tiếp tối đa 5 tin × 5 hội thoại, chống gửi trùng và trả kết quả từng cặp.
- [x] Mốc đã đọc của thành viên; đang nhập và trạng thái kết nối chỉ trong hội thoại chung.
- [x] Bình chọn: tạo, thêm lựa chọn, đổi/rút phiếu, nhiều lựa chọn, hạn chót và đóng theo quyền.
- [x] Nhắc hẹn lưu SQL, xử lý đến hạn qua inbox/outbox; nhãn riêng và mẫu trả lời nhanh được bảo vệ.
- [x] Tạo/liên kết nhiệm vụ qua form công việc cá nhân hiện có, quyền đọc được xác nhận riêng qua Dự án cho từng người xem.
- [x] Migration bổ sung đã áp dụng sau sao lưu COPY_ONLY/CHECKSUM và RESTORE VERIFYONLY thành công.

## Nguyên tắc dữ liệu

- Không xóa bảng/cột hoặc khởi tạo lại dữ liệu cũ. Tin một tệp hiện tại tiếp tục đọc được.
- Nội dung chat vẫn bảo vệ bằng Data Protection. Tìm kiếm giải mã phía service trong phạm vi được phép, không thêm bản nội dung rõ vào DB/Redis/RabbitMQ.
- Mọi API kiểm tra tài khoản, thành viên, trạng thái hội thoại và mốc lịch sử. Tùy chọn cá nhân không làm lộ trạng thái cho người khác.
- Tệp chuyển tiếp phải được sao chép qua kho tệp có kiểm tra quyền, không dùng lại URL/ID tệp để vượt ranh giới hội thoại.
- Liên kết nhiệm vụ chỉ trả thông tin mà người đang xem có quyền truy cập; không tự cấp quyền hoặc tạo transaction xuyên DB.

## Chạy và cập nhật

Trong thư mục BE, dùng cấu hình Docker hiện có:

```powershell
docker compose --env-file .env.bon-service -f docker-compose.yml -f docker-compose.bon-service.yml up -d --build
```

FE tiếp tục chạy theo lệnh phát triển hiện có. Khi pull trên máy đang có dữ liệu, phải sao lưu trước migration. Không dùng `down -v`, không reset DB. Migration `20261217154732_MoRongChatTienIchVaNghiepVu` chỉ thêm 12 bảng tiện ích và cột `LaChuyenTiep`; không sửa/xóa dữ liệu HRM cũ.

Bản sao lưu local: `KiemTraChay/ChatDot3Va4-20261217/TruocMigration.bak` (bị Git bỏ qua). SHA256: `D8714D79AA958B8A15D74B72C8FD160C0BEADD7B325598273ED5DE6FA5D90DC4`.

Ngay trước và sau migration, số dòng bảng cũ giữ nguyên: `Chat_HoiThoai=5`, `Chat_ThanhVien=14`, `Chat_TinNhan=11`, `Chat_NhatKy=32`. Các bản ghi KT_CHAT34 phát sinh sau đó là dữ liệu kiểm thử bổ sung.

## Kiểm chứng và sửa lỗi phát hiện trong đợt 3–4

- Bộ BE: **49/49 đạt**, chạy SQL Server thật trên DB `ChatKiemThu_*` riêng: tìm kiếm/ngữ cảnh, lịch sử, thu hồi, biểu cảm, ghim, nhãn riêng, nhắc hẹn, multi-file, chuyển tiếp bản sao tệp, trạng thái phiên, cửa sổ đồng bộ và kiểm tra quyền nhiệm vụ qua HTTP.
- Bộ FE: **27/27 đạt**, chạy ChromeHeadless: chọn A→B→A, giữ bản nháp, gửi lại cùng khóa, tệp đang tải/lỗi, tìm tiếp theo cursor, phản hồi tìm kiếm cũ, tắt toast, menu hẹp, ngữ cảnh không khóa tin mới và phản hồi đồng bộ cũ không ghi đè cửa sổ tìm vừa mở.
- Build phát triển FE và build/publish BE thành công. Cảnh báo CSS có sẵn ở `src/styles.css:3876` chưa thuộc thay đổi này.

| Lỗi tìm thấy khi kiểm thử tay | Sửa và đối chiếu |
| --- | --- |
| Mở kết quả tìm gần tin mới nhất vẫn giữ mốc trên, tin mới về sau không hiện | Chỉ giữ mốc trên nếu thực sự còn tin phía sau; thêm kiểm thử ngữ cảnh → đồng bộ nhận tin mới |
| Menu tin của mình mở sang trái, tràn dưới thanh điều hướng trên màn hẹp | Đặt menu cố định theo vị trí nút và giới hạn viewport; đã bấm mở nhiệm vụ thành công tại viewport hẹp |
| Thêm phương án mới báo xung đột giả | Đánh dấu entity Added rõ ràng, để EF tự nối quan hệ một lần; kiểm thử lưu rồi xóa tracking và đọc lại từ SQL |

Đối chiếu tay dùng KT_NV_A và KT_NV_B: A tạo bình chọn, A chọn 09:00, B chọn 14:00; mỗi phương án có 1 phiếu, B không có nút đóng bình chọn của A trong chat riêng. Nhãn và mẫu trả lời của A không xuất hiện cho B. Nhắc hẹn A đặt 23:18 đã đổi sang “Đã gửi thông báo”, badge thông báo tăng 13→14 khi A đã rời màn chat để tạo việc.

A tạo nhiệm vụ từ tin `KT_CHAT34_NHIEMVU` bằng form công việc HRM cũ, lưu và liên kết thành công; A đọc được tóm tắt, B chỉ thấy “Chưa có nhiệm vụ liên kết trong phạm vi truy cập của bạn.” Không tự cấp quyền xem việc cho thành viên chat.

Đối chiếu tay bổ sung trên Docker cập nhật:

| Kịch bản | Kết quả quan sát |
| --- | --- |
| B thêm lựa chọn khi được cho phép | 16:00 xuất hiện đúng một lần, 0 phiếu; A đọc lại thấy cùng lựa chọn |
| A đóng bình chọn | Nhãn “Đã đóng”, checkbox bị khóa, không còn nút lưu phiếu/thêm phương án |
| B gửi TXT + PNG cùng tin | Hai trạng thái tải riêng, một tin có đủ hai tệp |
| B chuyển tiếp tin đa tệp vào chat KT hiện tại | “Đã chuyển tiếp 1 tin nhắn”, tin mới có dấu chuyển tiếp và đủ hai tệp |
| Thư viện toàn hội thoại | Hiện tin gốc và bản chuyển tiếp; TXT tải được, PNG từ bản chuyển tiếp mở lớp xem ảnh |
| B biểu cảm và ghim tin của A trong chat riêng | 👍 1 và “Đã ghim”, xuất hiện ở Tin ghim của A/B |
| Tùy chọn cá nhân B | Ghim và tắt thông báo hiển thị tại danh sách; đánh dấu chưa đọc thoát về danh sách có số 1. Sau đó mở lại và hoàn nguyên ghim/tắt thông báo |
| Menu tại viewport rộng 390px | Nút Nhiệm vụ nằm x=79..312 trong viewport 390; phần tử trên cùng đúng là nút này. Viewport đã reset về mặc định |
| A tìm KT_B_TRA_LOI → mở ngữ cảnh → gửi KT_CHAT34_NGU_CANH → đồng bộ | Tin mới vẫn hiển thị sau đồng bộ |

Kết thúc kiểm thử đang ở KT_NV_A trong màn Nhắn tin; không đổi mật khẩu hoặc quyền HRM của tài khoản nào. Không đăng nhập được admin gốc bằng thông tin đã thử trước đó nên không tuyên bố đã khôi phục phiên admin.

Quan sát ngoài phạm vi chat: trang Hồ sơ của tôi của KT_NV_B có badge “Khóa” dù đăng nhập được. Đây mới là dấu hiệu bất nhất hiển thị; chưa kết luận tài khoản thực sự bị khóa, chưa sửa nghiệp vụ/tài khoản nhân sự trong đợt này.

## Phạm vi vận hành và giới hạn

- Trạng thái online/đang nhập là tín hiệu tạm của người đang mở chat, hết hạn sau 8 giây, đọc tối đa mỗi 5 giây. Registry hiện dùng một replica Thông báo như kiến trúc sẵn có; chưa tuyên bố hỗ trợ nhiều replica.
- Tìm kiếm nội dung mã hóa quét tối đa 1.000 tin/lượt, có cursor để tìm tiếp; chưa có chỉ mục toàn văn rõ. Tìm thư viện theo loại trên toàn lịch sử được phép, không chỉ phần đã tải ở FE.
- Danh sách bình chọn tối đa 100, lịch sử nhắc hẹn tối đa 200; nhắc đang chờ tối đa 100, mẫu riêng tối đa 100, nhãn tối đa 50. Chưa có phân trang riêng cho lịch sử bình chọn/nhắc quá các mức này.
- Không thêm thông báo đẩy hệ điều hành khi đóng toàn ứng dụng. Tắt thông báo là tùy chọn toast tin mới; số chưa đọc vẫn giữ để người dùng không bỏ sót dữ liệu.
- Tạo việc và liên kết chat là hai thao tác độc lập. Nếu bước liên kết lỗi, banner giữ ID việc vừa tạo và có nút thử liên kết lại, không tạo thêm một nhiệm vụ.
- Các thao tác phá hủy như giải tán nhóm/tài khoản thật không được dùng để thử trong đợt này. Dữ liệu giả KT_CHAT34 được giữ lại cho chủ dự án đối chiếu.

# Kiến trúc và luồng dữ liệu hệ thống quản lý nhân sự

Bộ sơ đồ mô tả **phương án thiết kế đề xuất cho môn học**, gồm bốn service nghiệp vụ: Nhân sự và tổ chức, Nghỉ phép, Dự án và công việc, Thông báo nội bộ. API Gateway, Redis, RabbitMQ và SQL Server là thành phần hạ tầng. Các API, khóa cache và trạng thái trong sơ đồ là hợp đồng minh họa cần thống nhất khi thiết kế chi tiết, chưa phải cam kết rằng code hiện tại đã triển khai.

## Các sơ đồ và cách sử dụng

| Tệp | Nội dung | Phù hợp sử dụng |
| --- | --- | --- |
| `01-KienTrucTongThe.png` | Giao diện, Gateway, bốn service, bốn database, Redis, RabbitMQ và trách nhiệm chung | Slide kiến trúc tổng thể |
| `02-LuongTraCuuRedis.png` | JWT, kiểm quyền, cache HIT/MISS, SQL, TTL và xử lý khi Redis lỗi | Slide luồng truy vấn / tối ưu đọc |
| `03-LuongNghiPhepThongBao.png` | Quyết định đơn nghỉ, giao dịch cục bộ, Outbox, publisher confirm, consumer và ACK | Slide phối hợp nghiệp vụ qua sự kiện |
| `04-LuongTiepNhanDuAn.png` | Tiếp nhận nhân viên, API nội bộ của Dự án, kết quả thành công, thất bại, PENDING và đối soát | Slide quy trình nhiều bước và xử lý lỗi |

Mỗi sơ đồ có bản SVG cùng tên để phóng lớn mà vẫn sắc nét. Mở `KienTrucVaLuongNghiepVu.drawio` trong diagrams.net / draw.io để sửa từng khối, chữ và đường nối; tập tin có bốn trang tương ứng. PNG dùng để chèn vào Word và PowerPoint. Sơ đồ 03 có nhiều bước, nên trình bày trên trang ngang hoặc tách phần đồng bộ và phần sự kiện thành hai slide khi thuyết trình.

## 1 Trách nhiệm các thành phần

| Thành phần | Trách nhiệm đề xuất | Dữ liệu hoặc kết quả |
| --- | --- | --- |
| Angular | Đăng nhập, nhập dữ liệu, gửi yêu cầu và hiển thị kết quả theo quyền | Gửi Bearer JWT cho các API cần xác thực |
| API Gateway | Điểm vào của API từ giao diện; kiểm JWT, định tuyến, gắn / chuyển mã tương quan, giới hạn thời gian chờ | Chuyển yêu cầu tới đúng service; giữ mã lỗi nghiệp vụ có ý nghĩa |
| Service Nhân sự | Hồ sơ, tổ chức, tài khoản, cấp JWT và điều phối tiếp nhận nhân viên | Database Nhân sự; tiến trình tiếp nhận; Outbox |
| Service Nghỉ phép | Tạo đơn, xác định người duyệt, xét quyền, duyệt / từ chối / hủy theo trạng thái | Database Nghỉ phép; lịch sử; Outbox |
| Service Dự án và công việc | Dự án, thành viên, giao việc, tiến độ, kết quả và đánh giá | Database Dự án; kết quả theo mã yêu cầu; Outbox |
| Service Thông báo | Gửi tin nội bộ, tiếp nhận sự kiện, tạo hộp thư, quản lý người nhận và trạng thái đọc | Database Thông báo; lịch sử; mã sự kiện đã xử lý |
| Redis | Cache danh mục Nhân sự ít thay đổi, được service đọc / ghi theo cache-aside | Dữ liệu tạm có TTL; SQL vẫn là nguồn chính |
| RabbitMQ | Định tuyến sự kiện từ service phát tới hàng đợi của Thông báo | Exchange, queue bền, cơ chế xác nhận và queue lỗi |
| SQL Server | Có thể chạy một tiến trình chứa bốn database tách biệt trong môi trường học phần | Mỗi service có tài khoản kết nối chỉ cho database tương ứng |

Gateway kiểm token không thay thế kiểm quyền trong service. Gateway không quyết định ai được duyệt một đơn cụ thể. Các API nội bộ dùng danh tính service và quyền gọi rõ ràng; tiền tố `/internal` tự nó không tạo ra bảo mật. Chỉ các route công khai đã khai báo được đưa qua Gateway; API nội bộ được giới hạn trong mạng triển khai.

Đăng nhập được đặt trong service Nhân sự ở phạm vi ban đầu. JWT được kiểm chữ ký, bên phát hành, đối tượng nhận và thời hạn bằng cấu hình khóa tin cậy; không cần gọi service Nhân sự chỉ để xác minh chữ ký mỗi yêu cầu. Quyền phụ thuộc tài nguyên hoặc trạng thái hiện tại vẫn được kiểm bằng dữ liệu có thẩm quyền.

## 2 Luồng truy vấn qua Redis

Ví dụ người dùng cần danh mục phòng ban:

1. Angular gửi `GET /api/phong-ban` kèm Bearer JWT tới Gateway.
2. Gateway kiểm token rồi định tuyến tới service Nhân sự, kèm `CorrelationId` để truy vết.
3. Service kiểm token và quyền tra cứu trước khi sử dụng cache.
4. Service đọc khóa minh họa `nhan-su:phong-ban:danh-sach` trong Redis.
5. Khi có dữ liệu còn hạn, service trả bản cache. Khi chưa có hoặc hết hạn, service đọc SQL, lưu cache với TTL rồi trả kết quả.
6. Khi cập nhật danh mục, service lưu SQL thành công rồi xóa khóa liên quan. TTL minh họa là 5 phút, có thể cấu hình lại sau khi đánh giá nhu cầu.

Đây là cache cho danh mục dùng chung. Nếu kết quả khác nhau theo người dùng, phòng ban hoặc bộ lọc, khóa phải bao gồm đúng phạm vi đó; không dùng chung một khóa cho dữ liệu có quyền xem khác nhau. Không cache mật khẩu, kết quả duyệt đơn, tiến trình tiếp nhận hoặc quyết định quyền trong khóa danh mục này.

Khi Redis lỗi, service có thể bỏ qua cache và đọc SQL. Nếu SQL cũng lỗi thì trả lỗi phù hợp, không dùng một phản hồi thành công giả. TTL và xóa khóa chỉ tạo mức nhất quán phù hợp cho dữ liệu chấp nhận trễ; cache-aside không bảo đảm mọi lần đọc đều thấy thay đổi mới nhất. Những quyết định cần dữ liệu hiện tại phải đọc nguồn có thẩm quyền.

Tham chiếu: [Microsoft Cache-Aside pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/cache-aside).

## 3 Luồng nghỉ phép và thông báo

Quản lý gửi quyết định cho một đơn đang chờ qua Angular → Gateway → Nghỉ phép. Service đọc đơn, tra cứu thông tin thẩm quyền cần thiết từ Nhân sự và kiểm tra người thao tác, trạng thái, điều kiện chuyển trạng thái. Dùng kiểm soát cập nhật đồng thời, ví dụ `rowversion`, để tránh hai quyết định cùng ghi đè nhau.

Trong **một transaction của database Nghỉ phép**, service cập nhật đơn, ghi lịch sử và thêm sự kiện vào bảng Outbox. Khi commit thành công, API có thể trả kết quả ngay. Việc tạo thông báo không nằm trong transaction chung giữa hai database.

Tác vụ nền trong cùng service đọc Outbox chưa gửi và publish tới RabbitMQ. Sự kiện minh họa gồm `MaSuKien`, `LoaiSuKien`, `MaDon`, `PhienBan`, `ThoiDiem`, `NguoiNhanIds` và `CorrelationId`; chỉ đưa trường cần thiết, không sao chép toàn bộ hồ sơ hoặc lý do nhạy cảm vào thông báo mặc định. Sau publisher confirm và kiểm tra định tuyến thành công, tác vụ mới đánh dấu Outbox đã gửi. Cấu hình exchange / queue bền, thông điệp persistent và xử lý publish không có queue nhận, chẳng hạn dùng mandatory và xử lý returned message.

Consumer Thông báo nhận sự kiện, mở transaction trong database riêng, ghi nội dung, người nhận và mã sự kiện đã xử lý. Có khóa duy nhất theo mã sự kiện và người nhận / loại tin phù hợp để chịu được gửi lại. Chỉ ACK sau khi transaction commit. Nhận lại một sự kiện đã xử lý thì không tạo tin trùng.

Nếu service chết sau khi đã publish nhưng chưa ghi trạng thái Outbox, sự kiện có thể được gửi lại; không tuyên bố cơ chế này là “exactly once”. Lỗi tạm thời được đưa qua lịch retry / backoff có giới hạn; lỗi quá ngưỡng chuyển DLQ để điều tra và xử lý lại, tránh requeue liên tục. Nếu cần giữ thứ tự theo một đơn, sự kiện phải có phiên bản và consumer phải áp dụng quy tắc xử lý thứ tự phù hợp.

Người dùng đọc hộp thư qua Angular → Gateway → API Thông báo → database Thông báo. `GET /api/thong-bao` chỉ trả tin của người dùng hiện tại; đánh dấu đã đọc cập nhật bản ghi người nhận tương ứng. ACK của consumer là xác nhận xử lý thông điệp, không phải trạng thái người dùng đã đọc.

Tham chiếu: [AWS Transactional Outbox](https://docs.aws.amazon.com/prescriptive-guidance/latest/cloud-design-patterns/transactional-outbox.html), [RabbitMQ Publisher Confirms and Consumer Acknowledgements](https://www.rabbitmq.com/docs/confirms).

## 4 Luồng tiếp nhận nhân viên và phân dự án

Service Nhân sự điều phối quy trình, lưu tiến trình và hồ sơ tạm PENDING trong database của mình rồi gọi API nội bộ của Dự án. Lệnh phân dự án mang `MaYeuCau` xuyên suốt, thông tin nhân viên tối thiểu và thông tin xác thực của service gọi. Dự án xác minh nguồn gọi, tiến trình, điều kiện dự án và quy tắc trùng thành viên; ghi kết quả trong database của mình.

Quy tắc thông thường chỉ chấp nhận nhân viên đang hoạt động. Trường hợp PENDING của tiếp nhận là ngoại lệ có kiểm soát: chỉ API nội bộ dành cho tiếp nhận, đúng mã tiến trình và danh tính service được phép gọi. Thành viên vừa phân chưa được thực hiện nghiệp vụ khi hồ sơ Nhân sự chưa ACTIVE.

| Kết quả bước Dự án | Cách xử lý đề xuất |
| --- | --- |
| Thành công đã xác nhận | Nhân sự lưu hồ sơ ACTIVE, tiến trình COMPLETED và Outbox trong một transaction cục bộ; trả 201; phát thông báo sau commit |
| Lỗi nghiệp vụ xác định, chưa có thành viên | Ghi FAILED và kết thúc hồ sơ tạm theo quy tắc; trả lỗi 4xx phù hợp |
| Cần hoàn tác sau khi đã có thành viên | Điều phối bù trừ theo thứ tự ngược; gỡ phần thành viên trước, xử lý hồ sơ sau; lưu tiến trình để tiếp tục nếu bị gián đoạn |
| Timeout hoặc mất phản hồi | Giữ PENDING, trả 202 kèm địa chỉ tra cứu tiến trình nếu điều phối viên còn trả lời được; đối soát theo mã yêu cầu |

Timeout không chứng minh phía Dự án chưa ghi dữ liệu. Tác vụ nền tra cứu kết quả theo mã yêu cầu; nếu đã thành công thì hoàn tất bước tiếp theo, nếu chưa nhận thì gửi lại cùng mã, nếu chưa xác định thì tiếp tục theo dõi. Hết số lần tự động thử có thể chuyển sang trạng thái cần xử lý thủ công, không tự suy ra kết quả thất bại.

Mã yêu cầu chống trùng phải được ràng buộc với người gọi, loại thao tác và nội dung đầu vào. Gửi lại cùng mã nhưng payload khác phải bị từ chối; kết quả được lưu bền trong SQL và có ràng buộc duy nhất. Redis không giữ bản duy nhất của tiến trình hoặc quyết định bù trừ.

Nếu Gateway hết thời gian chờ trước khi nhận được phản hồi 202 / 201, giao diện vẫn tra cứu bằng mã yêu cầu đã gửi; không tự tạo một lần tiếp nhận mới. Kết quả API trạng thái phải được kiểm quyền để người khác không đọc được hồ sơ hoặc tiến trình không thuộc phạm vi của họ.

## 5 Các API minh họa để trình bày

| API qua Gateway | Service xử lý | Kết quả chính |
| --- | --- | --- |
| `POST /api/xac-thuc/dang-nhap` | Nhân sự | Kiểm tài khoản, cấp JWT có thời hạn |
| `GET /api/phong-ban` | Nhân sự | Danh mục có cache Redis sau kiểm quyền |
| `POST /api/nghi-phep` | Nghỉ phép | Đơn chờ duyệt, lịch sử và sự kiện gửi người duyệt |
| `PATCH /api/nghi-phep/{id}/quyet-dinh` | Nghỉ phép | Quyết định hợp lệ, lịch sử và sự kiện gửi người nộp |
| `POST /api/du-an/{id}/thanh-vien` | Dự án | Thành viên hợp lệ, không trùng |
| `POST /api/du-an/{id}/nhiem-vu` | Dự án và công việc | Nhiệm vụ được giao cho thành viên phù hợp |
| `GET /api/thong-bao` | Thông báo | Hộp thư của người dùng hiện tại |
| `GET /api/thong-bao/chua-doc/dem` | Thông báo | Số tin chưa đọc của người dùng hiện tại |
| `PATCH /api/thong-bao/{id}/da-doc` | Thông báo | Đổi trạng thái đọc của người nhận hiện tại |
| `POST /api/thong-bao` | Thông báo | Gửi tin nội bộ tới phạm vi người gửi được phép |
| `POST /api/tiep-nhan` | Nhân sự điều phối | Hoàn tất / đang xử lý / lỗi xác định theo tiến trình |
| `GET /api/tiep-nhan/{maYeuCau}` | Nhân sự | Trạng thái tiến trình trong phạm vi được phép |

Các API nội bộ, ví dụ `POST /internal/du-an/{id}/thanh-vien` và `GET /internal/yeu-cau/{maYeuCau}`, phục vụ sự phối hợp giữa service, không phải API Angular gọi trực tiếp. Số endpoint có thể tăng khi hoàn thiện ca sử dụng; bộ sơ đồ tập trung giải thích luồng dữ liệu và ranh giới trách nhiệm.

## Gợi ý lời trình bày ngắn

“Hệ thống gồm bốn service nghiệp vụ với database riêng. Người dùng làm việc trên Angular và gửi API qua Gateway. Service kiểm quyền, thực hiện nghiệp vụ và chỉ ghi database do mình sở hữu. Redis hỗ trợ truy vấn danh mục ít thay đổi. Các nghiệp vụ phát sự kiện qua Outbox và RabbitMQ để service Thông báo tạo hộp thư. Quy trình tiếp nhận nhân viên cần phối hợp Nhân sự và Dự án; khi chưa biết kết quả, hệ thống giữ tiến trình để kiểm tra lại thay vì tạo dữ liệu trùng.”

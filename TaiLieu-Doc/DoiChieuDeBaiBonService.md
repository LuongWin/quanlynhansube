# Kiểm toán bốn service và đối chiếu đề bài

Ngày kiểm tra: 14/12/2026. Đối chiếu trực tiếp với `bai-tap-lon-yeu-cau-gui-sinh-vien_1.docx` do người dùng cung cấp. Đây là kết quả kiểm tra kỹ thuật, không phải xác nhận điểm của giảng viên.

**Kết luận:** bốn service đã chạy cùng Gateway, có dữ liệu riêng và có sử dụng Redis/RabbitMQ thực tế. Chưa đủ căn cứ kết luận đáp ứng toàn bộ đề bài; cần hoàn thiện luồng nhiều bước, cách dựng hệ thống, quy ước API và hồ sơ nộp.

## 1. Mốc Git và phạm vi kiểm tra

- Đã push phần Thông báo: BE `19de988`, FE `4e79ed2`, cùng tag `thong-bao-chay-on` trên hai repo.
- [BE trên GitHub](https://github.com/LuongWin/quanlynhansube), [FE trên GitHub](https://github.com/LuongWin/quanlynhanfe).
- Kiểm tra stack Docker `nhansu-moi` của dự án mới. Không sửa hoặc dọn dự án gốc ở ổ C, database nền `NhanSuMoiNen` hoặc ứng dụng khác trên máy.
- Trước dọn đã có 348 kiểm tra hồi quy đạt ở mốc Thông báo: [báo cáo chi tiết](KetQuaTachThongBao.md). Sau dọn chạy thêm 17 kiểm tra cơ bản và các phép đo hạ tầng; không gọi đó là chạy lại toàn bộ 348 kiểm tra.

## 2. Trạng thái chạy thực tế

| Thành phần | Kết quả cuối lượt kiểm tra |
| --- | --- |
| Gateway, Nhân sự, Nghỉ phép, Dự án, Thông báo | 5 container chạy, healthy |
| SQL Server, Redis, RabbitMQ | 3 container chạy, healthy |
| Bốn container migration | Kết thúc thành công, exit code 0 |
| Bốn probe database qua Gateway | HTTP 200 |
| Kiểm tra sau dọn | 17/17 đạt |
| OutboxMessage của bốn database | Đều bằng 0 |
| Bốn queue Thông báo đang dùng | Mỗi queue có 1 consumer; ready/unacked đều bằng 0 |

Các kiểm tra sau dọn gồm đăng nhập, hồ sơ, danh mục, đọc dữ liệu của bốn phân hệ, chặn truy cập vô danh và ba yêu cầu sai dữ liệu trả 400. Không tạo thêm dữ liệu nghiệp vụ hợp lệ trong bộ 17 kiểm tra này.

Script: [KiemTraSauDonDuLieu.ps1](../Scripts/KiemTraSauDonDuLieu.ps1). Kết quả máy tại `KiemTraChay/KiemToan/` được bỏ qua bởi Git vì chứa dữ liệu vận hành và bản sao lưu.

## 3. Dọn dữ liệu có đối chiếu

Chỉ nhận diện tài khoản thử khi đồng thời có dấu hiệu tên đăng nhập `kn...`, email `@example.invalid` và họ tên kiểm thử KN; lấy ID để đối chiếu dữ liệu phụ thuộc. Kiểm tra quan hệ trước khi xóa, xóa trong transaction, giữ admin và danh mục.

| Dữ liệu | Đã dọn | Còn lại |
| --- | ---: | ---: |
| Tài khoản / hồ sơ thử | 42 / 42 | 1 / 1, admin |
| Dự án | 10 | 0 |
| Công việc | 15 | 0 |
| Đơn từ | 25 | 0 |
| Thông báo | 85 | 0 |
| Hộp thư người nhận | 169 | 0 |
| Phòng ban / chức vụ / vai trò | 0 | 5 / 6 / 4 |

Trước dọn đã dừng API, xác nhận outbox hết tin chờ và sao lưu cả bốn database bằng COPY_ONLY/CHECKSUM. Bốn bản `.bak` có tiền tố `TruocDon_20261214204648_` nằm tại `KiemTraChay/KiemToan/`; đều đã qua `RESTORE VERIFYONLY WITH CHECKSUM`. Đây là kiểm tra tính toàn vẹn bản sao lưu, chưa phải diễn tập phục hồi sang database khác.

Đã xóa 75 mục cache có định danh fixture, giữ cache admin và dữ liệu thu hồi token. Không chạy FLUSHALL. Đã lưu lại ba message thử phiên bản 99 ở queue lỗi, xác nhận ID thuộc fixture rồi mới dọn queue lỗi đó. Không xóa các queue cũ `account-events`, `project-events`, `chat-messages`; chúng hiện rỗng và không có consumer.

Phép thử RabbitMQ sau dọn tạo đúng một thông báo tạm cho admin; đã xác nhận hộp thư và consumer xử lý, rồi xóa đúng thông báo tạm theo ID. Kiểm tra SQL cuối xác nhận cả thông báo, hộp thư và outbox đều bằng 0.

## 4. Redis và RabbitMQ có được sử dụng không?

### Redis: có

Nhân sự sử dụng cache cho xác thực/tài khoản và phiên làm việc. Các API kiểm tra blacklist token qua Redis; Thông báo còn kiểm tra token trước lúc gửi tín hiệu tới kết nối SignalR. Đây là dữ liệu cache/xác thực, không thay thế database nghiệp vụ.

Trong cửa sổ chạy 17 kiểm tra, `total_commands_processed` tăng 5746 → 5782, `keyspace_hits` tăng 165 → 167. Có thao tác đọc cache thành công; bộ đếm là toàn Redis nên không quy toàn bộ 36 lệnh cho riêng một request. Bằng chứng số đo: `KiemTraChay/KiemToan/RedisSuDung.json`; phần đăng ký và dùng Redis nằm trong mã của các API, ví dụ [Program Thông báo](../src/DichVu/ThongBao.Api/Program.cs).

### RabbitMQ: có

Nhân sự, Nghỉ phép và Dự án phát sự kiện qua outbox. Thông báo nhận qua ba queue cố định, lưu hộp thư; tín hiệu giao diện tiếp tục đi qua queue hiển thị sau khi dữ liệu đã commit.

Phép thử mới: gửi thông báo hợp lệ cho admin, xác nhận hộp thư đã lưu; số ACK của queue `nhansu-moi-thongbao-hienthi` tăng **44 → 45**, sau đó ready/unacked = 0 và consumer = 1. Bằng chứng: `RabbitMqSuDung.json`. Đây là xác nhận có xử lý message thật, không chỉ xác nhận container đang chạy.

Consumer có retry 200/1000/3000 ms, EF inbox/outbox và chống trùng bằng `MaSuKien`; message lỗi sau retry đi `_error`. Bằng chứng mã nguồn: [Program](../src/DichVu/ThongBao.Api/Program.cs), [lưu sự kiện](../src/DichVu/ThongBao.Api/TiepNhan/LuuThongBaoSuKien.cs). Kiểm tra trùng và DLQ thuộc bộ phụ thuộc ở mốc Thông báo, không cố tình tạo thêm tin lỗi sau khi đã dọn sạch.

Redis không phải yêu cầu bắt buộc riêng trong đề. RabbitMQ có consumer idempotent và DLQ là một hạng mục điểm cộng; điểm thực tế do giảng viên chấm.

## 5. Đối chiếu tám yêu cầu bắt buộc

| Mục | Đánh giá | Bằng chứng và phần cần hoàn thiện |
| --- | --- | --- |
| 1. Bài toán, người dùng, ít nhất 5 quy tắc | Có trong tài liệu kỹ thuật; cần đưa vào báo cáo nộp | Bài toán quản lý nhân sự; admin, quản lý, nhân viên. Các quy tắc tiêu biểu liệt kê bên dưới. |
| 2. Phân rã theo nghiệp vụ, source/data riêng | Đạt phần kỹ thuật đã kiểm chứng | Bốn API, bốn DB và login ứng dụng riêng; thư viện chung chỉ là hợp đồng. Nhóm 4 người được yêu cầu tối thiểu 3 service, không tính Gateway; hiện có 4. [Bảng phân chia](PhanChiaBonService.md). |
| 3. Mỗi service ≥4 REST endpoint, 4xx nghiệp vụ, tệp OpenAPI | Đủ số lượng và đã có tệp; chưa chốt chuẩn REST/status | Xuất OpenAPI trực tiếp từ bốn API đang chạy. Đếm operation: Nhân sự 54, Nghỉ phép 8, Dự án 20, Thông báo 9; gồm cả endpoint nội bộ/health nếu có. Có lỗi nghiệp vụ 4xx trong các bộ hồi quy. Nhưng tạo trùng tên đăng nhập đang trả 500 thay vì 400/409; cần sửa và rà soát các route kế thừa base. |
| 4. Gateway là điểm vào, không chứa luật nghiệp vụ | Đạt trong triển khai Docker hiện tại | Chỉ Gateway công khai cổng API ra host, các API nghiệp vụ ở mạng nội bộ. Gateway định tuyến/CORS; endpoint nội bộ không được proxy. |
| 5. Timeout, retry, lỗi 4xx/503/504, địa chỉ môi trường, GET /health | Đạt một phần | Các HTTP client gọi nguồn có timeout 5 giây, URL từ cấu hình môi trường, phân biệt lỗi nguồn. Không tự retry mù thao tác POST; cơ chế thử lại qua Idempotency-Key được mô tả. Broker có retry hữu hạn. Hiện có `/health/live`, `/health/ready` và alias Gateway, chưa có đúng `GET /health` trên từng service; cần bổ sung và ghi rõ quy tắc retry cho từng loại HTTP. |
| 6. Luồng ≥2 service, lỗi giữa chừng có hoàn tác hoặc PENDING khi chưa biết kết quả | Chưa đủ bằng chứng để chốt đạt | Có luồng Nghỉ phép/Dự án → outbox → Thông báo, giữ sự kiện khi broker/service nhận ngắt. Tuy nhiên chưa có kịch bản nghiệp vụ thể hiện rõ trạng thái PENDING/hoàn tác theo đúng tiêu chí đề và truy vấn được kết quả khi chưa biết thành công. Cần chọn luồng cụ thể, mô hình trạng thái và demo lỗi trước khi kết luận. Outbox hiện tại không tự chứng minh mọi yêu cầu của mục này. |
| 7. Dockerfile từng service, Compose, một lệnh chạy toàn hệ thống | Đạt một phần | Build ra image/container riêng bằng Dockerfile tham số chung. Hiện cần script chuẩn bị môi trường/DB, env file và Compose overlay; `docker compose up` mặc định mới chạy hạ tầng. Cần chuẩn hóa cách khởi động từ clone sạch và làm rõ Dockerfile cho từng service theo cách hiểu của đề. |
| 8. Postman ≥10, ≥2 thử nghiệm lỗi có số liệu trước/sau | Có bộ kiểm tra; hồ sơ đo cần hoàn thiện | Đã thêm Postman 17 request thành công/lỗi; thực thi tương đương bằng PowerShell đạt 17/17, chưa chạy collection bằng Postman/Newman. Có thử ngắt Nhân sự, Thông báo, RabbitMQ trong các bộ phụ thuộc. Cần gom số liệu trước/sau, thời gian đáp ứng, số tài nguyên/outbox/queue của ít nhất hai kịch bản vào bảng báo cáo có thể tái lập. |

Các quy tắc nghiệp vụ đã có để chọn trình bày:

1. Chỉ người có quyền mới quản lý nhân sự/phòng ban; token đã thu hồi không dùng lại được.
2. Nhân viên chỉ đọc và thao tác đơn thuộc phạm vi cho phép; chặn duyệt đơn không đúng quyền/trạng thái.
3. Người tạo dự án là PM, không bị gỡ khỏi dự án.
4. Không gỡ thành viên còn công việc chưa đóng.
5. Chỉ thành viên phù hợp được giao việc; người nhận phải có hồ sơ hoạt động.
6. Không tự đánh giá công việc của mình; điểm hoàn tất từ 1 đến 5 và phải đi đúng luồng trạng thái.
7. Dự án tạm dừng/kết thúc không nhận thao tác ghi công việc.
8. Gửi toàn công ty chỉ dành cho ADMIN/DIRECTOR; quyền phòng ban/dự án phải đúng phạm vi.
9. Mỗi người nhận chỉ có một hộp thư cho một tin; đánh dấu đọc lặp không đổi thời điểm đọc đầu tiên.
10. Cùng Idempotency-Key và payload trả lại cùng kết quả; đổi payload với khóa cũ trả 409.

## 6. Tệp phục vụ kiểm tra và nộp bài

- OpenAPI: [Nhân sự](OpenAPI/nhansu.json), [Nghỉ phép](OpenAPI/nghiphep.json), [Dự án](OpenAPI/duan.json), [Thông báo](OpenAPI/thongbao.json). Đây là snapshot hiện tại, cần xuất lại khi đổi API.
- Postman: [KiemTraBonService.postman_collection.json](Postman/KiemTraBonService.postman_collection.json). Biến `gatewayUrl` mặc định `http://localhost:5214`; request đăng nhập tự lấy token cho các request sau. Chỉ chứa tài khoản demo phát triển, không lưu token thật.
- Hướng dẫn dựng: [HuongDanBonService.md](HuongDanBonService.md).
- Hồi quy và thử lỗi: [Nhân sự](KetQuaTachNhanSu.md), [Nghỉ phép](KetQuaTachNghiPhep.md), [Dự án/công việc](KetQuaTachDuAnCongViec.md), [Thông báo](KetQuaTachThongBao.md).

Đã có các tài liệu/PDF cũ trong repo nhưng chưa xác nhận bản báo cáo nộp đạt tối thiểu 30 trang và khớp kiến trúc bốn service cuối cùng. Chưa xác nhận bộ slide tối đa 10 trang. Cần hoàn thiện hai sản phẩm này, khai báo công cụ AI theo đề và chuẩn bị phần giải thích cho từng thành viên.

## 7. Điểm cộng và thứ tự hoàn thiện

| Hạng mục | Hiện trạng |
| --- | --- |
| RabbitMQ + idempotent consumer + DLQ | Đã triển khai và kiểm chứng; đủ cơ sở trình bày xin điểm cộng |
| JWT tại Gateway | Chưa có; JWT hiện kiểm tra tại từng API, chưa phải tại Gateway |
| Circuit Breaker hoặc Bulkhead | Chưa xác nhận có trong hệ thống bốn service |
| CI chạy test hoặc log/giám sát tập trung | Chưa có pipeline CI trong repo; log container hiện tại chưa phải hệ thống log tập trung |

Ưu tiên tiếp theo:

1. Chốt và triển khai một luồng nhiều bước với trạng thái chờ/hoàn tác rõ ràng, có cách thử tình huống không biết kết quả.
2. Chuẩn hóa dựng từ clone sạch bằng lệnh Compose mặc định, khởi tạo DB/migration và cấu hình mẫu; thêm đúng `/health` cho từng service.
3. Sửa lỗi tài khoản trùng trả 500; rà soát REST/status và ghi quy tắc timeout/retry HTTP.
4. Hoàn thiện Postman có kiểm tra nghiệp vụ đầy đủ hơn và bảng đo trước/sau cho tối thiểu hai thử nghiệm lỗi; cập nhật snapshot OpenAPI khi sửa API.
5. Hoàn thiện PDF/slide và phân công demo/vấn đáp; sau phần bắt buộc mới bổ sung JWT Gateway, Circuit Breaker và CI nếu còn thời gian.

Không cần tách thêm service để đáp ứng số lượng của nhóm bốn người. Công việc kế tiếp là hoàn thiện độ tin cậy, khả năng dựng lại và bằng chứng nộp bài.

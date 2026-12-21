# Luồng Nghỉ phép – Thông báo có trạng thái chờ

## Nghiệp vụ và trạng thái

Nhân viên nộp đơn, người duyệt nhận thông báo và Nghỉ phép theo dõi kết quả gửi. Một lần nộp/duyệt/từ chối/hủy có mã sự kiện riêng. Trạng thái gửi không thay thế trạng thái xét duyệt đơn.

```mermaid
sequenceDiagram
    participant NV as Nhân viên
    participant NP as Nghỉ phép / DB riêng
    participant MQ as RabbitMQ
    participant TB as Thông báo / DB riêng
    NV->>NP: Nộp đơn + Idempotency-Key
    NP->>NP: Transaction: đơn + lịch sử + PENDING + outbox
    NP-->>NV: 200, ID đơn đã lưu
    NP->>MQ: DonTuThayDoiEvent (MaSuKien)
    MQ->>TB: Giao sự kiện
    TB->>TB: Transaction: hộp thư + dấu chống trùng + outbox xác nhận
    TB->>MQ: ThongBaoDonTuDaLuuEvent
    MQ->>NP: Xác nhận MaSuKien, DonTuId, ThongBaoId
    NP->>NP: PENDING → COMPLETED
    NV->>NP: GET tiến trình
    NP-->>NV: Trạng thái và ID thông báo khi đã xác nhận
```

`PENDING` nghĩa là chưa nhận được xác nhận bền về kết quả bước Thông báo. Có thể chưa gửi, đang xử lý, hoặc đã lưu nhưng xác nhận chưa tới. Không tự đánh dấu thất bại/success khi hết thời gian chờ. `COMPLETED` chỉ được đặt bởi consumer xác nhận đã đối chiếu đúng sự kiện và đơn.

Chọn chiến lược giữ chờ và phục hồi tiến thay vì xóa đơn để hoàn tác: đơn đã lưu vẫn phải xuất hiện trong danh sách xét duyệt; sự cố thông báo không làm mất yêu cầu nghỉ của nhân viên. Không có transaction hoặc khóa ngoại xuyên hai database.

## Lưu bền và phục hồi

- DB Nghỉ phép thêm `TienTrinhThongBaoDonTu`, khóa chính `MaSuKien`, FK nội bộ tới đơn, rowversion chống ghi đè, snapshot sự kiện và số lần phát theo yêu cầu. Cùng transaction với đơn/lịch sử/outbox; không lưu JWT hay mật khẩu trong snapshot.
- Thông báo tiếp tục chống trùng bằng `SuKienDaXuLy.MaSuKien`, trả đúng ID tin cũ khi nhận lại sự kiện. Xác nhận và tín hiệu giao diện đi qua EF outbox cùng transaction consumer; broker chỉ nhận sau commit.
- Nghỉ phép nhận xác nhận tại queue durable `nhansu-moi-nghiphep-xacnhan-thongbao`. Kiểm tra phiên bản, mã đơn và mã sự kiện; nhận lặp giữ nguyên kết quả/thời điểm hoàn tất. ACK không khớp bị retry rồi đưa vào `_error`; ACK cũ không có tiến trình được bỏ qua để tương thích dữ liệu trước nâng cấp.
- Broker hoặc Thông báo dừng: dữ liệu đơn và PENDING vẫn lưu. Outbox/queue durable tự gửi tiếp khi phục hồi.
- Thông báo đã commit nhưng mất ACK: PENDING được giữ qua restart. Người có quyền thử lại cùng sự kiện gốc; Thông báo tìm kết quả cũ và phát lại ACK, không nhân đôi hộp thư.
- Hai lần thử lại đồng thời được rowversion bảo vệ. Thử quá sớm dưới 5 giây trả 409. Thử một bước đã hoàn tất trả kết quả cũ, không publish thêm.
- Nếu sự kiện vào DLQ vì lỗi hợp đồng/phần mềm, cần sửa nguyên nhân và phát lại đúng sự kiện. PENDING không tự hết hạn; thao tác thử lại không sửa một payload sai và không bảo đảm service lỗi vĩnh viễn sẽ tự phục hồi.

Đây là luồng bất đồng bộ có kết quả truy vấn được theo phương án PENDING của mục 6 đề bài. Không triển khai nhánh hoàn tác ngược và không tuyên bố có bộ điều phối saga chung cho toàn bộ hệ thống.

## API và giao diện

Các route qua Gateway, yêu cầu đăng nhập:

| API | Kết quả |
| --- | --- |
| `POST /api/don-tu/tao-moi` với `Idempotency-Key` | 200 khi đơn đã lưu; có thể chưa hoàn tất bước thông báo. Mất phản hồi thì nộp lại cùng khóa và body để lấy đúng ID cũ. |
| `GET /api/don-tu/{id}/tien-trinh-thong-bao` | 200, danh sách các bước với PENDING/COMPLETED; không xuất snapshot nội bộ. |
| `POST /api/don-tu/{id}/tien-trinh-thong-bao/{maSuKien}/thu-lai` | 202 + Location khi đã tiếp nhận phát lại và vẫn chờ; 200 nếu trước đó hoàn tất; 409 khi thử quá sớm/tranh chấp; 403 ngoài quyền; 404 khi không có đơn/bước. |

Người nộp, người được phân duyệt và ADMIN/DIRECTOR được tra cứu/thử lại. Đọc trạng thái không gọi lại Nhân sự/Thông báo nên vẫn dùng được khi nguồn ngắt, miễn DB Nghỉ phép và xác thực Redis còn sẵn sàng.

FE thêm nút **Tiến trình thông báo** ở Đơn của tôi/Đơn chờ tôi duyệt, hiển thị từng bước, thời điểm, nút cập nhật và thử gửi lại khi chờ. Thông báo tạo đơn chỉ xác nhận đã lưu đơn. Đơn cũ trước migration có danh sách tiến trình rỗng, giao diện nói rõ chưa có dữ liệu; không giả lập COMPLETED.

## Cập nhật và thử nghiệm

Chạy lệnh Compose đầy đủ theo [hướng dẫn](HuongDanBonService.md) với `--build`. Migration `ThemTienTrinhThongBao` chỉ thêm bảng/index, không sửa/xóa đơn cũ. Dựng cả Nghỉ phép và Thông báo để có consumer xác nhận trước khi demo luồng mới.

```powershell
pwsh -NoProfile -File Scripts/KiemTraNghiPhep.ps1
pwsh -NoProfile -File Scripts/KiemTraThongBao.ps1
pwsh -NoProfile -File Scripts/KiemTraTienTrinhThongBao.ps1 -ThuNgatPhuThuoc
```

Chỉ chạy riêng trên stack phát triển `nhansu-moi`. Bộ thử mới dùng fixture do bộ Thông báo vừa tạo, tạm dừng Thông báo/RabbitMQ và tạm tháo đúng binding xác nhận để mô phỏng mất ACK sau commit. Có `finally` khôi phục; không xóa queue/volume. Không chạy lúc thành viên khác đang dùng stack. Kết quả không chứa token tại `KiemTraChay/KetQuaTienTrinhThongBao.json`, số đo HTTP và trước/sau tại `SoLieuTienTrinhThongBao.json`; fixture và log chỉ giữ cục bộ.

## Kiểm chứng thực tế ngày 14/12/2026

| Bộ kiểm tra | Kết quả |
| --- | --- |
| Build solution Gateway + bốn API | Thành công, 0 lỗi biên dịch; còn cảnh báo có sẵn ở Nhân sự/NuGet |
| Docker Nghỉ phép/Thông báo và migration mới | Thành công; database Nghỉ phép có thêm bảng tiến trình |
| Angular development | Thành công; còn cảnh báo CSS có sẵn trong styles.css |
| Hồi quy Nghỉ phép | 67/67 đạt |
| Hồi quy Thông báo | 93/93 đạt |
| Luồng PENDING và thử lỗi mới | 37/37 đạt |
| SignalR và quyền truy cập | 21/21 đạt |
| Kiểm tra nền sạch sau dọn | 17/17 đạt |

Tổng 218 kiểm tra đạt trước khi dọn fixture. Lượt chạy cuối được thực hiện sau khi Docker đã khôi phục đầy đủ. Probe phục hồi chờ phản hồi tối đa 8 giây/lần để tránh timeout quá ngắn trên máy phát triển.

Sau thử nghiệm đã sao lưu/kiểm tra checksum cả bốn DB rồi dọn đúng 6 tài khoản fixture, 1 dự án, 1 công việc, 13 đơn từ và 42 thông báo thử, cùng tiến trình và quan hệ liên quan. Xóa 27 mục cache chứa ID fixture, giữ blacklist. Bản sao lưu có tiền tố `SauThuTienTrinh_` ở `KiemTraChay/KiemToan/`, không lên Git. Nền cuối còn admin và danh mục; kiểm tra sau dọn đạt 17/17, nâng tổng lượt kiểm tra của đợt này lên **235 đạt**.

Đợt này lưu 10 commit cục bộ (8 BE, 2 FE), mốc `luong-nghi-phep-thong-bao-chay-on` trên cả hai repo; chưa push phần mới.

| Tình huống thử lỗi | Khi lỗi/chưa xử lý | Sau phục hồi/xử lý |
| --- | --- | --- |
| Dừng Thông báo, nộp rồi hủy đơn | Hai bước PENDING; chưa có thông báo | Cả hai COMPLETED, đúng 2 thông báo ứng với 2 hành động |
| Dừng RabbitMQ rồi nộp đơn | PENDING, 1 message trong outbox, 0 thông báo | COMPLETED, outbox về 0, đúng 1 thông báo |
| Mất ACK sau khi Thông báo commit | 1 thông báo đã lưu, Nghỉ phép vẫn PENDING; giữ trạng thái qua restart | Thử lại cùng mã sự kiện, số lần gửi 1 → 2, COMPLETED; số thông báo vẫn là 1 |

Đã kiểm tra thêm mất phản hồi nộp đơn (gửi lại cùng Idempotency-Key), hai lần thử lại đồng thời (một 202, một 409), thử lại bước đã hoàn tất (200 và giữ nguyên kết quả), quyền người ngoài (403), vô danh (401), tài nguyên thiếu (404). Không trả snapshot sự kiện qua API. Giao diện thật đã mở tiến trình và hiển thị “Đã xác nhận lưu thông báo” cùng thời gian hoàn tất.

Tệp số đo có 33 request HTTP được đo, ngoài các thao tác đo SQL và hai request thử đồng thời. Thời gian HTTP từ máy Windows này nằm trong 2039–2641 ms, trung bình 2115,8 ms; đây là số đo xuyên Gateway và mạng máy phát triển, không phải benchmark thời gian xử lý riêng của service. Bằng chứng JSON cục bộ giữ đầy đủ trạng thái và số đếm trước/sau.

Collection bổ sung: [LuongNghiPhepThongBao.postman_collection.json](Postman/LuongNghiPhepThongBao.postman_collection.json), gồm 14 request cho toàn bộ luồng Nghỉ phép – Thông báo (nộp đơn, chống trùng `Idempotency-Key`, kiểm tra khoảng ngày `400`, tra cứu tiến trình `PENDING/COMPLETED`, thử lại, lịch sử đơn, chặn tự duyệt `403`, duyệt đơn với `If-Match`, xung đột phiên bản cũ `409` và chặn vô danh `401`). Điền `tenNhanVien`/`matKhauNhanVien` và `tenQuanLy`/`matKhauQuanLy` cho cặp tài khoản phát triển; giữ `maYeuCau` khi demo mất phản hồi, xóa `maYeuCau`/`donTuId`/`phienBanDon`/`maSuKien` khi bắt đầu lần demo mới. Token chỉ được lấy lúc chạy. Các request tắt cookie jar để kiểm tra vô danh không vô tình dùng cookie đăng nhập trước đó. Kiểm tra tự động thực thi bằng PowerShell/Node; chưa chạy collection bằng Postman/Newman.

# Báo cáo kỹ thuật & Hướng dẫn bảo vệ phân hệ Nghỉ phép (`NghiPhep.Api`)

Tài liệu tổng hợp trực tiếp từ mã nguồn thực tế trên nhánh `quan` nhằm phục vụ trình bày và vấn đáp môn **Phát triển phần mềm hướng dịch vụ** (kiến trúc 4 service + API Gateway).

## 1. Phạm vi, ranh giới dữ liệu và trách nhiệm service

- **Service phụ trách:** `NghiPhep.Api` (cổng nội bộ Docker `8080`, SDK local `5216`), đi qua `Gateway.Api` tại cổng `5214` (`/api/don-tu/*`, `/health/nghiphep`).
- **Database độc lập:** `NhanSuMoiNghiPhep` với tài khoản DB tối thiểu `api_NghiPhep` (`db_datareader` + `db_datawriter`) và `migration_NghiPhep` (`db_owner`), không có quyền sang DB khác.
- **6 bảng trong `NhanSuMoiNghiPhep`:** `DonTu`, `LichSuDonTu`, `TienTrinhThongBaoDonTu` và 3 bảng kỹ thuật MassTransit Outbox/Inbox (`InboxState`, `OutboxMessage`, `OutboxState`) kèm `__EFMigrationsHistory` ([KetQuaTachNghiPhep.md](KetQuaTachNghiPhep.md)).
- **Không khóa ngoại xuyên DB:** Toàn bộ định danh người nộp (`NhanVienId`), người duyệt (`NguoiDuyetId`), tên hiển thị, mã nhân viên, phòng ban, chức vụ được chụp snapshot vào `DonTu` lúc nộp đơn ([DonTuService.cs](../src/DichVu/NghiPhep.Api/UngDung/Services/DonTuService.cs#L45-L64)).

## 2. Kiến trúc giao tiếp & luồng nghiệp vụ

```mermaid
sequenceDiagram
    participant FE as Angular (/don-tu)
    participant GW as Gateway.Api (:5214)
    participant NS as NhanSu.Api
    participant NP as NghiPhep.Api + DB riêng
    participant MQ as RabbitMQ
    participant TB as ThongBao.Api + DB riêng

    FE->>GW: POST /api/don-tu/tao-moi (+ Idempotency-Key)
    GW->>NP: Chuyển tiếp request + JWT / Cookie
    NP->>NS: GET /noi-bo/nghi-phep/nguoi-nop (JWT + X-Khoa-Dich-Vu, timeout 5s)
    NS-->>NP: 200 NguoiNopDonResponse (hoặc 422 / 503 / 504)
    NP->>NP: 1 SQL Transaction: DonTu + LichSuDonTu + PENDING + OutboxMessage
    NP-->>FE: 200 DonTuResponse (+ PhienBan ETag)
    NP->>MQ: Outbox phát DonTuThayDoiEvent
    MQ->>TB: Lưu hộp thư + SuKienDaXuLy + Outbox ACK
    TB->>MQ: Phát ThongBaoDonTuDaLuuEvent
    MQ->>NP: Consumer cập nhật PENDING → COMPLETED
```

## 3. Danh sách API của `NghiPhep.Api`

Đối chiếu từ [DonTuController.cs](../src/DichVu/NghiPhep.Api/Controllers/DonTuController.cs), [TepDonTuController.cs](../src/DichVu/NghiPhep.Api/Controllers/TepDonTuController.cs), [Program.cs](../src/DichVu/NghiPhep.Api/Program.cs) và [nghiphep.json](OpenAPI/nghiphep.json):

| Phương thức | Đường dẫn | Mục đích & cơ chế độ tin cậy |
| --- | --- | --- |
| `POST` | `/api/don-tu/tao-moi` | Nộp đơn mới; nhận `Idempotency-Key` (1–128 ký tự, SHA-256 fingerprint payload), gọi nội bộ `NhanSu.Api` kiểm tra người nộp/người duyệt (`400`, `409`, `422`, `503/504`). |
| `GET` | `/api/don-tu/cua-toi` | Danh sách đơn của chính người đăng nhập có phân trang (`trang`, `soLuong` giới hạn 1–100). |
| `GET` | `/api/don-tu/cho-duyet` | Hàng đơn `ChoXetDuyet` thuộc trách nhiệm duyệt (quản trị phạm vi toàn công ty). |
| `PUT` | `/api/don-tu/{id}/duyet` | Duyệt/từ chối (`TrangThaiDon` 1 hoặc 2), chặn tự duyệt (`403`), kiểm tra `If-Match` + `[Timestamp] PhienBan` chống ghi đè đồng thời (`409`). |
| `PUT` | `/api/don-tu/{id}/huy` | Chỉ người nộp được hủy khi `ChoXetDuyet`, hỗ trợ `If-Match` (`403`, `409`). |
| `GET` | `/api/don-tu/{id}/lich-su` | Tra cứu lịch sử tạo/duyệt/từ chối/hủy theo quyền người nộp, người duyệt hoặc quản trị. |
| `GET` | `/api/don-tu/{id}/tien-trinh-thong-bao` | Xem trạng thái `PENDING` / `COMPLETED` của các sự kiện gửi sang `ThongBao.Api`. |
| `POST` | `/api/don-tu/{id}/tien-trinh-thong-bao/{maSuKien}/thu-lai` | Phát lại sự kiện gốc qua Outbox khi mất ACK (cooldown tối thiểu 5 giây trả `409`, tiếp nhận trả `202`, xong rồi trả `200`). |
| `GET/POST/DELETE` | `/api/don-tu/{id}/tep-dinh-kem/*` | Kiểm tra quyền và tải lên/tải xuống/xóa tệp đính kèm đơn qua `TepTin.DungChung`. |
| `GET` | `/health`, `/health/live`, `/health/ready` | Kiểm tra trạng thái tiến trình và kết nối database `NhanSuMoiNghiPhep`. |

## 4. Quy tắc nghiệp vụ và xử lý lỗi đã triển khai

1. **Tách dữ liệu & tự chủ dịch vụ:** Xem danh sách đơn, xem lịch sử và duyệt/hủy đơn đã lưu không gọi lại `NhanSu.Api`; ngay cả khi `NhanSu.Api` tắt, các thao tác trên vẫn chạy bình thường, chỉ nộp đơn mới trả `503`/`504` ([NhanSuClient.cs](../src/DichVu/NghiPhep.Api/HaTang/LienService/NhanSuClient.cs)).
2. **Bảo mật đa tầng:** JWT Bearer / HttpOnly Cookie được xác minh tại `NghiPhep.Api` và đối chiếu blacklist token trên Redis (`BonService_NhanSu_`); endpoint nội bộ `/noi-bo/nghi-phep/nguoi-nop` tại `NhanSu.Api` không mở qua Gateway và bắt buộc cả JWT lẫn header `X-Khoa-Dich-Vu`.
3. **Chống gửi trùng & xung đột đồng thời:** Frontend giữ `Idempotency-Key` trong [don-tu.component.ts](../../quanlynhanfe/src/app/pages/don-tu/don-tu.component.ts) khi thử lại cùng nội dung và sinh khóa mới khi đổi dữ liệu; duyệt/hủy đính kèm `If-Match: "<phienBan>"`.
4. **Chiến lược `PENDING` thay vì xóa đơn:** Khi RabbitMQ hoặc `ThongBao.Api` gián đoạn, đơn nghỉ vẫn được giữ bền trong `NhanSuMoiNghiPhep` ở trạng thái `PENDING` để không làm mất yêu cầu nghỉ hợp lệ của nhân viên; `XacNhanThongBaoConsumer` chỉ đánh dấu `COMPLETED` khi khớp `MaSuKien` và `DonTuId` ([XacNhanThongBaoConsumer.cs](../src/DichVu/NghiPhep.Api/TiepNhan/XacNhanThongBaoConsumer.cs)).

## 5. Tổng hợp bằng chứng kiểm thử

- **Hồi quy & ngắt phụ thuộc BE (đã ghi nhận tại [KetQuaTachNghiPhep.md](KetQuaTachNghiPhep.md) và [LuongNghiPhepThongBao.md](LuongNghiPhepThongBao.md)):**
  - Bộ `Scripts/KiemTraNghiPhep.ps1`: **67/67 đạt**.
  - Bộ `Scripts/KiemTraPhuThuocNghiPhep.ps1 -ThuNgatPhuThuoc`: **14/14 đạt** (tắt `NhanSu.Api` & RabbitMQ rồi phục hồi).
  - Bộ `Scripts/KiemTraTienTrinhThongBao.ps1 -ThuNgatPhuThuoc`: **37/37 đạt** (dừng Thông báo, dừng RabbitMQ, tháo binding để giả lập mất ACK sau commit, thử lại 2 lần đồng thời một `202` một `409`).
- **Kiểm tra hợp đồng OpenAPI ↔ Postman ↔ FE (`KiemTraHopDongNghiPhep.mjs`):** Xác minh tự động bằng Node không phụ thuộc Docker rằng mọi endpoint trong [LuongNghiPhepThongBao.postman_collection.json](Postman/LuongNghiPhepThongBao.postman_collection.json) (14 request) và `DonTuService` FE khớp `OpenAPI/nghiphep.json` và `DonTuController.cs`.
- **Unit test Frontend (`quanlynhanfe`):** Kiểm thử Angular/Karma cho `DonTuService` (`Idempotency-Key`, `If-Match`, lịch sử, tiến trình), `DonTuComponent` (kiểm tra khoảng ngày ngược, lý do toàn khoảng trắng, giữ khóa retry, lọc người nộp, mở lịch sử & tiến trình), `XacThucService` và `PhanQuyenStore`.
- **Lưu ý môi trường:** Trên máy phát triển hiện tại chưa cài Docker Desktop / .NET 8 SDK nên phần chạy Docker Compose đầy đủ và Newman live cần thực hiện trên máy đã bật Docker Linux containers.

## 6. Bộ câu hỏi vấn đáp thường gặp

1. **Tại sao `NghiPhep.Api` không dùng khóa ngoại tới bảng `NhanVien` của `NhanSu.Api`?**
   - Để đảm bảo tính độc lập database-per-service (`NhanSuMoiNghiPhep` tách biệt hoàn toàn `NhanSuMoiNhanSu`). Khi nộp đơn, `NghiPhep.Api` gọi `GET /noi-bo/nghi-phep/nguoi-nop` xác minh nhân viên & người duyệt rồi lưu snapshot. Khi đọc/duyệt đơn cũ, hệ thống không cần JOIN hay gọi sang `NhanSu.Api`.
2. **Nếu `NhanSu.Api` bị tắt giữa chừng thì `NghiPhep.Api` xử lý thế nào?**
   - `NhanSuClient` đặt timeout `5` giây: lỗi kết nối trả `503`, hết thời gian trả `504` khi tạo đơn mới (không ghi dở dữ liệu), trong khi người dùng và quản lý vẫn xem danh sách, xem lịch sử và duyệt/hủy đơn cũ bình thường.
3. **Nếu mạng bị rớt ngay lúc nhân viên bấm "Nộp đơn" (server đã lưu nhưng client không nhận được phản hồi) thì tránh tạo 2 đơn ra sao?**
   - Frontend sinh `Idempotency-Key` gửi kèm header; `DonTuService.TaoAsync` lưu `MaYeuCau` (có unique index theo `(NhanVienId, MaYeuCau)`) và `DauVanTay` (SHA-256 payload). Gửi lại cùng khóa và cùng nội dung sẽ trả về đúng đơn cũ (`200`); cùng khóa mà sửa nội dung sẽ bị từ chối với mã `409`.
4. **Nếu hai quản lý (hoặc quản lý và nhân viên hủy đơn) thao tác cùng lúc trên một đơn thì sao?**
   - Bảng `DonTu` có cột `[Timestamp] byte[] PhienBan` (SQL `rowversion`) và API kiểm tra header `If-Match`. Giao dịch đến sau sẽ bị chặn bằng `409 Conflict` và không ghi thêm `LichSuDonTu` hay sự kiện Outbox.
5. **Tại sao không dùng rollback/xóa đơn khi `ThongBao.Api` hoặc RabbitMQ gặp sự cố?**
   - Việc gửi thông báo là tác vụ phụ sau khi đơn đã hợp lệ. Lưu `PENDING` trong `TienTrinhThongBaoDonTu` cùng `OutboxMessage` trong một transaction đảm bảo đơn không bị mất, RabbitMQ phục hồi sẽ tự đẩy tiếp qua Outbox, hoặc người dùng bấm "Thử gửi lại" cùng `MaSuKien` mà `SuKienDaXuLy` bên `ThongBao.Api` vẫn chống trùng hộp thư.

# Hợp đồng API Xác thực và Nghỉ phép (Tích hợp Frontend)

Tài liệu này mô tả hợp đồng API hiện có giữa Gateway (`Gateway.Api`) và hai service `NhanSu.Api`, `NghiPhep.Api` để frontend (`quanlynhanfe`) tích hợp các màn hình đăng ký, đăng nhập và xử lý đơn nghỉ phép.

## 1. Xác thực và Phiên đăng nhập (`NhanSu.Api`)

| Chức năng | Method & Path | Quyền | Ghi chú tích hợp |
| --- | --- | --- | --- |
| Đăng ký tài khoản | `POST /api/xac-thuc/dang-ky` | Công khai | Trả `201 Created`; luôn gán vai trò `USER`, không cho tự cấp quyền quản trị. |
| Đăng nhập | `POST /api/xac-thuc/dang-nhap` | Công khai | Trả `AccessToken`, `RefreshToken`, `VaiTro`, `ThoiGianHetHan` và đặt cookie `HttpOnly`. |
| Làm mới phiên | `POST /api/xac-thuc/lam-moi-token` | Công khai (Cookie) | Đọc `RefreshToken` từ cookie, xoay vòng token một lần; quá nhanh trả `429`. |
| Đăng xuất | `POST /api/xac-thuc/dang-xuat` | Đã đăng nhập | Thu hồi access token trên Redis và refresh token trong SQL, xóa cookie. |

### Ví dụ request đăng ký

```json
POST /api/xac-thuc/dang-ky
Content-Type: application/json

{
  "tenDangNhap": "nguyen.van.a",
  "email": "nva@congty.vn",
  "matKhau": "MatKhau@123",
  "xacNhanMatKhau": "MatKhau@123"
}
```

## 2. Nghỉ phép (`NghiPhep.Api`)

| Chức năng | Method & Path | Header / Query | Ghi chú tích hợp |
| --- | --- | --- | --- |
| Danh mục loại đơn & trạng thái | `GET /api/don-tu/danh-muc` | — | Dùng để dựng dropdown loại nghỉ và bộ lọc trạng thái. |
| Tạo đơn nghỉ phép | `POST /api/don-tu/tao-moi` | `Idempotency-Key` (tùy chọn) | Kiểm tra khoảng ngày hợp lệ (`<= 365` ngày) và trùng đơn đang chờ/đã duyệt (`409`). |
| Danh sách đơn của tôi | `GET /api/don-tu/cua-toi` | `trangThai`, `trang`, `soLuong` | Lọc theo `ChoXetDuyet`, `DaDuyet`, `TuChoi`, `DaHuy`. |
| Danh sách chờ duyệt | `GET /api/don-tu/cho-duyet` | `trangThai`, `trang`, `soLuong` | Mặc định `ChoXetDuyet`; quản lý xem đơn được giao, Admin/Director xem toàn công ty. |
| Chi tiết đơn | `GET /api/don-tu/{id}` | — | Chỉ người nộp, người duyệt hoặc Admin/Director được xem (`403` nếu không có quyền). |
| Duyệt hoặc từ chối | `PUT /api/don-tu/{id}/duyet` | `If-Match` (`phienBan`) | `trangThai`: `1` (`DaDuyet`) hoặc `2` (`TuChoi`). Từ chối bắt buộc có `ghiChu`. |
| Từ chối nhanh | `PUT /api/don-tu/{id}/tu-choi` | `If-Match` (`phienBan`) | Body `{ "ghiChu": "..." }` bắt buộc. |
| Hủy đơn | `PUT /api/don-tu/{id}/huy` | `If-Match` (`phienBan`) | Chỉ người nộp hủy được đơn đang `ChoXetDuyet`. |
| Lịch sử xử lý | `GET /api/don-tu/{id}/lich-su` | — | Trả `LichSuDonTuResponse[]` gồm `tenNguoiThucHien`, `hanhDong`, `trangThai`, `ghiChu`, `thoiDiem`. |

### Ví dụ request tạo đơn và xử lý duyệt/từ chối

```json
POST /api/don-tu/tao-moi
Authorization: Bearer <access_token>
Idempotency-Key: 9b1deb4d-3b7d-4bad-9bdd-2b0d7b3dcb6d
Content-Type: application/json

{
  "loaiDon": 0,
  "tuNgay": "2026-12-22T00:00:00Z",
  "denNgay": "2026-12-23T00:00:00Z",
  "lyDo": "Nghỉ phép năm giải quyết việc gia đình"
}
```

```json
PUT /api/don-tu/{id}/tu-choi
Authorization: Bearer <access_token>
If-Match: "<phienBan>"
Content-Type: application/json

{
  "ghiChu": "Trùng lịch bàn giao dự án, vui lòng dời sang tuần sau."
}
```

## 3. Xử lý trạng thái tải, lỗi và thông báo trên Frontend

- **Trạng thái tải (Loading):** Khóa nút submit và hiển thị spinner khi gọi `tao-moi`, `duyet`, `tu-choi`, `huy`; với `tao-moi` nên giữ nguyên `Idempotency-Key` cho cùng lần gửi để tránh tạo trùng khi mạng chập chờn.
- **Xử lý mã lỗi HTTP:**
  - `400`: Dữ liệu không hợp lệ (khoảng ngày sai, thiếu lý do từ chối) -> hiển thị `message` ngay tại form.
  - `401`: Phiên đăng nhập hết hạn hoặc token bị thu hồi -> thử gọi `/api/xac-thuc/lam-moi-token`, nếu tiếp tục `401` thì chuyển về màn hình đăng nhập.
  - `403`: Không có quyền xem hoặc duyệt đơn -> hiển thị thông báo phân quyền.
  - `409`: Trùng khoảng ngày nghỉ, đơn đã xử lý hoặc `If-Match` cũ -> thông báo tải lại dữ liệu mới nhất.
  - `429`: Gửi yêu cầu làm mới token quá nhanh -> chờ vài giây trước khi thử lại.
  - `503`: Không xác nhận được trạng thái phiên với Redis -> thông báo dịch vụ tạm gián đoạn.
- **Thông báo kết quả:** Hiển thị toast theo `message` hoặc trạng thái mới (`DaDuyet`, `TuChoi`, `DaHuy`) và làm mới danh sách + lịch sử xử lý.

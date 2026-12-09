# TÀI LIỆU API VÀ CẤU TRÚC DỰ ÁN QUẢN LÝ NHÂN SỰ (HRM)

## 1. TỔNG QUAN DỰ ÁN
Dự án **QuanLyNhanSuHRM** là hệ thống quản lý nhân sự doanh nghiệp được xây dựng theo kiến trúc **Clean Architecture** trên nền tảng **.NET 8 Web API**. Hệ thống cung cấp cơ chế bảo mật xác thực nhiều lớp (JWT + Refresh Token Cookie + Redis Token Blacklist).

### Công nghệ sử dụng:
- **Core Framework**: .NET 8 Web API
- **Kiến trúc**: Clean Architecture (Domain, Application, Infrastructure, Api, Worker)
- **Database**: Microsoft SQL Server 2022 (Sử dụng Entity Framework Core 8.0 Code-First)
- **Caching & Security**: Redis (Lưu JWT Token Blacklist, Cache dữ liệu)
- **Message Queue**: RabbitMQ (Xử lý tác vụ bất đồng bộ ngầm)
- **Tài liệu API**: Swagger / OpenAPI UI

---

## 2. CẤU TRÚC DỮ LIỆU CHÍNH (DATABASE SCHEMAS & ENTITIES)

Hệ thống quản lý các thực thể dữ liệu chính bao gồm:

| Tên Thực Thể (Entity) | Bảng Database | Mô Tả |
| :--- | :--- | :--- |
| `TaiKhoan` | `TaiKhoan` | Lưu thông tin tài khoản hệ thống, mật khẩu mã hóa, trạng thái khóa |
| `VaiTro` | `VaiTro` | Danh sách vai trò phân quyền (ADMIN, HR, EMP, MANAGER...) |
| `TaiKhoan_VaiTro` | `TaiKhoan_VaiTro` | Bảng trung gian liên kết Tài khoản và Vai trò (N-N) |
| `RefreshToken` | `RefreshToken` | Lưu danh sách Refresh Token quản lý phiên đăng nhập |
| `NhanVien` | `NhanVien` | Lưu thông tin sơ yếu lý lịch, ngày vào làm, phòng ban, chức vụ |
| `PhongBan` | `PhongBan` | Danh sách phòng ban và Trưởng phòng |
| `ChucVu` | `ChucVu` | Danh sách chức vụ trong công ty |
| `ChamCong` | `ChamCong` | Dữ liệu điểm danh, giờ vào/ra, số giờ làm |
| `DonTu` | `DonTu` | Đơn xin nghỉ phép, làm thêm giờ, đi muộn |
| `GiaoViec` | `GiaoViec` | Quản lý giao việc, tiến độ công việc |
| `DuAn` | `DuAn` | Quản lý dự án, tiến độ dự án |
| `ThanhVienDuAn` | `ThanhVienDuAn` | Bảng trung gian nhân viên tham gia dự án (Có Filtered Unique Index chống trùng lặp) |
| `ThongBao` | `ThongBao` | Thông báo hệ thống gửi đến nhân viên |
| `ThongBaoNguoiNhan` | `ThongBaoNguoiNhan` | Bảng trung gian (N-N) theo dõi trạng thái đã đọc của từng người nhận thông báo |
| `TepDinhKem` | `TepDinhKem` | Quản lý file đính kèm công việc / tin nhắn |
| `InboxState / OutboxMessage` | `Outbox...` | (MassTransit) Các bảng Outbox pattern để xử lý Message Queue tin cậy |

---

## 3. CHUẨN ĐẦU RA API (RESPONSE STRUCTURE & CODES)

### 3.1 HTTP Status Codes Sử Dụng:
- **`200 OK`**: Yêu cầu xử lý thành công.
- **`201 Created`**: Tạo mới tài nguyên thành công.
- **`400 Bad Request`**: Dữ liệu gửi lên không hợp lệ (sai định dạng, thiếu thông tin bắt buộc).
- **`401 Unauthorized`**: Chưa đăng nhập hoặc Token hết hạn / không hợp lệ.
- **`403 Forbidden`**: Đã đăng nhập nhưng không có đủ quyền truy cập tài nguyên.
- **`500 Internal Server Error`**: Lỗi hệ thống chưa xác định.

### 3.2 Cơ chế Xác thực & Cookie:
- Khi đăng nhập thành công, API sẽ trả về **AccessToken** và **RefreshToken** trong JSON Response.
- Đồng thời, API tự động ghi dữ liệu vào 2 **HttpOnly Cookie**:
  - `AccessToken`: Thời hạn 15 phút.
  - `RefreshToken`: Thời hạn 7 ngày (Strict SameSite Mode).

---

## 4. DANH SÁCH CHI TIẾT CÁC API SẴN CÓ

### 4.1 Nhóm API Xác Thực (`/api/xac-thuc`)

#### 🔑 1. Đăng Nhập Hệ Thống
- **Endpoint**: `POST /api/xac-thuc/dang-nhap`
- **Quyền truy cập**: Khai báo công khai (`AllowAnonymous`)
- **Mô tả**: Xác thực tài khoản người dùng, tạo chuỗi Token bảo mật và thiết lập Cookie.

**Request Body (`DangNhapRequest`):**
```json
{
  "tenDangNhap": "admin",
  "matKhau": "Password123!",
  "ghiNhoDangNhap": true
}
```

**Response Success (`200 OK` - `DangNhapResponse`):**
```json
{
  "hoTen": "Quản Trị Viên",
  "vaiTro": "ADMIN",
  "thoiGianHetHan": "2026-08-03T10:30:00Z",
  "accessToken": "eyJhbGciOiJIUzI1NiR5c...",
  "refreshToken": "4a5170dd-5e11-4298-b39a..."
}
```

---

#### 🔄 2. Làm Mới Token (Refresh Token)
- **Endpoint**: `POST /api/xac-thuc/lam-moi-token`
- **Quyền truy cập**: Khai báo công khai (`AllowAnonymous`)
- **Mô tả**: Đọc `RefreshToken` từ Cookie để tự động cấp AccessToken mới khi hết hạn.

**Request**: Không cần body (Tự động gửi Cookie `RefreshToken`).

**Response Success (`200 OK`):**
```json
{
  "hoTen": "Quản Trị Viên",
  "vaiTro": "ADMIN",
  "thoiGianHetHan": "2026-08-03T10:45:00Z",
  "accessToken": "eyJhbGciOiJIUzI1NiR5c...",
  "refreshToken": "8b6170dd-5e11-4298-b39a..."
}
```

---

#### 🚪 3. Đăng Xuất
- **Endpoint**: `POST /api/xac-thuc/dang-xuat`
- **Quyền truy cập**: Yêu cầu đã đăng nhập (`Authorize`)
- **Mô tả**: Đưa AccessToken hiện tại vào Blacklist trên Redis và xóa sạch Cookie trên trình duyệt.

**Header**: `Authorization: Bearer <AccessToken>` (hoặc tự đọc từ Cookie).

**Response Success (`200 OK`):**
```json
{
  "message": "Đăng xuất thành công"
}
```

---

### 4.2 Nhóm API Quản Lý Tài Khoản (`/api/tai-khoan`)

#### 👤 1. Tạo Tài Khoản Mới (Dành cho HR / Admin)
- **Endpoint**: `POST /api/tai-khoan`
- **Quyền truy cập**: Yêu cầu quyền **`ADMIN`** hoặc **`HR`** (`[Authorize(Roles = "ADMIN,HR")]`)
- **Mô tả**: Tạo tài khoản người dùng mới trong hệ thống và gán vai trò.

**Request Body (`TaoTaiKhoanRequest`):**
```json
{
  "tenDangNhap": "nhanvien01",
  "matKhau": "12345678",
  "email": "nhanvien01@company.com",
  "vaiTroIds": [
    "c8a14b52-32a8-4e12-8e12-878912345678"
  ]
}
```

**Response Success (`201 Created` - `TaoTaiKhoanResponse`):**
```json
{
  "id": "e9b25c63-43b9-4f23-9f23-989012345679",
  "tenDangNhap": "nhanvien01",
  "email": "nhanvien01@company.com",
  "ngayTao": "2026-08-03T10:39:00Z"
}
```

---

### 4.3 Nhóm API Quản Lý Phòng Ban (`/api/phong-ban`)

#### 🏢 1. Lấy Danh Sách Phòng Ban (Có Phân Trang & Tìm Kiếm)
- **Endpoint**: `GET /api/phong-ban`
- **Query Parameters**:
  - `trang` (int, default=1): Trang hiện tại
  - `soLuong` (int, default=10): Số lượng bản ghi trên một trang
  - `tuKhoa` (string, optional): Tìm kiếm theo Mã hoặc Tên phòng ban
- **Mô tả**: Lấy danh sách các phòng ban đang hoạt động (chưa bị xóa mềm). Tự động join và đếm số lượng nhân viên thực tế đang thuộc phòng. Kết quả trả về được phân trang và sắp xếp theo ngày tạo giảm dần.

#### 🏢 2. Lấy Chi Tiết Phòng Ban
- **Endpoint**: `GET /api/phong-ban/{id}`
- **Mô tả**: Trả về thông tin chi tiết một phòng ban cụ thể thông qua Guid. Trả về `null`/lỗi nếu phòng ban đã bị xóa.

#### 👥 3. Lấy Danh Sách Nhân Viên Thuộc Phòng Ban (Có Phân Trang)
- **Endpoint**: `GET /api/phong-ban/{id}/nhan-vien`
- **Query Parameters**: `trang`, `soLuong`, `tuKhoa`
- **Mô tả**: Lấy danh sách nhân sự trực thuộc phòng ban để phục vụ hiển thị trên Client (Tab Nhân Sự trong màn hình Chi tiết phòng ban). Có phân trang, tìm kiếm nhân viên theo Mã và Tên.

#### ➕ 4. Tạo Phòng Ban Mới
- **Endpoint**: `POST /api/phong-ban`
- **Quy tắc nghiệp vụ & Validate**:
  - Xử lý dữ liệu: Mã phòng ban tự động được cắt khoảng trắng và viết hoa (`Trim().ToUpper()`).
  - Ràng buộc vẹn toàn (Data Integrity): Báo lỗi (Exception) ngay lập tức nếu phát hiện **Mã phòng ban** hoặc **Tên phòng ban** bị trùng lặp với bản ghi đã có trong Database.

#### ✏️ 5. Cập Nhật Thông Tin Phòng Ban
- **Endpoint**: `PUT /api/phong-ban/{id}`
- **Quy tắc nghiệp vụ & Validate**:
  - Cho phép thay đổi tên phòng ban và người đảm nhiệm vị trí Trưởng phòng.
  - Ràng buộc vẹn toàn (Data Integrity): Kiểm tra nghiêm ngặt không cho phép Tên phòng ban mới bị trùng lặp với bất kỳ phòng ban khác nào.

#### 🗑️ 6. Xóa Phòng Ban
- **Endpoint**: `DELETE /api/phong-ban/{id}`
- **Quy tắc nghiệp vụ & Validate**:
  - Ràng buộc quan hệ (Relational Constraint): **Không thể xóa** phòng ban nếu vẫn còn nhân viên đang trực thuộc. Hệ thống sẽ quăng lỗi chặn lại, yêu cầu di chuyển nhân sự trước.
  - Cơ chế xóa: Sử dụng Xóa mềm (Soft Delete) đánh dấu cờ `DaXoa = true` để giữ vẹn toàn lịch sử dữ liệu, không sử dụng `DELETE` vật lý.

---

---

### 4.4 Nhóm API Quản Lý Dự Án (`/api/du-an`)

#### 📁 1. Lấy Danh Sách Dự Án
- **Endpoint**: `GET /api/du-an`
- **Mô tả**: Trả về danh sách dự án. Tự động phân quyền hiển thị: Project Manager/Member chỉ xem được dự án họ đang tham gia, Admin/Manager được phép xem toàn bộ danh sách.

#### 📁 2. Lấy Chi Tiết Dự Án
- **Endpoint**: `GET /api/du-an/{id}`
- **Mô tả**: Lấy thông tin tổng quan của dự án, tính toán và trả về `CurrentUserRole` để Frontend xử lý phân quyền hiển thị UI (Ví dụ: Ẩn/hiện nút "Chỉnh sửa" theo quyền).

#### ➕ 3. Tạo / Cập Nhật / Xóa Dự Án
- **Endpoint**: 
  - `POST /api/du-an` (Tạo mới dự án)
  - `PUT /api/du-an/{id}` (Cập nhật thông tin dự án)
  - `DELETE /api/du-an/{id}` (Xóa mềm dự án - Cờ `DaXoa = true`)
- **Quyền truy cập**: Endpoint Tạo/Xóa bắt buộc **`ADMIN`** hoặc **`MANAGER`**. Endpoint Cập nhật cho phép **Project Manager** của dự án đó thực hiện.

#### 👥 4. Quản Lý Thành Viên Dự Án
- **Endpoint**: 
  - `GET /api/du-an/{id}/thanh-vien`: Lấy danh sách thành viên đang tham gia dự án (gồm vai trò và thông tin phòng ban, chức vụ).
  - `GET /api/du-an/{id}/nhan-vien-co-the-them`: Lấy danh sách nhân viên khả dụng (chưa tham gia dự án này). Hỗ trợ tìm kiếm từ khóa, phân trang mượt mà.
  - `POST /api/du-an/{id}/thanh-vien`: Thêm nhân viên vào dự án. Yêu cầu quyền **Project Manager**.
    - *Kiến trúc kỹ thuật:* Áp dụng mô hình **Defense in Depth** chống Race Condition (App-level Check + Filtered Unique Index ở Database). 
    - *Event-Driven:* Tích hợp **MassTransit & Transactional Outbox Pattern**. Phát sự kiện ngầm `ThanhVienDuAnMoiEvent` đảm bảo gửi thông báo Notification tới nhân viên mới an toàn qua RabbitMQ.
  - `DELETE /api/du-an/{id}/thanh-vien/{nhanVienId}`: Gỡ nhân viên khỏi dự án (Soft delete).

### 4.5 Nhóm API Quản Lý Thông Báo (`/api/thong-bao`)

Hệ thống đã hợp nhất toàn bộ API thông báo (Hộp thư đến, Phòng ban, Dự án) về một luồng trung tâm duy nhất để đảm bảo tính nhất quán, bảo mật và dễ mở rộng.

#### 🔔 1. Lấy Danh Sách Thông Báo Theo Bộ Lọc
- **Endpoint**: `GET /api/thong-bao`
- **Query Parameters**: `duAnId` (optional), `phongBanId` (optional), `trang`, `soLuong`.
- **Mô tả**: 
  - Trả về danh sách thông báo chung toàn công ty (nếu không truyền filter).
  - Lấy thông báo theo luồng Dự án (truyền `duAnId`) hoặc Phòng ban (truyền `phongBanId`).
- **Quy tắc bảo mật Anti-IDOR & Validation**:
  - Validation: Trả về lỗi `400 Bad Request` nếu truyền đồng thời cả `duAnId` và `phongBanId` (tránh nhập nhằng ngữ cảnh).
  - Anti-IDOR: Xác thực người gọi (nếu không phải Admin/Manager) có phải là thành viên của dự án/phòng ban đang truy vấn hay không. Nếu không, chặn đứng bằng lỗi `403 Forbidden`.

#### 📨 2. Gửi Thông Báo Mới
- **Endpoint**: `POST /api/thong-bao/gui-tin`
- **Mô tả**: Cho phép gửi thông báo đến một hoặc nhiều nhóm đối tượng dựa vào định dạng `LoaiDoiTuongNhan` (Toàn công ty, Phòng ban, Dự án, Cá nhân). Tối ưu hóa Database bằng `EF Core Bulk Insert` trực tiếp vào bảng `ThongBaoNguoiNhan`.

#### 📬 3. Các API Hộp Thư Cá Nhân Khác
- **`GET /api/thong-bao/cua-toi`**: Lấy danh sách thông báo của người dùng hiện tại (Hộp thư đến).
- **`GET /api/thong-bao/lich-su-gui`**: Lấy các thông báo do người dùng hiện tại đã từng phát đi.
- **`GET /api/thong-bao/so-luong-chua-doc`**: Lấy số lượng tin chưa đọc (để hiển thị Badge).
- **`PUT /api/thong-bao/{id}/da-doc`**: Đánh dấu 1 tin là đã đọc.
- **`PUT /api/thong-bao/da-doc-tat-ca`**: Đánh dấu toàn bộ hộp thư là đã đọc.

## 5. HƯỚNG DẪN TEST API TRÊN SWAGGER

1. Chạy API bằng lệnh:
   ```bash
   dotnet run --project src/Backend/HRM.Api
   ```
2. Truy cập đường dẫn: **`http://localhost:5214/swagger`**
3. Thực hiện Đăng nhập tại `POST /api/xac-thuc/dang-nhap`.
4. Sao chép chuỗi `accessToken` từ kết quả trả về.
5. Nhấp nút **Authorize** ở góc phải màn hình Swagger -> Nhập `Bearer <chuỗi_token>` -> Nhấp **Authorize**.
6. Giờ đây bạn có thể gọi các API yêu cầu quyền hạn như `POST /api/tai-khoan`.

import os

plan_path = r"C:\Users\ASUS\.gemini\antigravity-ide\brain\0ba2150d-bbfa-4d6d-851b-92a5300f0aeb\implementation_plan.md"

security_instructions = """
## 6. Kiến trúc Bảo mật & Xác thực (Security Architecture)

Hệ thống quản lý nhân sự yêu cầu mức độ bảo mật cao nhất để bảo vệ dữ liệu doanh nghiệp. Cơ chế xác thực được xây dựng dựa trên JSON Web Token (JWT) kết hợp với các tiêu chuẩn an toàn hiện đại nhất.

### 6.1. Cấu trúc của JWT
Mỗi thẻ ra vào (Token) mà hệ thống cấp phát bao gồm 3 phần, được ghép với nhau bằng dấu chấm `.`:
* **Header (Đầu trang):** Chứa thông tin về loại thuật toán chữ ký (VD: HS256).
* **Payload (Dữ liệu):** Chứa các Claims (Lời khẳng định). Ví dụ: `{"MaNhanVien": "NV01", "Role": "Admin", "exp": 1729000000}`. Phần này hoàn toàn có thể bị đọc được bằng mắt thường.
* **Signature (Chữ ký điện tử):** Đây là phần cốt lõi. Server dùng một Secret Key (Chìa khóa bí mật chỉ lưu trên Server) để băm (Hash) cái Header và Payload tạo ra chữ ký.
* **Tác dụng:** Nếu Hacker cố tình sửa Payload (VD: Đổi Role từ NhanVien thành Admin), thì Chữ Ký sẽ bị sai lệch hoàn toàn. Khi gửi lên Server, Server kiểm tra Chữ Ký không khớp -> Báo lỗi 401 ngay lập tức.

### 6.2. Phân loại Token và Thời gian sống
Hệ thống cấp phát đồng thời 2 loại Token:
* **Access Token:** Dùng để truy cập các hàm API. Thời gian sống rất ngắn: **15 Phút**.
* **Refresh Token:** Dùng để đổi Access Token mới khi thẻ cũ hết hạn. 
  * Nếu chọn "Ghi nhớ đăng nhập": Thời gian sống **7 ngày** (Lưu dưới dạng Persistent Cookie).
  * Nếu không chọn: Token sẽ tự hủy khi đóng trình duyệt (Lưu dưới dạng Session Cookie).

### 6.3. Cơ chế Lưu trữ An Toàn (HttpOnly Cookie)
Hệ thống **Tuyệt đối không lưu Token vào LocalStorage** của trình duyệt. Cả 2 Token đều được Server tự động cấy vào **Cookie** của Client với 3 lớp khiên bảo vệ:
* `HttpOnly`: Trình duyệt không thể dùng JavaScript (XSS) để đọc trộm Token. An toàn hơn LocalStorage rất nhiều.
* `Secure`: Cookie chỉ được gửi đi trên đường truyền HTTPS có mã hóa.
* `SameSite=Strict`: Chống giả mạo Request từ các trang web độc hại (Bảo vệ CSRF kép).

### 6.4. Các Cơ Chế Bảo Vệ Nâng Cao

**1. Token Rotation (Xoay vòng thẻ liên tục)**
Mỗi khi Client mang thẻ Refresh Token đến hạn đi đổi lấy thẻ mới, API sẽ lập tức vứt bỏ thẻ cũ đó và cấp ra một thẻ Refresh **MỚI TINH**. Điều này khiến thẻ bị ăn cắp cũng chỉ dùng được tối đa 1 lần.

**2. Token Blacklist (Sổ đen Redis)**
Bản chất JWT không thể tự hủy trước thời hạn (vì nó là Stateless). 
* Khi người dùng bấm "Đăng Xuất", Server sẽ không chỉ xóa Cookie ở trình duyệt, mà còn nhét ID của cái thẻ đó vào một "Sổ Đen" lưu trong **Redis Cache**.
* `TokenBlacklistMiddleware` sẽ đứng gác ở cửa mọi API. Thằng nào vác thẻ tới, dù chữ ký có đúng, nhưng nếu nằm trong Sổ Đen thì sẽ bị đá văng ra ngay!

**3. Revocation List (Thu hồi khẩn cấp qua Database)**
Khi phát hiện tài khoản bị hack, hệ thống có thao tác thu hồi dưới Database. Đánh giá trị `RefreshToken = null` hoặc `IsRevoked = true` trong bảng `RefreshToken`. Kẻ xấu dù có giữ thẻ cũ, đến lúc hết hạn (15 phút) mang thẻ đi đổi mới sẽ bị API từ chối, chính thức bị cắt quyền truy cập!
"""

with open(plan_path, 'a', encoding='utf-8') as f:
    f.write(security_instructions)

print("Appended Security Architecture docs successfully.")

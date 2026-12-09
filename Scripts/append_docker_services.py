import os

plan_path = r"C:\Users\ASUS\.gemini\antigravity-ide\brain\0ba2150d-bbfa-4d6d-851b-92a5300f0aeb\implementation_plan.md"

docker_instructions = """
### 4.1. Chi tiết các Dịch vụ Hạ tầng (Docker Services)
Sau khi chạy lệnh `docker compose up -d`, bạn mở phần mềm **Docker Desktop** sẽ thấy 3 thùng chứa (container) đang chạy màu xanh lá cây. Đây là bộ 3 "động cơ" cốt lõi của hệ thống:

**1. Hrm-SqlServer (Cơ sở dữ liệu chính)**
* **Chức năng:** Nơi lưu trữ vĩnh viễn toàn bộ dữ liệu (Nhân viên, Phòng ban, Task...).
* **Cổng (Port):** `14333:1433` (Chạy ở cổng 14333 để tránh đụng độ với SQL Server cũ của bạn).
* **Tài khoản mặc định:** 
  * Server: `localhost,14333`
  * Username: `sa`
  * Password: `THAY_BANG_GIA_TRI_CUC_BO`

**2. Hrm-RabbitMQ (Trạm trung chuyển tin nhắn)**
* **Chức năng:** Hàng đợi tin nhắn (Message Queue). Ở các tuần sau, khi có người giao việc, API sẽ quăng tin nhắn vào đây để nó phân phát (Push Notification/Email) đến người nhận mà không làm đơ hệ thống chính.
* **Cổng quản trị (UI):** `15672:15672` (Truy cập bằng trình duyệt web `http://localhost:15672`)
* **Tài khoản mặc định:**
  * Username: `guest`
  * Password: `guest`

**3. Hrm-Redis (Bộ nhớ đệm siêu tốc)**
* **Chức năng:** Lưu trữ tạm thời các dữ liệu cần truy xuất cực nhanh (như Danh sách Token Sổ Đen Blacklist). Nó chạy hoàn toàn trên RAM nên tốc độ đọc/ghi nhanh gấp hàng ngàn lần SQL Server.
* **Cổng (Port):** `6379:6379`
* **Cấu hình:** Chạy ẩn, không cần mật khẩu, API sẽ tự động kết nối vào cổng này.
"""

with open(plan_path, 'a', encoding='utf-8') as f:
    f.write(docker_instructions)

print("Appended Docker Services docs successfully.")

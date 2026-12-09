import os

plan_path = r"C:\Users\ASUS\.gemini\antigravity-ide\brain\0ba2150d-bbfa-4d6d-851b-92a5300f0aeb\implementation_plan.md"

instructions = """

## 4. Hướng Dẫn Cài Đặt Dành Cho Lập Trình Viên (Setup Guide)

Chào mừng bạn tham gia vào dự án! Dưới đây là các bước chuẩn để chạy source code trên máy tính cá nhân.

### Bước 1: Khởi động Hạ Tầng (Database, Redis, RabbitMQ)
Thay vì cài SQL Server nặng nề lên máy tính, dự án sử dụng **Docker** để đồng bộ môi trường giữa các thành viên.
1. Mở Terminal / PowerShell tại thư mục gốc của dự án (nơi chứa file `docker-compose.yml`).
2. Chạy lệnh:
   ```bash
   docker compose up -d
   ```
*(Hệ thống sẽ chạy ngầm SQL Server ở cổng **14333** để tránh xung đột với SQL Server có sẵn trên máy).*

### Bước 2: Khởi tạo Database (Migrations)
Để tạo các bảng tự động từ code (Code-First), mở Terminal trỏ vào thư mục **`src/Backend/HRM.Api`** và chạy lệnh:
```bash
dotnet ef database update
```
Lệnh này sẽ lấy toàn bộ các thay đổi mới nhất trong thư mục Migrations và áp dụng vào Database `HRM_DB`.

### Bước 3: Xem và Thao tác Dữ liệu thực tế
Bạn có thể dùng phần mềm **SQL Server Management Studio (SSMS)** trên máy tính để quản trị:
* **Server name:** `localhost,14333`
* **Authentication:** `SQL Server Authentication`
* **Login:** `sa`
* **Password:** `THAY_BANG_GIA_TRI_CUC_BO`
*(Nhớ check "Trust server certificate" trong mục Options nếu báo lỗi bảo mật).*

### Bước 4: Chạy Project
1. Mở Solution `QuanLyNhanSuHRM.slnx` (trong thư mục `src/Backend`) bằng Visual Studio.
2. Đặt `HRM.Api` làm Startup Project.
3. Nhấn F5 để chạy. Giao diện Swagger sẽ tự động bật lên ở `https://localhost:<port>/swagger` cho bạn test API.
"""

with open(plan_path, 'a', encoding='utf-8') as f:
    f.write(instructions)

print("Appended to implementation_plan successfully.")

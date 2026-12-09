import os

plan_path = r"C:\Users\ASUS\.gemini\antigravity-ide\brain\0ba2150d-bbfa-4d6d-851b-92a5300f0aeb\implementation_plan.md"

git_db_instructions = """
### Bước 5: Hướng Dẫn Chia Sẻ Database (Export / Import)
Nếu một thành viên đã nhập rất nhiều dữ liệu (nhân viên, phòng ban, phân quyền...) và muốn gửi cho người khác thay vì bắt họ nhập lại từ đầu, hãy làm theo cách sau (Dùng SSMS):

**1. Người gửi (Export Data):**
* Trong SSMS, chuột phải vào Database `HRM_DB` > **Tasks** > **Generate Scripts...**
* Nhấn Next > Chọn **Script entire database and all database objects** > Nhấn Next.
* Nhấn nút **Advanced** (Nâng cao). Cuộn xuống tìm **Types of data to script** và đổi từ `Schema Only` thành **`Schema and Data`** (Rất quan trọng).
* Chọn nơi lưu file (ví dụ `HRM_Data.sql`), nhấn Next tới khi hoàn thành.
* Gửi file `.sql` này cho các thành viên khác.

**2. Người nhận (Import Data):**
* Mở SSMS, kéo thả file `HRM_Data.sql` vừa nhận vào cửa sổ SSMS.
* Đảm bảo khung chọn Database ở trên cùng đang trỏ đúng vào `HRM_DB` (Nếu không có, hãy chạy lệnh tạo DB bằng Docker và EF Migrations trước).
* Nhấn nút **Execute (F5)** để chạy script. Toàn bộ dữ liệu sẽ được nạp thành công.

---

## 5. Quy Trình Làm Việc Nhóm Với Git (Git Workflow)

Để nhóm (Bạn và Thắng) không bị ghi đè code của nhau, dự án áp dụng quy trình Git tiêu chuẩn. Vui lòng đọc kỹ các lệnh sau:

### 5.1. Lần đầu tham gia dự án (Clone)
Tải toàn bộ code từ kho chứa (Github/Gitlab) về máy:
```bash
git clone <đường-dẫn-repo-của-bạn>
cd QuanLyNhanSuHRM
```

### 5.2. Nhận task và tạo nhánh mới (Branch)
**QUY TẮC TỐI THƯỢNG:** Không bao giờ code trực tiếp trên nhánh `main`. Khi làm tính năng mới, phải tách nhánh!
```bash
# Cập nhật code mới nhất từ nhánh chính trước khi rẽ nhánh
git checkout main
git pull origin main

# Tạo nhánh mới để làm tính năng (ví dụ: tạo API đăng nhập)
git checkout -b feature/api-dang-nhap
```

### 5.3. Lưu trữ code và đẩy lên mạng (Commit & Push)
Sau khi viết code xong và test chạy ok trên máy mình:
```bash
# Xem các file đã thay đổi
git status

# Thêm tất cả các file đã sửa vào danh sách chờ
git add .

# Gói các thay đổi lại với một lời nhắn rõ ràng
git commit -m "Thêm API Đăng nhập JWT"

# Đẩy nhánh vừa làm lên server (Chỉ dùng lệnh này ở lần push ĐẦU TIÊN của nhánh)
git push -u origin feature/api-dang-nhap

# Ở các lần push sau trên cùng nhánh này, chỉ cần gõ:
git push
```

### 5.4. Gộp code vào nhánh chính (Merge / Pull Request)
Khi tính năng đã hoàn thiện, bạn muốn gộp nhánh của bạn (`feature/api-dang-nhap`) vào nhánh chính (`main`):

**Cách 1: Gộp trực tiếp bằng lệnh (Nếu làm chung 1 máy hoặc tự quản lý)**
```bash
# Chuyển về nhánh chính
git checkout main

# Lấy code mới nhất của người khác về (đề phòng có ai vừa cập nhật main)
git pull origin main

# Gộp nhánh tính năng của bạn vào nhánh chính
git merge feature/api-dang-nhap

# Đẩy code đã gộp lên mạng
git push origin main
```

**Cách 2: Gộp qua Giao diện Github/Gitlab (Khuyên dùng)**
* Đẩy nhánh của bạn lên mạng (`git push`).
* Lên trang web Github/Gitlab của dự án, bấm nút **Create Pull Request (PR)**.
* Chờ đồng đội review code, nếu OK thì bấm nút **Merge Pull Request** trên web. Cực kỳ an toàn!
"""

with open(plan_path, 'a', encoding='utf-8') as f:
    f.write(git_db_instructions)

print("Appended Git and DB docs successfully.")

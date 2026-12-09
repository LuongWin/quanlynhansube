import os

plan_path = r"C:\Users\ASUS\.gemini\antigravity-ide\brain\0ba2150d-bbfa-4d6d-851b-92a5300f0aeb\implementation_plan.md"

conflict_instructions = """
### 5.5. Bí kíp tránh Xung Đột Code (Git Conflict)
Xung đột (Conflict) xảy ra khi 2 người cùng sửa vào 1 dòng code hoặc 1 file cấu hình. Để giải quyết dứt điểm nỗi lo này, bạn cần tuân thủ 3 nguyên tắc sau:

**1. Sử dụng file `.gitignore` (Bắt buộc)**
Tôi đã tự động tạo sẵn cho bạn một file `.gitignore` ở thư mục gốc dự án. File này đóng vai trò như một "tấm khiên", nó chặn không cho đẩy lên mạng các thư mục rác (như `bin/`, `obj/`) và các file cấu hình máy nhân (`appsettings.json` nếu có password). Nhờ vậy, 90% các lỗi conflict rác sẽ không bao giờ xảy ra.

**2. Giao tiếp trước khi Code**
Quy tắc vàng: "Thắng làm API Đăng nhập, Tôi làm API Chấm công". Hai người code trên 2 file C# khác nhau thì Git sẽ tự động ghép nối hoàn hảo 100% mà không bao giờ báo lỗi Conflict.

**3. Các câu lệnh cứu mạng khi lỡ bị Conflict**
* **Lưu nháp code đang viết dở (Stash):** Giả sử bạn đang code dở, Thắng bảo "Anh vừa push cái này hay lắm, pull về đi". Nếu bạn pull ngay sẽ bị lỗi. Lúc này hãy gõ:
  ```bash
  git stash          # Giấu code đang làm dở đi
  git pull           # Lấy code của Thắng về
  git stash pop      # Đẩy code đang làm dở ra lại
  ```
* **Lấy code mới mà không bị rối nhánh (Rebase):** Thay vì dùng `git pull` bình thường dễ tạo ra các nhánh mạng nhện, hãy dùng:
  ```bash
  git pull --rebase
  ```
  Lệnh này sẽ lấy code của người kia về, sau đó đặt code của bạn lên trên cùng. Cấu trúc Git sẽ thẳng tắp.
* **Nếu lỡ bị Conflict thật:** Trên Visual Studio, nó sẽ bôi đỏ file bị conflict. Giao diện Visual Studio sẽ hiện ra 2 ô: `Compare` (So sánh), bạn chỉ cần tick chọn lấy dòng code của bạn hay lấy dòng code của Thắng, rồi bấm `Accept Merge` là xong! Rất trực quan.
"""

with open(plan_path, 'a', encoding='utf-8') as f:
    f.write(conflict_instructions)

print("Appended Conflict docs successfully.")

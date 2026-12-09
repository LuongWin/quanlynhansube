import os

plan_path = r"C:\Users\ASUS\.gemini\antigravity-ide\brain\0ba2150d-bbfa-4d6d-851b-92a5300f0aeb\implementation_plan.md"

git_accidents_instructions = """
### 5.7. Các "Tai nạn" Git thường gặp khi làm việc 2 người và Cách xử lý
Dưới đây là 4 tình huống "dở khóc dở cười" rất hay gặp khi làm việc chung và cách gỡ rối:

**Tai nạn 1: Quên lấy code mới trước khi đẩy lên (Lỗi "Updates were rejected...")**
* **Hoàn cảnh:** Bạn và Thắng cùng sửa nhánh `main`. Thắng vừa đẩy (push) code của Thắng lên mạng xong. Bạn không biết, cứ thế gõ lệnh `git push` đoạn code của bạn lên. Git sẽ báo lỗi đỏ lòm chặn bạn lại vì máy bạn đang "lạc hậu" so với máy chủ.
* **Cách xử lý:** 
  1. Gõ `git pull --rebase` (Lấy code mới của Thắng về và xếp code của bạn lên trên cùng).
  2. Xong xuôi thì gõ lại `git push`. Mọi thứ sẽ trót lọt.

**Tai nạn 2: Lỡ tay Commit nhầm nhánh (Đang ở `main` mà cứ ngỡ ở nhánh `feature`)**
* **Hoàn cảnh:** Bạn định làm tính năng X, theo luật phải tạo nhánh mới. Nhưng bạn quên béng mất, code cả buổi chiều xong gõ `git commit` mới giật mình nhận ra mình đang lưu thẳng vào nhánh `main`.
* **Cách xử lý:**
  1. Gõ `git reset --soft HEAD~1` (Lệnh này sẽ thu hồi lại cú Commit vừa rồi, nhưng **không làm mất** code bạn vừa gõ).
  2. Gõ `git checkout -b feature/tinh-nang-X` (Tạo và bứng toàn bộ code chưa lưu sang nhánh mới).
  3. Bây giờ bạn có thể gõ `git commit` an toàn.

**Tai nạn 3: Lỡ đẩy nhầm File chứa Mật khẩu lên mạng**
* **Hoàn cảnh:** Bạn quên không thêm file `appsettings.json` vào `.gitignore`, thế là vô tình đẩy cả tên đăng nhập và mật khẩu Database thật lên Github cho cả thế giới xem.
* **Cách xử lý:**
  1. Ngay lập tức đổi mật khẩu Database (Bắt buộc).
  2. Gõ lệnh: `git rm --cached appsettings.json` (Lệnh này xóa file đó khỏi bộ nhớ của Git nhưng giữ lại file trên máy tính của bạn).
  3. Mở file `.gitignore` và thêm dòng `appsettings.json` vào.
  4. Gõ `git commit -m "Xoa file mat khau"` và đẩy lên mạng.

**Tai nạn 4: "Người xóa - Người sửa" (Modify/Delete Conflict)**
* **Hoàn cảnh:** Thắng thấy file `NhanVien.cs` code lộn xộn quá nên xóa đi tạo file mới tên là `NhanVienMoi.cs`. Cùng lúc đó, bạn không biết nên vẫn cắm mặt viết thêm code vào file `NhanVien.cs` cũ. Khi gộp code, Git sẽ hoảng loạn kêu lên: "Conflict: deleted by Thắng and modified by Bạn".
* **Cách xử lý:** Hai người phải nói chuyện trực tiếp với nhau. Nếu thống nhất giữ lại file mới của Thắng, bạn gõ `git rm NhanVien.cs` và copy đoạn code mới của bạn dán sang `NhanVienMoi.cs`. Nếu thống nhất xài file cũ của bạn, gõ `git add NhanVien.cs`. Sau đó commit lại là xong.
"""

with open(plan_path, 'a', encoding='utf-8') as f:
    f.write(git_accidents_instructions)

print("Appended Git Accidents docs successfully.")

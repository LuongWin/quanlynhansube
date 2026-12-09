import os

plan_path = r"C:\Users\ASUS\.gemini\antigravity-ide\brain\0ba2150d-bbfa-4d6d-851b-92a5300f0aeb\implementation_plan.md"

sop_instructions = """
### 5.8. Quy trình chuẩn (SOP) hằng ngày cho nhóm 2 người
Để không bao giờ xảy ra lỗi, 2 bạn hãy in hoặc ghi nhớ thuộc lòng 5 bước thao tác sau mỗi khi bắt đầu làm 1 chức năng mới cho đến khi hoàn thành:

**Bước 1: Bắt đầu ngày làm việc / Nhận Task mới**
Luôn phải xuất phát từ nhánh chính và cập nhật code mới nhất của người kia:
```bash
git checkout main
git pull origin main
git checkout -b feature/ten-chuc-nang-cua-ban
```

**Bước 2: Trong lúc viết code**
Cứ viết xong một phần (ví dụ thiết kế xong giao diện, hoặc viết xong hàm kết nối DB), hãy lưu lại ngay thành từng mốc nhỏ:
```bash
git add .
git commit -m "Thiết kế xong giao diện Đăng nhập"
```

**Bước 3: Hoàn thành 100% chức năng**
Sau khi test mọi thứ chạy trơn tru trên máy cá nhân, hãy đẩy toàn bộ nhánh của bạn lên kho chung để sao lưu:
```bash
git add .
git commit -m "Hoàn thành toàn bộ chức năng X"
git push -u origin feature/ten-chuc-nang-cua-ban
```

**Bước 4: Gộp code (Cực kỳ cẩn thận)**
Bạn cần gộp tính năng của mình vào nhánh chính (`main`) để người kia lấy về. Đừng gộp mù quáng, hãy tuân thủ thứ tự sau:
```bash
# 1. Trở về nhánh chính
git checkout main

# 2. Cập nhật nhánh chính (Lấy phần code người kia vừa làm xong trong lúc bạn đang bận code)
git pull origin main

# 3. Gộp nhánh của bạn vào nhánh chính
git merge feature/ten-chuc-nang-cua-ban
# (Nếu có báo chữ CONFLICT đỏ, mở Visual Studio lên để chọn code như mục 5.5)

# 4. Đẩy nhánh chính đã hoàn chỉnh lên mạng
git push origin main

# 5. Xóa nhánh tính năng vừa làm để đỡ rác máy tính
git branch -d feature/ten-chuc-nang-cua-ban
```

**Bước 5: Báo cáo**
Nhắn tin (Zalo/Slack) cho đồng đội: *"Tôi vừa làm xong chức năng X đẩy lên nhánh `main` rồi nhé, trước khi code tiếp ông nhớ gõ `git pull` để lấy code mới về nha!"*.
"""

with open(plan_path, 'a', encoding='utf-8') as f:
    f.write(sop_instructions)

print("Appended SOP docs successfully.")

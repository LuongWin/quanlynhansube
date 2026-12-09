import os

plan_path = r"C:\Users\ASUS\.gemini\antigravity-ide\brain\0ba2150d-bbfa-4d6d-851b-92a5300f0aeb\implementation_plan.md"

disaster_instructions = """
### 5.6. Kịch bản cứu hộ "Ngày Tận Thế" (Extreme Disaster Recovery)
Nếu dự án gặp phải trường hợp xấu nhất: **Bị xóa sạch thư mục dự án trên máy cá nhân (Shift+Delete) + Cả các máy khác cũng bị xóa + Có người cố tình xóa luôn cả kho code trên Github/Gitlab**. Làm sao để lấy lại code?

Bản thân Git không thể tự phục hồi nếu bạn đã chủ động tiêu diệt nó ở MỌI NƠI. Lúc này, hãy bình tĩnh và áp dụng 4 tia hy vọng cuối cùng sau:

1. **Nhờ bộ phận Hỗ trợ của Github (Undelete Repository):** 
   Github có chính sách sao lưu ngầm định. Nếu kho code bị xóa vĩnh viễn trên web, bạn có thể vào cài đặt tài khoản Github > *Deleted repositories*, hoặc gửi email khẩn cấp cho bộ phận hỗ trợ của Github. Trong vòng 90 ngày, họ hoàn toàn có thể "Undelete" (khôi phục lại) toàn bộ lịch sử commit cho bạn một cách nguyên vẹn.
2. **Khôi phục bằng Windows File History (Previous Versions):** 
   Nếu máy tính có bật tính năng File History hoặc lưu thư mục code trong OneDrive/Google Drive, bạn có thể bấm chuột phải vào thư mục gốc chọn *Restore previous versions* để lấy lại thư mục code của ngày hôm trước.
3. **Phần mềm phục hồi dữ liệu ổ cứng:** 
   Sử dụng phần mềm như **Recuva** hay **EaseUS Data Recovery**. Chừng nào vùng dữ liệu bị xóa trên ổ cứng chưa bị hệ điều hành chép đè file khác lên, phần mềm có thể quét sâu và lôi lại toàn bộ các file code và thư mục `.git` bị xóa nhầm.
4. **Bộ nhớ đệm (Local History) của IDE:** 
   Các công cụ như Visual Studio, VS Code, hay WebStorm thường tự động lưu nháp từng phím bạn gõ vào sâu bên trong thư mục `AppData` của Windows. Bạn có thể dùng tính năng *Show Local History* của trình biên tập để cứu vãn lại các file quan trọng nhất.
"""

with open(plan_path, 'a', encoding='utf-8') as f:
    f.write(disaster_instructions)

print("Appended Disaster Recovery docs successfully.")

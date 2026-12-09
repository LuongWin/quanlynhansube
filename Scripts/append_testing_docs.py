import os

plan_path = r"C:\Users\ASUS\.gemini\antigravity-ide\brain\0ba2150d-bbfa-4d6d-851b-92a5300f0aeb\implementation_plan.md"

testing_instructions = """
### 6.5. Cơ chế Kiểm thử (Testing) khi chưa có Frontend
Vì hệ thống sử dụng cơ chế bảo mật HttpOnly Cookie (Trình duyệt tự động quản lý, người dùng không thể can thiệp), việc test trên môi trường không có Frontend sẽ được hỗ trợ qua 2 phương pháp:

**1. Phương pháp giả lập hoàn hảo bằng Postman**
Phần mềm Postman có cơ chế Cookie Interceptor giống hệt Google Chrome. Khi bạn gọi API Đăng nhập, Postman sẽ tự động bắt lấy thẻ HttpOnly Cookie và lưu vào tab *Cookies*. Ở các API tiếp theo, bạn chỉ cần ấn Send, Postman sẽ tự động đính kèm Cookie đó gửi lên Server y như một Frontend thực thụ.

**2. Phương pháp "Mở 2 cửa" dành riêng cho Swagger UI**
Giao diện Swagger mặc định không tự động nhét Cookie vào Request. Để các lập trình viên có thể test nhanh trên giao diện web Swagger, hệ thống thiết lập một Middleware "Cửa 2 lớp":
* **Lớp 1 (Ưu tiên):** Tìm Token trong `Header (Authorization: Bearer ...)`. Lập trình viên có thể copy Token trả về từ API Đăng nhập và dán vào biểu tượng ổ khóa 🔒 trên Swagger để test bình thường.
* **Lớp 2 (Fallback):** Nếu Header không có (trường hợp Frontend chạy thật), hệ thống sẽ tự động móc Token từ trong Cookie ra để xử lý.
Cơ chế này đảm bảo sự tiện lợi tối đa cho Dev mà không làm suy giảm độ bảo mật của môi trường Production.
"""

with open(plan_path, 'a', encoding='utf-8') as f:
    f.write(testing_instructions)

print("Appended testing docs successfully.")

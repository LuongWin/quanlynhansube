import os

plan_path = r"C:\Users\ASUS\.gemini\antigravity-ide\brain\0ba2150d-bbfa-4d6d-851b-92a5300f0aeb\implementation_plan.md"

ai_rules_instructions = """
### 5.9. Quy Tắc Đặt Tên (Coding Conventions) Bắt Buộc
Để tránh xung đột khi 2 người (và 2 con AI của 2 người) cùng viết code, dự án áp dụng bộ quy tắc chuẩn đã được lưu cứng trong file `.cursorrules` và `.agents/AGENTS.md`. Bất kỳ AI nào (Cursor, Copilot, Windsurf...) khi mở dự án sẽ tự động đọc và tuân theo:

**1. Quy tắc Ngôn ngữ:**
* **BẮT BUỘC** sử dụng **Tiếng Việt Không Dấu** cho toàn bộ Tên biến, Hàm, Class, Database.
* (Chỉ dùng tiếng Anh cho các từ khóa hệ thống hoặc chuẩn chung như Id, Request, Response).

**2. Quy tắc Đặt tên cụ thể:**
* **Class, Model, Controller:** `PascalCase` (VD: `NhanVien`, `GiaoViecController`).
* **Interface:** Bắt đầu bằng chữ `I` + `PascalCase` (VD: `IDonViCongViec`).
* **Hàm (Method):** `PascalCase` (VD: `LayDanhSach`, `ThemMoi`). Nếu là hàm bất đồng bộ phải có đuôi `Async` (VD: `LayDanhSachAsync`).
* **Biến cục bộ (Variable):** `camelCase` (VD: `nhanVienId`, `danhSachHoSo`).
* **Hằng số (Constant):** Viết hoa toàn bộ, cách nhau bằng gạch dưới (VD: `THOI_GIAN_HET_HAN`).

**3. Quy tắc API & DTO:**
* API Route: Dùng chữ thường, gạch ngang `kebab-case` (VD: `/api/nhan-vien`).
* DTO: Phải kết thúc bằng chữ `Request` (khi gửi lên) hoặc `Response` (khi trả về) (VD: `DangNhapRequest`).
"""

with open(plan_path, 'a', encoding='utf-8') as f:
    f.write(ai_rules_instructions)

print("Appended AI rules to docs successfully.")

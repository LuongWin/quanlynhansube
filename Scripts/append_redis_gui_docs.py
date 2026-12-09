import os
import re

plan_path = r"C:\Users\ASUS\.gemini\antigravity-ide\brain\0ba2150d-bbfa-4d6d-851b-92a5300f0aeb\implementation_plan.md"

with open(plan_path, 'r', encoding='utf-8') as f:
    content = f.read()

# Append to the Redis section
redis_addition = """
* **Cách xem dữ liệu bằng phần mềm (Redis Desktop Manager):**
  * **Host:** `127.0.0.1` (hoặc `localhost`)
  * **Port:** `6379`
  * **Username / Password:** *(Bỏ trống hoàn toàn)*
  *(Lưu ý: Môi trường Dev chạy bằng Docker nên không cài mật khẩu để tiện lợi cho việc debug).*
"""

# Find the end of the Redis section to append
if "**3. Hrm-Redis (Bộ nhớ đệm siêu tốc)**" in content:
    # insert right before the next section "### 5. Bước 5:" or end of section
    # Actually, simpler is to just append it globally if we can't find exact spot, or just append it right after the Redis block.
    # Let's just use string replace to inject it after "* **Cấu hình:** Chạy ẩn, không cần mật khẩu, API sẽ tự động kết nối vào cổng này."
    target = "* **Cấu hình:** Chạy ẩn, không cần mật khẩu, API sẽ tự động kết nối vào cổng này."
    if target in content:
        content = content.replace(target, target + "\n" + redis_addition)
    else:
        content += "\n### Hướng dẫn kết nối Redis GUI\n" + redis_addition
else:
    content += "\n### Hướng dẫn kết nối Redis GUI\n" + redis_addition

with open(plan_path, 'w', encoding='utf-8') as f:
    f.write(content)

print("Appended Redis GUI docs successfully.")

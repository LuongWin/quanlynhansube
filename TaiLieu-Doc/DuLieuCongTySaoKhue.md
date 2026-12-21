# Dữ liệu minh họa Công ty Cổ phần Giải pháp Sao Khuê

Bộ dữ liệu này dành cho môi trường chạy thử. Tên người, tổ chức, email và các nghiệp vụ đều là hư cấu. Email dùng miền `saokhue.example`, không gửi thư ra ngoài.

DB hiện có 13 hồ sơ nhân viên (gồm admin gốc), 5 phòng ban, 3 dự án, 13 công việc, 5 đơn từ, 5 thông báo và 65 lượt nhận thông báo. Các cuộc chat kiểm thử cũ đã được dọn.

Tài khoản `admin` vẫn giữ nguyên ID, tên đăng nhập và mật khẩu. Email và tên hồ sơ của admin được cập nhật theo bộ dữ liệu mới. Mật khẩu khởi tạo của 12 nhân viên mới theo mẫu `tên_đăng_nhập + 123`, ví dụ `tranquocbao123`. Danh sách ở `KiemTraChay/MatKhauNhanVienMoi.txt`; thư mục này được Git bỏ qua. Trường `LaDangNhapLanDau` được đặt để nhận diện tài khoản mới.

Trước khi thay dữ liệu, bốn DB đã được sao lưu vào `Backups/*-truoc-thay-du-lieu.bak`. Thư mục này cũng được Git bỏ qua. Script áp dụng là `Scripts/ThayDuLieuCongTy.sql`. Script xóa dữ liệu nghiệp vụ hiện tại trước khi tạo lại bộ dữ liệu Sao Khuê, nên chỉ chạy khi muốn thay toàn bộ dữ liệu trong bốn DB. Script cần chạy qua `sqlcmd` với các tùy chọn SET đã khai báo và sau khi sao lưu.

Nếu dùng script trên máy khác, hash mật khẩu trong script không đi kèm mật khẩu gốc. Admin cần đặt lại mật khẩu cho tài khoản nhân viên hoặc tạo bộ mật khẩu mới.

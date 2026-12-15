# Kiểm thử phân quyền từ mốc A đến C

Bộ thử chạy bằng .NET 8, NUnit và SQL Server thật. Mỗi ca tự tạo database `KiemThuQuyenA_<GUID>` rồi xóa database đó trong teardown; tên database không nhận từ tham số. Không dùng database nghiệp vụ để tạo fixture và không gửi email/RabbitMQ ra ngoài.

Từ thư mục gốc backend, khôi phục package lần đầu:

```powershell
dotnet restore KiemThu/PhanQuyen.MocA/PhanQuyen.MocA.csproj
```

Khi SQL Server phát triển ở `127.0.0.1:14335` đang chạy và `.env` có `MAT_KHAU_SQL`:

```powershell
pwsh -NoProfile -File Scripts/KiemTraPhanQuyen.ps1
```

Script đưa kết nối qua biến môi trường `KIEM_THU_SQL`, không ghi mật khẩu/token vào dòng lệnh hoặc báo cáo. Không có SQL/kết nối hợp lệ thì bộ thử thất bại, không tự bỏ qua ca thử. Kết quả TRX nằm tại `KiemTraChay/MocBC/KetQuaPhanQuyenMocBC.trx` và bị Git bỏ qua.

Giữ tên project và tiền tố database từ mốc A để dùng lại cấu hình cũ. Lệnh `pwsh -NoProfile -File Scripts/KiemTraPhanQuyenMocA.ps1` chỉ chạy nhóm nền tảng. Ca CRUD trong nhóm này đã cập nhật theo quy tắc mới ở mốc C, USER mặc định bị từ chối và ADMIN cũng bị từ chối khi mất quyền Xem.

`DuLieuVaQuyenKiemThu` kiểm migration, seed, rollback, seed đồng thời, hợp quyền, thu hồi quyền, tài khoản/vai trò/chức năng ngừng hoạt động và ràng buộc database.

`HttpVaHoiQuyKiemThu` dùng HTTP TestServer với các controller/service Nhân sự thật, JWT thật dùng khóa kiểm thử, cache bộ nhớ và bus nội bộ bộ nhớ. Controller `KiemTraQuyenController` chỉ ở assembly test để kiểm attribute/policy; không được thêm vào API hoặc Docker image. Các ca hồi quy kiểm đăng nhập, cookie, refresh/logout, CRUD Phòng ban, policy cũ và IDOR hồ sơ.

`QuanLyQuyenKiemThu.cs` kiểm API quản trị và danh mục, nhật ký, thu hồi, hai người ghi đồng thời và hoàn tác khi lỗi. `PhongBanKiemThu.cs` kiểm quyền trên HTTP, phạm vi nhân sự và ràng buộc phân công. Hai tệp dùng chung TestServer của `HttpVaHoiQuyKiemThu`.

Bộ NUnit này chưa bao gồm trình duyệt hoặc toàn stack Docker/RabbitMQ. Mốc D và E có các bộ thử riêng cùng [hướng dẫn chạy](../../TaiLieu-Doc/HuongDanPhanQuyen.md), [kết quả và lỗi còn lại](../../TaiLieu-Doc/KetQuaPhanQuyenMocDE.md).

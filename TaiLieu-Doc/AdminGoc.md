# Cơ chế tài khoản Admin gốc

Ngày 15/12/2026. Cơ chế bổ sung cho bản phân quyền A–E.

Đã cập nhật backend và database lên stack nhansu-moi. Xem [biên bản triển khai và sao lưu](CapNhatNhanSuMoi.md). Frontend do người dùng tự triển khai.

## Nhận diện và khởi tạo

TaiKhoan.LaAdminGoc là cờ cố định trong database, có setter riêng và unique index chỉ cho phép một tài khoản gốc. API tạo hoặc sửa tài khoản không nhận cờ này. Không dùng chuỗi vai trò trong cookie để nhận diện tài khoản gốc.

Database mới đánh dấu tài khoản admin do seed tạo. Khi nâng cấp database đang có dữ liệu, migration nhận tài khoản tên admin chưa xóa có vai trò ADMIN hợp lệ, giữ nguyên ID và mật khẩu, đánh dấu tài khoản gốc và xóa trạng thái khóa cũ. Nếu không có tài khoản thỏa điều kiện, migration dừng để đối chiếu dữ liệu, không tự chọn quản trị khác hoặc tạo thêm tài khoản với mật khẩu mặc định.

## Quyền và giới hạn

Admin gốc luôn nhận toàn bộ thao tác của danh mục quyền đã triển khai, hiện là sáu quyền Phòng ban, cùng quyền cấu hình và phạm vi nhân sự toàn bộ. Thu hồi ma trận ADMIN chỉ ảnh hưởng các quản trị viên thường. Các module còn theo vai trò tiếp tục nhận ADMIN từ quan hệ vai trò được bảo vệ. JWT giữ định dạng cũ.

Tài khoản gốc vẫn cần mật khẩu đúng, token hợp lệ và phải tuân thủ ràng buộc dữ liệu, trạng thái nghiệp vụ. Nhập sai mật khẩu không làm tài khoản gốc bị tự động khóa theo bộ đếm Redis hoặc SQL. Tài khoản thường tiếp tục bị khóa sau số lần sai quy định.

## Các đường được bảo vệ

- Tầng SaveChanges từ chối xóa, khóa, xóa mềm, đổi tên đăng nhập, gỡ dấu hiệu gốc hoặc bỏ vai trò ADMIN.
- Trigger SQL bảo vệ cả câu lệnh cập nhật/xóa trực tiếp vào tài khoản, quan hệ vai trò và mã vai trò ADMIN. API thường không có quyền ALTER để gỡ trigger.
- Tên đăng nhập cố định. Thay đổi email và mật khẩu vẫn theo các API hiện có, mật khẩu không được migration hay seed đặt lại.
- Sửa hồ sơ qua Nhân viên không thay thế vai trò gốc theo chức vụ. Đồng bộ tổ chức bỏ qua tài khoản gốc.
- Admin gốc không bị xem là trưởng phòng chỉ vì có PhongBanId khi sửa nhân viên phòng khác. Ngoại lệ này chỉ dành cho tài khoản gốc đọc từ DB.
- Tài khoản ADMIN thường, DIRECTOR, MANAGER và USER giữ cơ chế cấp quyền và quản lý tài khoản hiện tại.

Giới hạn bảo vệ nằm ở ứng dụng và database với tài khoản API thông thường. Quản trị máy chủ/database có quyền thay cấu trúc hoặc phục hồi bản sao vẫn có thể thay đổi hệ thống.

## Kiểm thử và triển khai

Các ca mới trong KiemThu/PhanQuyen.MocA/AdminGocKiemThu.cs kiểm đủ quyền sau thu hồi, API khóa/xóa/hạ quyền, câu SQL bỏ qua tầng xử lý, nhập sai mật khẩu, nâng cấp giữ ID/mật khẩu và đồng bộ tổ chức. Các ca cũ về khóa/thu hồi chuyển fixture sang quản trị thường để giữ nguyên mục tiêu kiểm thử.

Chạy cùng bộ phân quyền trên SQL riêng.

```powershell
pwsh -NoProfile -File Scripts/KiemTraPhanQuyen.ps1 -MoiTruongRieng
```

Migration bổ sung ThemAdminGoc phải chạy bằng migration-nhansu trước khi API mới khởi động. Frontend chỉ thêm giải thích trên màn phân quyền, không cấp quyền gốc từ giao diện. Mã frontend tương ứng đã có từ đợt phát triển, người dùng tự triển khai theo yêu cầu.

Khi quay lui phải đối chiếu phiên bản cũ trước vì trigger sẽ tiếp tục ngăn code cũ hạ vai trò tài khoản gốc. Giữ bản sao cấu hình và dùng cửa sổ bảo trì. Không tự chạy Down migration hoặc xóa trigger trên dữ liệu thật.

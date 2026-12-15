# Kết quả bổ sung Admin gốc

Ngày 15/12/2026. Đã triển khai tại service Nhân sự và thông tin hướng dẫn trên màn Phân quyền. Sau đợt kiểm thử này, backend và database đã được [cập nhật lên nhansu-moi kèm sao lưu](CapNhatNhanSuMoi.md). Frontend do người dùng tự triển khai.

## Kết quả triển khai

- Tài khoản admin đang có được nhận diện một lần khi migration bằng tên đăng nhập và vai trò ADMIN hợp lệ. Sau đó dùng cờ LaAdminGoc cố định trong database, giữ ID và mật khẩu hiện tại.
- Database mới đánh dấu tài khoản admin do seed tạo. Unique index bảo đảm chỉ có một tài khoản gốc. Các DTO không cho client cấp cờ này.
- Admin gốc luôn có sáu quyền Phòng ban, quyền cấu hình và phạm vi nhân sự toàn bộ dù ma trận ADMIN rỗng. Các module chưa chuyển vẫn dùng vai trò ADMIN được bảo vệ.
- Tầng xử lý và trigger SQL chặn khóa, xóa cứng/xóa mềm, đổi tên đăng nhập, gỡ cờ gốc, gỡ hoặc vô hiệu hóa vai trò ADMIN.
- Tự động khóa do sai mật khẩu chỉ áp dụng cho tài khoản thường. Admin gốc vẫn phải nhập mật khẩu đúng. Trạng thái khóa cũ còn trong Redis sau nâng cấp không chặn Admin gốc.
- Sửa hồ sơ và đồng bộ tổ chức không thay thế vai trò gốc theo chức vụ. Sửa nhân viên khác phòng được phép với Admin gốc đọc từ database.
- Giữ các ràng buộc nghiệp vụ như phòng còn nhân viên không được xóa, trạng thái công việc, phiên và token hợp lệ.

## Kiểm thử

| Nhóm | Kết quả |
| --- | --- |
| NUnit, SQL Server thật và HTTP | 53/53, không bỏ qua |
| Chrome trên bản Angular production | 16/16 nhóm luồng |
| Build Angular production | Thành công, còn cảnh báo CSS cũ |
| Build backend | Thành công, còn các cảnh báo cũ |
| Hồi quy Docker | 335/335 đạt, gồm Nhân sự 39, Nghỉ phép 67, Dự án 93, Thông báo 93 và luồng kết hợp 43 |

Bộ 53 ca gồm 38 ca cũ và 15 ca mới. Các ca cũ về khóa hoặc thu hồi quyền dùng quản trị thường để vẫn kiểm tra quy tắc đó. Các ca mới kiểm tài khoản gốc riêng. Không xóa ca hồi quy cũ để bỏ qua kết quả không phù hợp.

Các tình huống mới đã kiểm gồm thu hồi hết ma trận, so sánh quản trị thường, khóa/xóa/hạ quyền qua API, xóa mềm qua SQL, đổi định danh, gỡ cờ, gỡ quan hệ ADMIN, vô hiệu hóa hoặc đổi mã ADMIN, nhập sai nhiều lần, cache khóa cũ, nâng cấp giữ ID/mật khẩu, đổi chức vụ rồi đồng bộ tổ chức và Admin gốc sửa người khác phòng. SQL/HTTP chạy trên database ngẫu nhiên riêng, tự dọn sau từng ca.

Bằng chứng tại KiemTraChay/admin-test-chot.log, KiemTraChay/MocDE/KetQuaPhanQuyenMocDE.trx, KiemTraChay/MocDE/trinhduyet-production.log và KiemTraChay/admin-docker-chot.log. Log chứa mã HTTP 401, 403, 412, 503 trong các ca cố ý kiểm lỗi. Các ca đó đạt khi API từ chối đúng.

## Ảnh hưởng và giới hạn

Quản trị thường vẫn có thể bị khóa/xóa và thu hồi quyền. JWT giữ định dạng cũ. Dự án, Nghỉ phép và Thông báo không nhận thêm cách cấp quyền mới. Ngoại lệ sửa người khác phòng chỉ thêm cho tài khoản gốc, giữ xử lý hiện tại của tài khoản khác.

Lỗi cũ ADMIN sửa người khác phòng được khắc phục cho Admin gốc. Các tài khoản ADMIN thường vẫn còn điều kiện xử lý trước đó, bao gồm cách báo lỗi Forbid của controller Nhân viên khi bị giới hạn phạm vi. Cảnh báo CSS, nullable và NuGet có sẵn chưa được xử lý trong đợt này.

Chưa thử Google sign-in thật vì chưa có cấu hình client ID. Không có kết luận tất cả tính năng cũ đều không có lỗi. Các kiểm tra đạt là bằng chứng trong phạm vi các ca đã chạy.

Stack kiem-thu-quyen dùng Gateway 15214 và SQL 15335. Việc build, migration và tạo fixture chỉ chạy trên stack này. Kết thúc kiểm thử dừng các container thử, giữ volume và log để đối chiếu. Xem [thiết kế, khởi tạo và hướng dẫn triển khai](AdminGoc.md). Migration sẽ dừng nếu dữ liệu cũ không có tài khoản admin với vai trò ADMIN hợp lệ, để tránh tự chọn nhầm quản trị gốc.

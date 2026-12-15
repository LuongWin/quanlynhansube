# Cập nhật backend và database nhansu-moi

Hoàn thành ngày 15/12/2026. Theo yêu cầu chỉ xử lý backend và database, không sửa hoặc build frontend trong lần triển khai này.

## Phiên bản đã cập nhật

Build và cập nhật Nhân sự, Gateway và container migration Nhân sự theo mã nguồn hiện tại có phân quyền Phòng ban và Admin gốc. Đã xác nhận image của ba container khớp image vừa build. Giữ nguyên image của Nghỉ phép, Dự án và Thông báo.

Database Nhân sự đã có đủ ba migration trước khi thực hiện, bao gồm ThemDuLieuPhanQuyen và ThemAdminGoc. Chạy lại migration/seed không phát sinh migration mới. Đã xác nhận một Admin gốc hoạt động và cả ba trigger bảo vệ đang bật. ID và mật khẩu tài khoản được giữ nguyên.

## Bảo toàn dữ liệu

Đã tạm dừng Gateway và bốn API để sao lưu nhất quán. SQL Server, Redis và RabbitMQ giữ container và volume hiện tại.

Đã sao lưu COPY_ONLY WITH CHECKSUM và RESTORE VERIFYONLY cho năm database đang có.

- NhanSuMoiNen
- NhanSuMoiNhanSu
- NhanSuMoiNghiPhep
- NhanSuMoiDuAn
- NhanSuMoiThongBao

Bản sao nằm tại Backups/CapNhatChinh-20261215-142546 trong thư mục backend. Có thêm bản sao trong thư mục backup của volume SQL hiện tại. Đã ghi SHA256 của năm tệp sao lưu.

Đối chiếu 66 bảng trước/sau migration bằng số dòng và SHA256 của dữ liệu JSON sắp theo khóa chính. Tất cả trùng khớp, không có bảng bị mất hoặc thay đổi dữ liệu tại bước migration. Các lần đăng nhập, refresh và logout dùng để kiểm tra sau triển khai tạo và thu hồi phiên kiểm thử theo cơ chế bình thường, không thêm dữ liệu nhân sự, phòng ban hoặc nghiệp vụ.

Giữ tag image cũ của Nhân sự và Gateway để đối chiếu/quay lui. Khi quay lui cần đọc hướng dẫn Admin gốc vì database có các trigger bảo vệ, không tự chạy Down migration hoặc phục hồi ghi đè dữ liệu.

## Kiểm tra sau cập nhật

14 kiểm tra API đã đạt.

- Gateway và bốn health endpoint trả 200.
- Admin đăng nhập được, nhận đủ sáu quyền, quyền cấu hình và phạm vi nhân sự toàn bộ.
- Đọc được danh mục phân quyền, danh mục phòng ban, ứng viên trưởng phòng, phòng ban và hồ sơ chính chủ.
- Request chưa đăng nhập nhận 401 đúng tại quyền cá nhân và Phòng ban.
- Refresh thành công và thu hồi các token kiểm thử.

Tám container chạy dài hạn hiện healthy. Container khởi tạo và migration chạy xong có Exited (0) là trạng thái bình thường.

Giới hạn kiểm chứng của lần triển khai này là các kiểm tra API sau cập nhật, không tạo fixture hồi quy trên dữ liệu đang dùng. Bộ 53 ca SQL/HTTP, 335 kiểm tra hồi quy và 16 luồng trình duyệt đã được chạy trên môi trường riêng ở đợt hoàn thiện Admin gốc. Frontend do người dùng tự triển khai.

## Dọn Docker

Đã xóa 22 container đã dừng thuộc đúng bốn project cũ và 4 network trống tương ứng.

- kiem-thu-quyen
- nhansu-moi-clone
- hrm-chay-thu
- quanlynhansuhrm

Đã kiểm tra lại trạng thái dừng và nhãn project trước khi xóa. Không dùng force, không dùng volume prune hay down -v. Danh sách volume trước/sau dọn trùng khớp. Các volume cũ vẫn chiếm dung lượng để giữ dữ liệu có thể cần khôi phục. Các image cũng được giữ lại.

Docker Desktop hiện chỉ còn nhóm container nhansu-moi.

Bằng chứng chi tiết tại KiemTraChay/CapNhatChinh-20261215-142546, gồm log build/migration, bản đối chiếu 66 bảng, SHA256 sao lưu, kết quả API, image trước/sau và danh sách container/network đã xóa. Thư mục này và Backups bị Git bỏ qua.

# Kết quả triển khai và kiểm thử mốc D, E

Ngày 15/12/2026. Đã hoàn thành mã nguồn mốc D và phần kiểm thử, tài liệu, chuẩn bị phát hành mốc E trên môi trường riêng. Chưa chuyển phiên bản lên dữ liệu demo.

Báo cáo này ghi nhận thời điểm trước khi bổ sung Admin gốc. Xem [cơ chế mới](AdminGoc.md) và [kết quả bổ sung](KetQuaAdminGoc.md). Trường hợp Admin gốc sửa nhân viên khác phòng được xử lý trong đợt bổ sung, các quản trị viên thường giữ cơ chế trước đó.

## Những phần đã triển khai

- Menu Phòng ban lấy quyền và tên chức năng từ backend. Màn Phân quyền chỉ xuất hiện cho ADMIN được xác nhận từ database.
- Guard đợi tải quyền trước khi mở danh sách, chi tiết hoặc cấu hình. Truy cập URL trực tiếp và F5 đều được kiểm tra.
- Trạng thái quyền được xóa khi đổi tài khoản hoặc đăng xuất. Các lần tải đồng thời được gộp. Phản hồi cũ không được cấp quyền cho phiên mới.
- Đồng bộ quyền khi vào module, quay lại cửa sổ, lưu cấu hình hoặc gặp 403. Request ghi bị từ chối không tự gửi lại. Khi đọc quyền lỗi, giao diện bỏ quyền cũ và cho phép thử lại.
- Nút Thêm, Sửa, Xóa tách riêng. Chỉ tải ứng viên tối thiểu khi mở trường phân công. Sửa thông tin không có quyền phân công giữ nguyên trưởng phòng.
- Tab Nhân sự dùng cả XemNhanSu và phạm vi trả từ backend. Phạm vi được tính cùng dịch vụ backend đang bảo vệ API, gồm toàn bộ hoặc các phòng MANAGER đang phụ trách.
- Trang Phân quyền có chọn vai trò, sáu thao tác, ràng buộc Xem, hoàn tác, xác nhận thu hồi hết, lưu ETag và báo xung đột. ADMIN tự bỏ quyền Phòng ban vẫn có thể khôi phục.
- Các ô chọn Nhân viên và Thông báo hoạt động khi người dùng mất quyền mở menu Phòng ban.
- Cập nhật OpenAPI Nhân sự, thêm bộ Postman và hướng dẫn sử dụng, triển khai, quay lui.

## Kết quả đã đạt

| Nhóm | Kết quả | Bằng chứng tại KiemTraChay/MocDE |
| --- | --- | --- |
| Nền tảng quyền và API A–C, bổ sung kiểm phạm vi trả về | 38/38, không bỏ qua | KetQuaPhanQuyenMocDE.trx, sql.log |
| Hồi quy Nhân sự | 39/39 | NhanSu.log |
| Hồi quy Nghỉ phép | 67/67 | NghiPhep.log |
| Hồi quy Dự án, công việc, quyền PM/TeamLead | 93/93 | DuAn.log |
| Hồi quy Thông báo, người nhận, hộp thư | 93/93 | ThongBao.log |
| Luồng kết hợp giữa các module | 43/43 | Nen.log |
| Chrome với Angular development | 16/16 nhóm luồng | trinhduyet-development.log |
| Chrome với Angular production | 16/16 nhóm luồng | trinhduyet-production.log |
| Trạng thái quyền Angular | 4/4 nhóm hành vi | trangThai.log |
| Build backend | Thành công, 0 lỗi | build.log |
| Build Angular development và production | Thành công | development.log, production.log |
| Khởi động lại, seed và quyền đã thu hồi | Đạt | kiemTraSeed.log, khoiDongLai.log |
| Tài khoản API với quyền SQL tối thiểu | DDL 0, đọc/ghi quyền và nhật ký 1 | quyenSql.log |

Năm bộ hồi quy Docker có tổng cộng 335 kiểm tra đạt. Đây là số ca trong các script hiện có, không có nghĩa toàn bộ tính năng của hệ thống đã được kiểm thử.

Các luồng Chrome bao gồm đăng nhập, URL trực tiếp, F5 chi tiết, gán quyền cho USER, từ chối quản trị, thiếu quyền không tải hồ sơ, giữ trưởng phòng khi sửa mô tả, nhận 403 khi đang mở biểu mẫu, thu hồi từ cửa sổ khác, đổi tài khoản, phạm vi quản lý hai phòng, CRUD ADMIN, hai Admin sửa đồng thời, hai ô chọn khi mất Xem, ADMIN tự khôi phục, lỗi đọc quyền và hai nhánh refresh.

Bộ thử cũng gọi API thật để tạo nhân viên, tự sửa hồ sơ, quản lý sửa nhân viên cùng phòng và đọc lại. Ca lỗi nguồn mô phỏng 401/503 tại mạng trình duyệt, ca refresh thành công gọi API refresh thật. Không gửi email ra ngoài. Các URL internet bị chặn khi thử trình duyệt.

## Lỗi phát hiện và xử lý trong mốc này

Một lần bấm Xóa bị chuyển vào chi tiết do nút nằm trong thẻ điều hướng đang chuyển động khi hover. Đã tách liên kết điều hướng khỏi nút và bỏ chuyển động của thẻ. Hai bản Angular đã chạy lại đủ các luồng CRUD.

Khi lỗi tải quyền trong lúc chuyển trang, kiểm tra quyền trang cũ có thể ghi đè URL của nút Thử lại. Đã để guard quyết định trong lúc điều hướng. Hai bản Angular đã đạt ca lỗi rồi thử lại.

## Lỗi cũ còn tồn tại

1. ADMIN thuộc Ban Giám đốc sửa nhân viên phòng khác qua PUT /api/nhan-vien/{id} nhận HTTP 400. NhanVienService coi tài khoản có PhongBanId là trưởng phòng và áp giới hạn cùng phòng ngay cả khi là ADMIN. Khi bắt lỗi, controller dùng Forbid với chuỗi thông báo làm tên authentication scheme, tạo thông báo lỗi khác. Các điều kiện này có trong HEAD trước đợt quyền. SHA256 của controller, interface và service Nhân viên vẫn trùng bản chụp trước mốc A. Lỗi chưa được sửa trong đợt phân quyền Phòng ban.
2. Build Angular còn cảnh báo cú pháp CSS với dòng sinh ra -: T trong styles.css. Không chặn build. Khi chặn internet, các biểu tượng dùng Google Fonts của màn cũ hiện bằng chữ. Hai mục menu mới và nút Sửa/Xóa Phòng ban dùng SVG để vẫn hiển thị được.

Các cảnh báo nullable của code backend cũ và NU1900 do không tải được dữ liệu kiểm tra NuGet vẫn có khi build. Không có lỗi biên dịch.

## Đánh giá ảnh hưởng chức năng cũ

Trong phạm vi 335 kiểm tra hồi quy, 38 ca SQL/HTTP và các luồng Chrome đã chạy, chưa phát hiện hồi quy mới do đợt này gây ra. Luồng tự sửa hồ sơ, quản lý sửa nhân viên cùng phòng, đăng nhập/refresh/logout, nghỉ phép, công việc và thông báo đã đạt.

Hai thay đổi có chủ đích từ mốc C vẫn áp dụng. USER mặc định không đọc API quản trị Phòng ban. MANAGER chỉ xem danh sách nhân sự phòng đang phụ trách. Giao diện mốc D nay phản ánh đúng các giới hạn đó.

Không cam kết mọi chức năng cũ đều không có lỗi. Trường hợp ADMIN sửa nhân viên khác phòng ở trên là lỗi có sẵn được phát hiện khi mở rộng kiểm thử. Google sign-in chưa chạy thật vì môi trường không cấu hình client ID. Các module chưa bật trong môi trường bốn service như chat, gọi điện và sao lưu không thuộc bộ chấp nhận này.

## Môi trường và bàn giao

Stack kiem-thu-quyen có SQL Server, Redis, RabbitMQ, bốn API và Gateway riêng. Mỗi database nghiệp vụ nằm trong SQL Server riêng ở cổng 15335. Gateway ở 15214. Migration dùng tài khoản migration, API dùng api_NhanSu có quyền DML và không có ALTER DATABASE. Đã kiểm tra các database NUnit ngẫu nhiên được dọn hết.

Đã thu hồi toàn bộ quyền DIRECTOR, dừng rồi khởi động lại stack cùng các container migration. Seed không phục hồi quyền đã thu hồi, ETag giữ nguyên. Sau đó phục hồi lại đủ sáu quyền và xác nhận ETag ban đầu.

Sau kiểm thử, stack riêng được dừng để giảm tài nguyên, giữ volume và bằng chứng. Container demo không được build hoặc thay phiên bản bởi các lệnh của đợt này. Docker Desktop đã cần khởi động lại để tiếp tục kiểm thử sau khi bị tắt giữa phiên.

Xem [hướng dẫn sử dụng và phát hành](HuongDanPhanQuyen.md), [OpenAPI](OpenAPI/nhansu.json), [Postman](Postman/PhanQuyen.postman_collection.json), [script hồi quy](../Scripts/KiemTraHoiQuyMocDE.ps1), [script trình duyệt](../KiemThu/GiaoDienPhanQuyen.cjs) và [kiểm tra trạng thái](../KiemThu/TrangThaiQuyen.mjs).

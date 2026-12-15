# Kết quả mốc B và C về phân quyền Phòng ban

Ngày 15/12/2026. Đã triển khai trong mã nguồn của Nhân sự, Gateway và hai màn hình dùng danh mục. Chưa cập nhật stack demo. Các bảng và cột từ [mốc A](KetQuaPhanQuyenMocA.md) là điều kiện để chạy bản này.

## Mốc B — API quản trị, quyền cá nhân và danh mục

| Đường dẫn | Hành vi |
| --- | --- |
| GET /api/phan-quyen/cua-toi | Tài khoản hoạt động nhận `quyen`, `trinhDon` theo Xem và `laQuanTriPhanQuyen`. Backend xác định tài khoản từ phiên đăng nhập. |
| GET /api/phan-quyen/danh-muc | ADMIN hiện tại trong database nhận các vai trò, chức năng và thao tác hỗ trợ. |
| GET /api/phan-quyen/vai-tro/{id} | ADMIN đọc `vaiTroId`, `quyen` và header ETag. |
| PUT /api/phan-quyen/vai-tro/{id} | ADMIN gửi danh sách thay thế và If-Match. Thành công trả ma trận đã sắp xếp cùng ETag. |
| GET /api/phong-ban/danh-muc | Tài khoản hoạt động nhận mảng gồm id, maPhongBan, tenPhongBan. |
| GET /api/phong-ban/ung-vien-truong-phong | Cần Xem và PhanCongTruongPhong. Trả id, maNhanVien, hoTen. Khi sửa, truyền phongBanId để giữ cả trưởng phòng hiện tại nếu còn hợp lệ. |

Ví dụ cấp Xem và Sửa cho một vai trò bằng PUT, gửi kèm giá trị ETag vừa đọc trong If-Match, giữ cả dấu ngoặc kép.

```json
{
  "quyen": [
    { "maChucNang": "PHONG_BAN", "hoatDong": 1 },
    { "maChucNang": "PHONG_BAN", "hoatDong": 3 }
  ]
}
```

- Mã thao tác lần lượt là 1 Xem, 2 Thêm, 3 Sửa, 4 Xóa, 5 Phân công trưởng phòng, 6 Xem nhân sự.
- Thiếu If-Match trả 428. Giá trị khác phiên bản hiện tại trả 412. Đọc lại ma trận trước khi cho người dùng quyết định lưu tiếp.
- Thiếu danh sách, trùng quyền, sai chức năng, sai thao tác hoặc có thao tác mà thiếu Xem trả 400. `{"quyen":[]}` thu hồi hết quyền Phòng ban. Quyền quản trị cấu hình của ADMIN vẫn còn.
- SQL Server khóa hàng vai trò trước khi so phiên bản. ETag lấy từ mã vai trò và ma trận chuẩn hóa. Thay đổi quyền và ghi NhatKyHoatDong cùng giao dịch. Lưu lại cùng cấu hình giữ ETag và không tạo nhật ký thừa. Quyền của chức năng khác được giữ nguyên.
- Gateway chuyển tiếp route mới đến Nhân sự và cho trình duyệt đọc ETag qua CORS.

## Mốc C — Kiểm tra quyền và phạm vi

- Danh sách và chi tiết cần Xem. Thêm, Sửa, Xóa có quyền riêng và luôn cần Xem theo dịch vụ quyền mốc A. USER mặc định chỉ lấy được danh mục tối thiểu. Việc cấp hoặc thu hồi có hiệu lực từ yêu cầu tiếp theo sau khi lưu.
- Tạo có trưởng phòng, thay đổi hoặc gửi null để bỏ phân công cần thêm PhanCongTruongPhong. Khi PUT bỏ qua trường truongPhongId hoặc gửi lại cùng giá trị, người có quyền Sửa có thể sửa thông tin khác. Xóa phòng vẫn cần Xóa và phòng không còn nhân viên.
- Ứng viên phải còn hồ sơ, chưa nghỉ việc và có tài khoản hoạt động. Khi ghi, khóa ứng viên trong giao dịch để hai phòng không phân công cùng một người qua API Phòng ban.
- Danh sách nhân viên cần XemNhanSu. ADMIN và DIRECTOR có phạm vi toàn bộ. MANAGER phải là nhân viên còn làm việc được gán tại TruongPhongId của chính phòng đó. Chỉ cùng phòng hoặc có riêng quyền XemNhanSu chưa đủ. Các vai trò và quan hệ này được đọc từ database.
- Hai ô chọn tại Nhân viên và Thông báo lấy danh mục riêng. Bộ lọc nhanh Nhân viên chỉ nạp số lượng nếu có quyền Xem. Lỗi tải số lượng không làm mất danh mục. Mốc D sẽ dùng chung trạng thái quyền khi xây menu, guard và màn cấu hình.

## Bằng chứng kiểm thử

Chạy [Scripts/KiemTraPhanQuyen.ps1](../Scripts/KiemTraPhanQuyen.ps1) theo [hướng dẫn](../KiemThu/PhanQuyen.MocA/README.md). Mỗi ca dùng SQL Server với database riêng tự tạo và dọn sau khi chạy. Kết quả cuối tại `KiemTraChay/MocBC/KetQuaPhanQuyenMocBC.trx` có 38 ca đạt, 0 lỗi, 0 bỏ qua.

| Nhóm | Số ca | Nội dung đã xác minh |
| --- | ---: | --- |
| Nền tảng và hồi quy | 22 | Migration, seed, hợp quyền, lỗi hạ tầng, policy cũ, đăng nhập, refresh, đăng xuất, hồ sơ và CRUD. Ca CRUD đã đổi kỳ vọng theo mốc C. |
| [Mốc B](../KiemThu/PhanQuyen.MocA/QuanLyQuyenKiemThu.cs) | 6 | Quyền quản trị từ DB, tài khoản khóa, danh mục, input sai, ETag, nhật ký, thu hồi hết, lỗi lưu nhật ký, hai Admin ghi đồng thời. |
| [Mốc C](../KiemThu/PhanQuyen.MocA/PhongBanKiemThu.cs) | 10 | Bốn vai trò, cấp từng thao tác cho USER, thu hồi từng nguồn trên cùng phiên, bỏ ADMIN, hai phòng, giao dịch phân công đồng thời, dữ liệu sai và ràng buộc CRUD. |

Các kiểm tra bổ sung đã đạt ngoài bộ 38 ca.

- Build `src/DichVu/BonService.sln` không có lỗi. Có cảnh báo NU1900 ở Dự án và Thông báo do không tải được dữ liệu NuGet, cùng các cảnh báo nullable cũ khi biên dịch lại Nhân sự.
- Chạy Gateway YARP thật với dịch vụ đích giả lập trên localhost. Kiểm tra OPTIONS, GET, PUT, đường dẫn, If-Match và ETag qua CORS.
- Build Angular development và production thành công. Có cảnh báo cú pháp CSS ở styles.css. Chạy thử PhongBanService bằng Angular Injector và HTTP giả lập cho cả hai trường hợp có và thiếu Xem.

## Phạm vi còn lại

Chưa thay menu, guard, nút, tab nhân sự hoặc tạo trang cấu hình của mốc D. Giao diện Phòng ban hiện vẫn có thể hiển thị khác quyền API. Không phát hành riêng bản này vào demo. Chưa chạy toàn hệ thống Docker, RabbitMQ, Redis, trình duyệt hay kiểm thử liên service của mốc E. Các luồng thay đổi cơ cấu qua module Nhân viên vẫn theo quy tắc hiện có. Không đổi JWT, migration, dữ liệu demo hay mã nguồn nguyên khối.

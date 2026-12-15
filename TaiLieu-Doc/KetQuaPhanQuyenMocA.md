# Kết quả mốc A: dữ liệu và cơ chế quyền

Ngày thực hiện: 15/12/2026. Phạm vi: service Nhân sự trong `src/DichVu/NhanSu.Api`. Mốc A đã triển khai ở mã nguồn và kiểm thử trên database riêng; chưa triển khai các mốc B–E.

## Phần đã hoàn thành

- Enum `HoatDong` với mã ổn định: Xem=1, Them=2, Sua=3, Xoa=4, PhanCongTruongPhong=5, XemNhanSu=6.
- Bảng `ChucNang`, bảng `VaiTro_Quyen` và cột `VaiTro.PhienBanKhoiTaoQuyen`.
- Migration `20261215030559_ThemDuLieuPhanQuyen` sinh bằng EF Core 8. Migration cũ được giữ nguyên; migration mới chỉ thêm hai bảng, index/FK/check constraint và một cột mặc định 0.
- Danh mục PHONG_BAN và quyền khởi tạo: ADMIN 6, DIRECTOR 6, MANAGER 2, USER 0. Các quyền này mới là dữ liệu chuẩn bị, chưa tự áp dụng vào endpoint Phòng ban.
- Khởi tạo catalog, grant và dấu phiên bản trong một transaction, có khóa ứng dụng SQL theo transaction để tuần tự hóa các lượt seed quyền.
- Chạy lại seed không cấp lại quyền đã thu hồi, không xóa quyền đã cấu hình trên vai trò USER và không thay quan hệ tài khoản–vai trò.
- `IPhanQuyenService`/`PhanQuyenService`: đọc quyền hiện tại từ DB theo định danh đăng nhập; hợp nhiều vai trò, loại trùng, bỏ tài khoản khóa/xóa, vai trò/chức năng đã xóa, bỏ thao tác không hỗ trợ và yêu cầu có Xem trước các thao tác khác.
- Kiểm quyền quản trị từ vai trò ADMIN hiện tại trong DB, độc lập với grant Phòng ban; không tin role do client/JWT đưa ra để suy quyền mới.
- `YeuCauQuyenAttribute`, requirement, policy provider và handler dùng chung; policy cũ vẫn do cơ chế ASP.NET Core mặc định xử lý. Chưa gắn attribute mới vào controller nghiệp vụ.
- Lỗi đọc nguồn quyền trả lỗi dịch vụ 503, có log ở server; không cấp mặc định hoặc chuyển thành 403. Hủy request được truyền xuống EF.

## Kết quả kiểm chứng

| Kiểm tra | Kết quả |
| --- | --- |
| Build solution `src/DichVu/BonService.sln --no-restore` | Đạt, 0 lỗi |
| NUnit trên SQL Server thật và HTTP TestServer | 22/22 ca đạt, 0 bỏ qua |
| Database mới, ma trận mặc định và model so với migration snapshot | Đạt |
| Nâng từ migration cũ, giữ ID vai trò/dữ liệu nhật ký cũ | Đạt |
| Seed lặp, thu hồi một/toàn bộ quyền, giữ cấu hình USER và dữ liệu nghiệp vụ | Đạt |
| Hai lượt seed quyền đồng thời và rollback khi lỗi lưu grant | Đạt |
| Hợp quyền nhiều vai trò; nguồn cấp còn lại; đọc lại sau thu hồi | Đạt |
| JWT khai vai trò khác DB, tài khoản không tồn tại/chưa đăng nhập | Đạt |
| Tài khoản khóa/xóa, vai trò/chức năng xóa, quyền lạ, thiếu Xem | Đạt |
| PK/FK và check constraint chặn grant trùng hoặc không hợp lệ | Đạt |
| Policy mới: 401, 403, cấp/thu hồi, nhiều attribute AND, AllowAnonymous | Đạt |
| Policy mặc định và named policy cũ; CRUD Phòng ban khi không có grant mới | Đạt |
| Đăng nhập, cookie, refresh, logout/blacklist, hồ sơ chính chủ | Đạt |
| IDOR hồ sơ/ảnh: chính chủ, cùng phòng, khác phòng và người ngoài | Đạt |

Các file báo cáo máy nằm trong `KiemTraChay/MocA/`; xem hướng dẫn chạy tại [README bộ thử](../KiemThu/PhanQuyen.MocA/README.md). Mỗi ca tạo/xóa database ngẫu nhiên riêng trên SQL Server phát triển. HTTP TestServer dùng cache/bus bộ nhớ và không gửi thư ra ngoài.

Build vẫn có cảnh báo nullable ở các file nghiệp vụ cũ không thuộc thay đổi mốc A; hai project Dự án/Thông báo có cảnh báo NU1900 do không tải được nguồn kiểm tra vulnerability NuGet. Không phát sinh cảnh báo từ mã quyền hoặc bộ thử mới ở lượt xác nhận cuối. Không coi kết quả build là kết quả kiểm tra vulnerability.

## Kiểm soát phạm vi thay đổi

Đã đối chiếu SHA-256 toàn bộ file C# hiện có của `src/DichVu` trước/sau mốc A. Chỉ năm file cũ thay đổi do mốc này:

1. `NhanSu.Api/Program.cs`: đăng ký cơ chế quyền dùng chung.
2. `NhanSu.Api/DuLieu/ApplicationDbContext.cs`: thêm ánh xạ schema quyền.
3. `NhanSu.Api/DuLieu/KhoiTaoDuLieu.cs`: gọi khởi tạo quyền sau phần khởi tạo hiện tại.
4. `NhanSu.Api/Mien/VaiTro.cs`: thêm dấu phiên bản khởi tạo.
5. `NhanSu.Api/Migrations/ApplicationDbContextModelSnapshot.cs`: snapshot được EF sinh lại.

Các file controller/service nghiệp vụ hiện có, cơ chế đăng nhập/JWT và ba service Nghỉ phép/Dự án/Thông báo không bị sửa trong mốc A. Frontend, route Gateway và schema nghiệp vụ cũ không bị chuyển quyền. Các thay đổi chưa commit của đợt 6 hạng mục được giữ nguyên, không reset hoặc ghi đè.

## Giới hạn và bước tiếp theo

- Chưa chạy migration/redeploy vào database và stack Docker đang dùng để demo. Bản chạy hiện tại tiếp tục dùng phiên bản trước mốc A; không lấy health của bản đó làm bằng chứng chạy được mã mới.
- Chưa có API `/api/phan-quyen`, màn quản trị, menu động hoặc nút theo quyền mới. Đây là công việc của mốc B–D.
- Chưa áp dụng phạm vi XemNhanSu hay quyền PhanCongTruongPhong lên API nghiệp vụ; mốc C sẽ kết hợp quyền thao tác với điều kiện tài nguyên. Grant không tự tạo thẩm quyền quản lý phòng.
- Chưa chạy lại toàn bộ luồng RabbitMQ/ACK và giao diện vì mốc A không thay chúng; cần hồi quy toàn stack ở mốc E.
- Khi triển khai phiên bản API có model mới, phải chạy migration trước bằng tài khoản migration hiện có. API thường giữ quyền DML hiện tại; không nâng lên tài khoản DDL.

Mốc tiếp theo là B: API quyền cá nhân/quản trị, danh mục hỗ trợ, nhật ký sửa ma trận và kiểm xung đột cấu hình. Dừng ở mốc A trong đợt này.

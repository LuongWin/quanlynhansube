# Sử dụng và triển khai phân quyền Phòng ban

Đợt này chuyển Phòng ban và màn quản trị Phân quyền sang quyền động. Các nghiệp vụ khác tiếp tục theo vai trò hiện có.

Đã bổ sung [tài khoản Admin gốc](AdminGoc.md). Admin gốc luôn đủ quyền và được bảo vệ khỏi khóa, xóa, hạ quyền. Ma trận ADMIN chỉ thu hồi quyền của các quản trị viên thường.

## Sử dụng

Đăng nhập ADMIN và chọn Phân quyền trong menu. Chọn vai trò rồi đánh dấu quyền cần cấp. Chọn Xem trước khi chọn các thao tác còn lại. Bỏ Xem sẽ bỏ các quyền phụ thuộc trong bản chỉnh sửa. Lưu thay đổi áp dụng cho mọi tài khoản mang vai trò đó. Người có nhiều vai trò nhận hợp quyền từ các vai trò đang hoạt động.

Khi nhận thông báo xung đột, chọn Tải lại quyền, kiểm tra cấu hình mới và chỉnh lại. Không tự lưu đè cấu hình của người trước. Hoàn tác khôi phục bản vừa đọc. Thu hồi toàn bộ cần xác nhận. ADMIN vẫn vào được màn Phân quyền để tự khôi phục quyền Phòng ban.

Xem nhân sự còn phụ thuộc phạm vi nghiệp vụ. ADMIN và DIRECTOR xem mọi phòng. MANAGER phải đang được phân công làm trưởng phòng. Người chỉ có Xem không tải hồ sơ hoặc danh sách ứng viên. Quyền Phòng ban không cấp quyền gửi thông báo.

Sau khi lưu, API áp dụng quyền cho request tiếp theo. Giao diện đồng bộ khi vào trang Phòng ban, quay lại cửa sổ hoặc gặp 403. Khi request ghi bị từ chối, giao diện hiển thị lỗi và tải lại quyền, không tự gửi lại thao tác ghi.

## Chạy kiểm thử riêng

Từ thư mục backend, cần Docker Compose hỗ trợ các thẻ override trong tệp đi kèm, SQL và các thư viện .NET đã restore.

```powershell
docker compose -p kiem-thu-quyen -f docker-compose.yml -f docker-compose.kiem-thu-quyen.yml up -d --build --wait --wait-timeout 250
pwsh -NoProfile -File Scripts/KiemTraPhanQuyen.ps1 -MoiTruongRieng
pwsh -NoProfile -File Scripts/KiemTraHoiQuyMocDE.ps1
```

Stack này dùng volume, network và image riêng. Gateway ở 15214, SQL ở 15335. Redis và RabbitMQ không mở cổng host. Các script tạo dữ liệu thử trong stack riêng. File token trong KiemTraChay bị Git bỏ qua.

Kiểm thử trình duyệt dùng Chrome và playwright-core được phân giải qua Node. Có thể cấp NODE_PATH tới thư mục node_modules đã có thư viện. Script KiemThu/GiaoDienPhanQuyen.cjs tự phục vụ bản Angular đã build trong KiemTraChay/MocDE/development/browser hoặc production/browser. Chỉ thay cổng API trong nội dung JavaScript phục vụ thử nghiệm. Chặn yêu cầu ra internet, vì vậy font biểu tượng Google của các màn cũ có thể hiển thị bằng chữ.

```powershell
# Chạy từ thư mục frontend, cần node_modules đã có.
node node_modules/@angular/cli/bin/ng.js build --configuration development --output-path=../quanlynhansube/KiemTraChay/MocDE/development
node node_modules/@angular/cli/bin/ng.js build --configuration production --output-path=../quanlynhansube/KiemTraChay/MocDE/production

# Chạy từ thư mục backend sau khi Node phân giải được playwright-core.
node KiemThu/GiaoDienPhanQuyen.cjs development
node KiemThu/GiaoDienPhanQuyen.cjs production
node KiemThu/TrangThaiQuyen.mjs
```

Các ca lỗi 503 và 401 được mô phỏng ở mạng của trình duyệt. Nhánh làm mới thành công gọi API refresh thật. Các ca quyền, lưu ma trận, xung đột, hồ sơ, CRUD và danh mục gọi backend thật.

Dừng stack thử bằng lệnh sau. Giữ volume để đối chiếu và không chạy down -v trên stack demo.

```powershell
docker compose -p kiem-thu-quyen -f docker-compose.yml -f docker-compose.kiem-thu-quyen.yml stop
```

## Phát hành cùng phiên bản

Sao lưu database và cấu hình quyền hiện tại. Tạo bản phát hành chứa backend Nhân sự, Gateway và frontend cùng đợt. Giữ tài khoản migration riêng, API dùng tài khoản api_NhanSu có quyền DML. Chạy migration/seed bằng container migration-nhansu trước khi chuyển frontend. Migration của mốc A chỉ bổ sung dữ liệu, seed sau này không phục hồi quyền đã thu hồi.

Chọn cửa sổ cập nhật để không dùng frontend cũ với API đã siết quyền. Kiểm tra đăng nhập, ADMIN mở cấu hình, bốn vai trò, danh mục hai màn phụ thuộc và health của bốn service sau khi chuyển. Đọc báo cáo kiểm thử trước khi phát hành lên dữ liệu demo.

Khi cần quay lui, khôi phục cặp backend/frontend trước đợt phân quyền, giữ các bảng mới để đối soát. Không chạy Down migration hoặc ghi đè ma trận đã lưu bằng seed mặc định.

OpenAPI Nhân sự tại OpenAPI/nhansu.json. Bộ Postman riêng tại Postman/PhanQuyen.postman_collection.json mặc định gửi lại đúng ma trận vừa đọc. Dùng token tài khoản thử, chọn maVaiTro, đọc ma trận để lấy ETag trước khi gửi PUT.

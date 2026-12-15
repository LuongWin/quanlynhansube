# Chạy với SQL Server trên Windows

> Hướng dẫn này lưu lại phương án trước. Máy hiện tại đã chuyển dữ liệu trở về Docker. Dùng [hướng dẫn Docker](ChayDocker.md) và `Scripts/ChayDocker.ps1` để chạy dự án hiện tại. Các database Windows còn giữ làm bản dự phòng, không tự đồng bộ với Docker.

Máy hiện tại đã chuyển ngày 15/12/2026 sang SQL Server 2022 cài sẵn, instance `MSSQLSERVER`. Trong SSMS kết nối `DESKTOP-GDTF1D1` hoặc `.`, chọn **Windows Authentication** bằng tài khoản Windows hiện tại.

Năm database đã chuyển là `NhanSuMoiNen`, `NhanSuMoiNhanSu`, `NhanSuMoiNghiPhep`, `NhanSuMoiDuAn`, `NhanSuMoiThongBao`. Các database có sẵn như `HRM_DB` được giữ nguyên. Ứng dụng hiện dùng bốn database nghiệp vụ. Bản nền dùng `NhanSuMoiNen`.

API và Gateway chạy bằng .NET trên Windows, dùng xác thực Windows qua kết nối cục bộ. Redis và RabbitMQ tiếp tục chạy Docker. Cấu hình SQL Server vẫn giữ Windows Authentication, TCP vẫn tắt. Quyền database của API là quyền sẵn có của tài khoản Windows chạy tiến trình, phù hợp môi trường phát triển cá nhân hiện tại.

## Khởi động

Từ thư mục backend chạy PowerShell bằng tài khoản Windows có quyền vào các database.

```powershell
./Scripts/ChaySqlWindows.ps1
```

Lệnh khởi động Redis, RabbitMQ và năm tiến trình .NET. Gateway tiếp tục tại `http://localhost:5214`, frontend giữ nguyên cổng 4200. Nếu đã chạy, dừng đúng các tiến trình trước khi chạy lại.

```powershell
./Scripts/DungBonService.ps1
```

Sau khi sửa code cần build lại trước khi khởi động.

```powershell
dotnet build src/DichVu/BonService.sln
```

Khi có migration mới dùng `Scripts/CapNhatDatabaseBonService.ps1`. Script đọc kết nối Windows trong cấu hình Development. Không cần chạy migration chỉ để sử dụng dữ liệu đã chuyển.

## Cấu hình và dữ liệu sao lưu

Các file `appsettings.Development.json` là cấu hình riêng của máy, được Git bỏ qua. `docker-compose.override.yml` riêng máy đưa SQL Server, các API và migration Docker vào profile `du-phong-docker`, nên `docker compose up -d` mặc định chỉ chạy Redis và RabbitMQ. Chạy ứng dụng bằng script Windows ở trên. Các lệnh Compose chỉ định riêng `-f docker-compose.yml` sẽ bỏ qua override local.

Thông tin chuyển nằm trong `KiemTraChay/ChuyenSqlWindows/DaChuyen.json`. Script khởi tạo nhận biết file này để giữ kết nối Windows.

Bản sao lưu mới nằm tại `Backups/ChuyenSqlWindows-20261215-150622/`, gồm năm file `.bak`, cấu hình trước khi chuyển và báo cáo đối chiếu từng bảng. Khi chuyển đã dừng các API ghi dữ liệu, chạy backup với CHECKSUM, RESTORE VERIFYONLY, DBCC CHECKDB và đối chiếu số dòng cùng checksum từng bảng. Tất cả đều thành công.

Container `nhansu-moi-sqlserver-1` đã dừng, volume `nhansu-moi_dulieu-sql` được giữ lại làm nguồn dự phòng. Dữ liệu Windows sẽ tiếp tục thay đổi khi sử dụng. Không chạy đồng thời hệ thống Docker cũ hoặc coi nguồn Docker cũ là bản cập nhật mới nhất.

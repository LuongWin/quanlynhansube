# Chạy dự án bằng Docker

Cài Docker Desktop, bật Linux containers và chờ Docker sẵn sàng. Máy chạy backend theo cách này không cần cài SQL Server hay .NET SDK. Cần Node.js và npm để chạy frontend ngoài Docker. Clone frontend `quanlynhanfe` và backend `quanlynhansube` cạnh nhau.

Trong terminal tại backend chạy một lệnh.

```powershell
docker compose up -d --wait --wait-timeout 600
```

Trên Windows có PowerShell 7 cũng có thể dùng script tương đương.

```powershell
./Scripts/ChayDocker.ps1
```

Máy hiện tại đang dùng các image đã kiểm tra hoạt động. Code Dự án đang sửa dở và build báo CS0535, nên chưa xác nhận clone sạch có thể build lại thành công. Bộ `Backups/BoDockerChayOn-20261215/` chứa image ứng dụng cùng `compose.json` và `HUONG-DAN.md` để máy khác chạy đúng phiên bản hiện tại mà không build code. Chuyển riêng bộ này vì Git bỏ qua thư mục Backups. Bộ này không chứa dữ liệu người dùng trên máy nguồn. Khi code đã hoàn thiện có thể dùng `./Scripts/ChayDocker.ps1 -BienDichLai` để cập nhật image.

Lần đầu cần mạng để tải image, package và chữ ký ClamAV. Những lần sau Docker dùng lại dữ liệu trong volume. Nếu muốn sinh mật khẩu riêng cho máy phát triển, chạy `Scripts/KhoiTaoMoiTruong.ps1` và `Scripts/KhoiTaoBonService.ps1 -ChiTaoCauHinh` trước lần khởi động đầu tiên. Không cần các bước này nếu dùng cấu hình phát triển mặc định có sẵn trong Compose.

Trong terminal frontend chạy `npm ci` ở lần đầu, sau đó `npm start`. Truy cập `http://localhost:4200`. Gateway backend ở `http://localhost:5214`.

## Database

SQL Server 2022 trong Docker dùng image Linux chính thức `mcr.microsoft.com/mssql/server:2022-latest`. Linux là hệ điều hành bên trong container. Người dùng vẫn làm việc trên Windows và dùng SSMS để quản lý SQL Server.

Trong SSMS nhập Server Name `127.0.0.1,14335`, chọn SQL Server Authentication, tài khoản `sa`, lấy mật khẩu `MAT_KHAU_SQL` trong `.env`, bật Trust Server Certificate. Nếu máy mới chưa tạo `.env`, mật khẩu phát triển mặc định được khai báo trong Compose.

Bốn API dùng các database `NhanSuMoiNhanSu`, `NhanSuMoiNghiPhep`, `NhanSuMoiDuAn`, `NhanSuMoiThongBao`. `NhanSuMoiNen` được giữ từ bản nền trên máy hiện tại. Máy mới khởi tạo bốn database nghiệp vụ qua container `khoi-tao-sql` và các container `migration-*`. Các container khởi tạo kết thúc với mã 0 là bình thường.

## Dữ liệu trên máy khác

Clone code và chạy Compose sẽ dựng môi trường cùng schema và dữ liệu seed. Dữ liệu người dùng đã nhập trên máy hiện tại không tự đi theo Git hoặc Docker image. Để có cùng dữ liệu cần bàn giao file backup qua kênh phù hợp và khôi phục vào các database Docker của máy nhận. Với dữ liệu được mã hóa phải giữ khóa mã hóa tương ứng. Ảnh và tệp đính kèm phải bàn giao cùng dữ liệu database. Không commit database, khóa hoặc mật khẩu vào Git.

Ngày 15/12/2026 đã chuyển lại đủ năm database mới nhất từ Windows về Docker. Bản Windows được giữ nguyên làm dự phòng và sẽ không tự cập nhật theo Docker. Bản sao lưu cả hai phía nằm trong `Backups/ChuyenLaiDocker-20261215-163823/`. Trước khi chạy API đã đối chiếu số dòng và checksum từng bảng, chạy RESTORE VERIFYONLY và DBCC CHECKDB thành công.

## Dừng và kiểm tra

```powershell
docker compose ps -a
docker compose stop
```

Lệnh dừng giữ nguyên các volume chứa dữ liệu. Không dùng `docker compose down -v` khi cần giữ dữ liệu. Khi backend đã được dựng có thể quản lý các container trong Docker Desktop. Lệnh `docker compose up -d --wait --wait-timeout 600` xử lý thứ tự chờ các thành phần sẵn sàng.

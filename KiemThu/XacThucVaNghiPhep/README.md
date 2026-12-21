# Kiểm thử Xác thực và Quy trình Nghỉ phép

Bộ kiểm thử NUnit (`KiemThu.XacThucVaNghiPhep`) kiểm tra các luồng:
- Đăng ký tài khoản (`DangKyAsync`): kiểm tra dữ liệu đầu vào, chống trùng tên đăng nhập/email (`409`), băm mật khẩu BCrypt và luôn gán vai trò `USER` (không tự cấp quyền quản trị).
- Bảo vệ phiên (`ChanTokenMiddleware`): từ chối token đã thu hồi với mã `401`.
- Nghỉ phép (`DonTuService`): tạo đơn, kiểm tra khoảng ngày hợp lệ và chống trùng ngày (`409`), xem chi tiết theo quyền (`403`), duyệt/từ chối bắt buộc lý do (`400`), ngăn xử lý lặp (`409`) và xem lịch sử xử lý (`LichSuDonTuResponse`).

## Lệnh chạy kiểm thử

Từ thư mục gốc repository trên máy có cài .NET 8 SDK:

```powershell
dotnet test KiemThu/XacThucVaNghiPhep/XacThucVaNghiPhep.csproj
```

## Kết quả chạy thực tế

- Môi trường hiện tại không cài sẵn `.NET SDK` (`dotnet`) và `docker`, nên bộ kiểm thử chưa được biên dịch và thực thi trên máy này.
- Cần chạy lệnh `dotnet test` trên máy có .NET 8 SDK để xác nhận kết quả thực thi.

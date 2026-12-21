# Kiểm thử API quản lý nhân sự bằng Postman

## Chạy thử trong Postman Desktop

1. Chọn **Import → files** và chọn duy nhất [HRM-Microservices.postman_collection.json](HRM-Microservices.postman_collection.json). Collection mới tên **HRM • Microservices | API và kiểm thử**. Bốn collection cũ có thể giữ lại hoặc thu gọn trong Postman.
2. Mở tên collection → **Variables**. Để gatewayUrl là http://localhost:5214 nếu dùng Docker của dự án. Điền tenDangNhap và matKhau bằng tài khoản quản trị thử nghiệm. Chỉ dùng giá trị cục bộ, không chia sẻ mật khẩu, token hoặc khóa. Giữ choPhepGhi ở false. Chọn **No Environment** để tránh biến trùng tên.
3. Chạy riêng thư mục **05** bằng menu **… → Run folder**. Giữ thứ tự 19 request, một lần lặp. Đăng nhập ở bước 06 của thư mục tự lưu accessToken. Nếu lỗi đăng nhập, dừng và kiểm tra tài khoản. Các mã 401, 400 và 409 ở bước 14–18 là kết quả mong đợi.
4. Chụp bảng kết quả có tên request, số kiểm tra đạt và thời gian. Che thông tin cá nhân và token. Để xem từng API, mở **01 → Xác thực → Đăng nhập** rồi **Send** trước khi thử các thư mục nghiệp vụ.

## Phạm vi

| Thư mục | Qua Gateway | Chỉ kết nối trực tiếp | Tổng thao tác OpenAPI |
| --- | ---: | ---: | ---: |
| 01 Nhân sự | 63 | 10 | 73 |
| 02 Nghỉ phép | 18 | 2 | 20 |
| 03 Dự án | 58 | 3 | 61 |
| 04 Thông báo và chat | 69 | 2 | 71 |
| Tổng | 208 | 17 | 225 |

Mỗi thao tác tính theo bộ ba service, phương thức HTTP và đường dẫn. Thư mục 00 có hai API của Gateway và bốn đường dẫn kiểm tra sẵn sàng dùng lại từ các service. Tổng cộng collection có 281 request gồm 225 thao tác, 6 kiểm tra Gateway và 50 request theo kịch bản. Các sự kiện SignalR và nội dung tĩnh nằm ngoài đặc tả OpenAPI.

Gateway chuyển /health/{service} đến /health/ready và thêm tiền tố phân hệ cho /api/tep-tin. Các thư mục nội bộ chứa 9 API /noi-bo và 8 đường dẫn /health, /health/live trực tiếp. Docker mặc định không công khai các cổng này. Chỉ cấu hình biến URL trực tiếp và khóa dịch vụ trong môi trường nội bộ được phép. Không đưa khóa vào file nộp.

## Dùng các mẫu có tham số

- Đọc **Description** để xem đường dẫn gốc. Lấy ID từ API danh sách và điền biến tương ứng, ví dụ duAnId, nhanVienId, donTuId. Bật bộ lọc tùy chọn ở **Params**. Các mẫu JSON cần điều chỉnh theo dữ liệu, quyền và ngày thực tế. Chọn tệp tại **Body → form-data**.
- Chỉ đặt choPhepGhi thành true khi định gửi một thao tác ghi trên dữ liệu thử. Đặt lại false sau đó. Các thao tác chỉnh sửa trong 01–04 và 06–08 sẽ bị bỏ qua theo mặc định. Đăng nhập, làm mới token và các phép thử trong 05 vẫn chạy. Không chạy cả collection. Thư mục 05 có gửi dữ liệu cố ý sai và thử trùng tên đăng nhập, chỉ dùng trên hệ thống thử nghiệm.
- Khi cập nhật ma trận quyền, đọc đúng vai trò trước để lấy ETag và sửa nội dung quyền cho phù hợp. Khi thử lại yêu cầu tạo đơn thủ công, thay {{$guid}} bằng cùng một khóa cố định cho các lần gửi của cùng một đơn.

## Kịch bản nâng cao

- **06** thay cho LuongNghiPhepThongBao. Điền tenNhanVien và matKhauNhanVien của nhân viên có người duyệt. Dùng ngày nghỉ hợp lệ giống nhau ở bước 2 và 5. Xóa maYeuCau, donTuId và maSuKien trước một lượt mới. Khi mô phỏng mất phản hồi, giữ cùng maYeuCau. Chạy từng bước để ghi nhận PENDING, khôi phục dịch vụ và kiểm tra COMPLETED. Collection không tự tắt hoặc bật Docker.
- **07** thay cho PhanQuyen. Đăng nhập quản trị ở 01, chọn maVaiTro hợp lệ rồi đọc ma trận trước khi lưu. Collection mới dùng chung gatewayUrl. Môi trường phân quyền riêng trước đây dùng cổng 15214.
- **08** thay cho TaiLenTep. Chọn phanHe trong nhan-su, nghi-phep, du-an hoặc thong-bao. Điền congViecId, donId và thongBaoId, chọn lại tệp cho từng request tải lên. Kiểm tra ID trước khi xóa.
- **05** thay cho KiemTraBonService. Bốn tệp cũ là nguồn kịch bản của trình tạo. Giữ chúng trong Git. Để tạo lại sau khi cập nhật OpenAPI, chạy `node Scripts/TaoPostmanHRM.cjs` từ thư mục backend. Lệnh ghi đè tệp tổng hợp.

## Kết quả kiểm tra cục bộ

Newman 6 chạy thư mục 05 trên Gateway cổng 5214 với tài khoản thử nghiệm. Hai lần đăng nhập có thêm kiểm tra JWT nên 19 request tương ứng 21 phép kiểm tra. Kết quả đạt 21/21, gồm 14 phản hồi 200, một 401, ba 400 và một 409. Một lượt riêng đăng nhập rồi gửi 49 GET không yêu cầu ID qua Gateway đều trả 200, bao gồm các đường dẫn sức khỏe lặp lại. Đây là kiểm tra mã HTTP và sự hiện diện của token. Chưa chạy toàn bộ các thao tác ghi, kịch bản nâng cao hoặc kiểm thử sự cố trong lượt này.

# Redis: xác thực và cache số liệu

Thay đổi ngày 16/12/2026, áp dụng cho `src/DichVu`. Không sửa backend nguyên khối trong `src/Backend`.

## Phân chia trách nhiệm

- SQL quyết định hash mật khẩu, trạng thái tài khoản, vai trò, refresh token, trạng thái công việc và trạng thái đọc thông báo.
- Redis giữ bộ đếm đăng nhập sai/khóa tạm, giới hạn request refresh và blacklist access token. Không tiếp tục đọc/ghi `auth_account:*` hay ghi `refresh_token:*`; khóa cũ tự hết hạn theo TTL, không cần flush Redis.
- Đăng nhập lấy thông tin xác thực mới từ SQL. Reset số lần đăng nhập sai được await trong request, không dùng Task.Run với DbContext scoped.
- `INCR` và TTL thực hiện trong Lua nguyên tử, sửa cả bộ đếm cũ bị thiếu TTL. Lỗi kiểm tra/tăng/ghi khóa bảo mật được truyền ra thay vì giả lập kết quả hợp lệ. Refresh dùng `SET NX` kèm TTL 2 giây; SQL tiếp tục chống dùng lại token.
- Đăng xuất thu hồi refresh token trong SQL trước khi ghi blacklist. Middleware bỏ bước tra blacklist riêng cho POST `/api/xac-thuc/dang-xuat` để SQL vẫn chạy khi Redis lỗi; endpoint vẫn yêu cầu JWT hợp lệ bằng `[Authorize]`. Lỗi ghi blacklist trả 503, không báo thu hồi toàn bộ phiên thành công.
- Cả bốn service giữ namespace blacklist chung hiện có. Redis lỗi ở bước kiểm tra phiên vẫn chặn request; cache hiển thị không thay đổi chính sách bảo mật này.

## Hai cache hiển thị

Thư viện `BoNhoDem.DungChung` dùng `IDistributedCache`, không đọc entity/DbContext của service khác.

| Dữ liệu | Nhóm khóa logic | TTL dữ liệu | Vô hiệu hóa |
| --- | --- | --- | --- |
| Số thông báo chưa đọc | `ThongBao:chua-doc:{NhanVienId}` | 30 giây | Gửi thủ công thành công; đánh dấu một/tất cả đã đọc; consumer `ThongBaoDaLuuEvent` sau commit vô hiệu hóa mọi người nhận, kể cả offline |
| Tiến độ dự án | `DuAn:tien-do:du-an` | 30 giây | UnitOfWork lưu thay đổi công việc, giai đoạn hoặc dự án thành công |
| Tiến độ giai đoạn | `DuAn:tien-do:giai-doan` | 30 giây | Như trên |

Các nhóm mang tiền tố `solieu:v1:` bên dưới namespace của `IDistributedCache`. Nhóm được đổi phiên bản khi ghi; dữ liệu được lưu theo phiên bản đã đọc trước truy vấn SQL. Vì vậy truy vấn cũ hoàn tất muộn không ghi đè cache phiên bản mới. Khóa phiên bản có TTL 1 ngày; dữ liệu cũ tự hết hạn sau 30 giây. Vô hiệu hóa hàng loạt chia lô 64 người nhận.

Thống kê cache theo từng ID, gom các ID cache miss vào một truy vấn SQL; cache cả kết quả 0 để tránh truy vấn lặp dự án trống. Service tiếp tục xác định quyền và danh sách ID được xem trước khi gọi repository thống kê. Kiểm tra điều kiện đóng giai đoạn, quyền hoặc thay đổi trạng thái vẫn dùng SQL, không dùng số liệu cache.

Mỗi thao tác cache số liệu chờ tối đa 500 ms. Lỗi đọc/ghi Redis hoặc JSON hỏng không làm mất thao tác nghiệp vụ đã lưu; đọc số liệu quay về SQL. Lỗi SQL và hủy request được truyền ra. Không có transaction SQL–Redis: nếu vô hiệu hóa thất bại, số liệu hiển thị có thể cũ trong thời gian TTL. Thông báo từ sự kiện được vô hiệu hóa khi consumer hiển thị nhận sự kiện sau commit, nên có độ trễ hàng đợi. Không dùng các con số này để quyết định nghiệp vụ.

## Kiểm chứng

```powershell
dotnet build src/DichVu/BonService.sln --no-restore
dotnet test KiemThu/Redis/Redis.csproj
```

Để chạy thêm hai kiểm thử Redis thật, đặt `REDIS_KIEM_THU` trỏ đến Redis thử nghiệm riêng (không dùng production) rồi chạy lại bộ kiểm thử. Các khóa thử có ID ngẫu nhiên và được dọn sau lượt chạy; không flush database.

```powershell
$env:REDIS_KIEM_THU = '127.0.0.1:CONG_REDIS_THU,abortConnect=false'
dotnet test KiemThu/Redis/Redis.csproj
```

Bộ kiểm thử bao gồm cache hit/TTL, JSON hỏng, Redis lỗi, lỗi SQL, hủy request, truy vấn cũ hoàn tất sau vô hiệu hóa, cache miss theo lô, phân biệt người dùng, đọc một/tất cả thông báo, người nhận offline, cập nhật tiến độ sau lưu, không dùng cache xác thực cũ và thứ tự thu hồi token. Kiểm thử Redis thật chạy 100 lần tăng đồng thời và 20 request refresh đồng thời.

Các kiểm thử truy vấn tiến độ dùng EF InMemory; chưa thay thế kiểm thử end-to-end với SQL Server/RabbitMQ và chưa có số đo tải thực tế. Chưa khẳng định mức cải thiện độ trễ.

Kết quả tại máy phát triển: build solution thành công; bộ Redis 18/18 đạt, gồm hai kiểm thử tích hợp trên container Redis 7 riêng đã được dọn sau khi chạy. Bộ hồi quy `KiemThu/TepTin.DungChung` chưa chạy được vì fixture có sẵn `KiemTraQuyenTepCongViec.cs:58` gọi constructor DuAnService thiếu tham số `kiemQuyen`. Thay đổi này chỉ cập nhật lời gọi constructor ThongBaoService trong fixture liên quan theo dependency cache mới, chưa sửa fixture phân quyền Dự án cũ.

Không cần migration. Khi đưa vào stack, rebuild/restart Nhân sự, Dự án và Thông báo; cập nhật tất cả replica Nhân sự để không còn instance dùng cache xác thực cũ. Dockerfile Dự án và Thông báo đã thêm thư viện cache mới. Không cần restart SQL, xóa volume hoặc xóa blacklist.

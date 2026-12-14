# Kết quả tách Dự án và công việc

Ngày kiểm chứng: 14/12/2026. Mốc Nghỉ phép đã push GitHub ở cả BE và FE trước khi bắt đầu đợt này. Đợt Dự án/công việc gồm **11 commit cục bộ: 9 BE + 2 FE**, có tag `du-an-cong-viec-chay-on` ở cả hai repo.

## Phần đã hoàn thành

- DuAn.Api chạy độc lập, chỉ tham chiếu thư viện DTO/sự kiện HopDong.LienService; không tham chiếu project nguyên khối hoặc entity/DbContext Nhân sự.
- Database NhanSuMoiDuAn có 9 bảng: DuAn, ThanhVienDuAn, GiaoViec, TepDinhKem, LichSuDuAn, InboxState, OutboxMessage, OutboxState và __EFMigrationsHistory. Migration khởi tạo khung được giữ; migration mới bổ sung nghiệp vụ.
- SQL login ứng dụng chỉ đọc/ghi DB Dự án, không đọc DB Nhân sự và không có quyền ALTER schema. Migration dùng login riêng. Không có khóa ngoại xuyên database.
- Gateway giữ các route FE đang dùng: `/api/du-an/*` và `/api/giaoviec/*`. DuAn.Api tự kiểm tra JWT, issuer, audience, hạn token và blacklist Redis của Nhân sự.
- API nội bộ Nhân sự hỗ trợ tra cứu theo lô/tìm kiếm nhân viên hoạt động. Chỉ trả ID, mã/tên, chức vụ/phòng ban và ảnh; yêu cầu JWT + khóa Dự án, không mở qua Gateway. Gọi HTTP có timeout 5 giây.

## Nghiệp vụ và nhất quán

Tạo/sửa/xóa mềm dự án; dự án riêng/công khai; danh sách/chi tiết/thêm/gỡ/đổi vai trò thành viên. Người tạo tự động là PM và được bảo vệ khỏi gỡ/hạ vai trò. Thành viên còn công việc chưa đóng không được gỡ. Người ngoài không đọc được thành viên, công việc, báo cáo hoặc lịch sử của dự án riêng. Dự án công khai cho người đăng nhập xem dưới vai trò Viewer.

PM/Team Lead hoặc quản trị giao việc cho thành viên; thành viên thường được tự giao cho mình. Người nhận phải thuộc dự án và được Nhân sự xác nhận hoạt động. Luồng Chưa nhận → Đang làm → Đánh giá → Đã đóng. Báo cáo bắt buộc khi nộp; quản lý được trả lại Đang làm qua API. Điểm đóng việc từ 1 đến 5; người nhận không tự đánh giá, kể cả là PM. Chặn vượt bước, duyệt lại, mở lại việc đã đóng và ghi công việc khi dự án đang tạm dừng/kết thúc.

Tạo dự án/việc hỗ trợ Idempotency-Key theo người tạo + payload, kể cả hai request đồng thời. Payload khác với khóa cũ trả 409. If-Match phát hiện màn hình cũ; rowversion bảo vệ cả khi client không gửi phiên bản. Thay đổi thành viên/công việc cùng cập nhật phiên bản dự án để tránh tranh chấp với gỡ thành viên hoặc đổi quyền đồng thời.

Dữ liệu, lịch sử và outbox được SaveChanges trong cùng transaction. Báo cáo nén GZip, danh sách không giải nén nội dung; chi tiết giải nén khi được phép đọc. Sự kiện chỉ chứa định danh/hành động/trạng thái, không mang báo cáo, mật khẩu hay token.

## Kiểm chứng đã chạy

| Bộ kiểm tra | Kết quả |
| --- | --- |
| Build solution Gateway + bốn API + hợp đồng | Thành công, 0 lỗi biên dịch |
| Build Docker Nhân sự/Dự án và chạy migration DB riêng | Thành công |
| Build Angular development | Thành công |
| Scripts/KiemTraDuAn.ps1 | 93 đạt, 0 lỗi |
| Scripts/KiemTraPhuThuocDuAn.ps1 -ThuNgatPhuThuoc | 42 đạt, 0 lỗi |
| Hồi quy Scripts/KiemTraNghiPhep.ps1 | 67 đạt, 0 lỗi |
| Gateway live và bốn probe database | Cả 5 trả HTTP 200 |
| Compose cuối lượt thử | 8 container hoạt động healthy, 4 migration kết thúc mã 0 |

Tổng cộng **202 kiểm tra tự động đạt** trong lượt xác nhận cuối. JSON/log đầy đủ nằm trong KiemTraChay, được bỏ qua bởi Git. Bộ Dự án có cả các kiểm tra chuẩn bị Nhân sự và phân quyền tài khoản.

Bộ phụ thuộc xác nhận hai lần tạo song song chỉ một tài nguyên/lịch sử; hai lần duyệt song song chỉ một quyết định thắng. Ngắt Nhân sự vẫn đọc dự án/việc và nhận việc được; tạo dự án mới trả 503/504 và không lưu dở; retry dự án đã tồn tại vẫn trả cùng ID. Ngắt RabbitMQ vẫn lưu việc/lịch sử/sự kiện outbox, retry không tạo thêm; khi broker trở lại, dispatcher gửi được sự kiện chờ. Đã xác nhận token giả và token đăng xuất tại Nhân sự bị Dự án từ chối.

## Kiểm tra giao diện thực tế

Đã dùng hai tài khoản thử PM và nhân viên để tạo dự án “Kiểm thử Dự án qua giao diện 14-12”, thêm nhân viên, giao việc, nhận việc, nộp báo cáo tiếng Việt, PM duyệt đóng 5/5. Tổng quan cập nhật 100% ngay sau duyệt mà không tải lại trang. Tab dòng thời gian Thông báo được ẩn trong mốc chuyển từng phần.

Tại thời điểm kiểm tra, cổng 4200 đang phục vụ ứng dụng Văn phòng điện tử khác. Bản build HRM được thử tại `http://127.0.0.1:4202` qua proxy API cùng nguồn tới Gateway 5214. Cấu hình FE trong Git vẫn mặc định 4200 → Gateway 5214; CORS Gateway giữ localhost:4200. Tiến trình kiểm thử và log nằm trong KiemTraChay/GiaoDienDuAn.json và GiaoDienDuAn.log. Khi cổng 4200 trống, thành viên chạy npm ci rồi npm start theo README thông thường.

## Phạm vi còn lại

Service Thông báo chưa có nghiệp vụ/consumer, nên sự kiện đã ra RabbitMQ chưa đồng nghĩa có hộp thư hoặc email cho người dùng. Khi tách Thông báo phải bổ sung consumer lưu inbox, chống xử lý trùng và cơ chế xử lý lỗi. TepDinhKem mới là bảng metadata, chưa có API upload tệp công việc. Chưa chuyển dữ liệu thử từ database nền cũ. Dashboard tổng hợp, chat/cuộc gọi/chấm công/sao lưu ngoài đợt này.

Lệnh dựng môi trường và quy tắc API: [HuongDanBonService.md](HuongDanBonService.md). Đợt này được giữ ở Git cục bộ, chưa push lên GitHub.

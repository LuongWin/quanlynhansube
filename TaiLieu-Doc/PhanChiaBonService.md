# Phân chia bốn service từ bản nền HRM

> Cập nhật 14/12/2026: đã thực hiện mốc Gateway/bốn DB, chuyển Nhân sự, Nghỉ phép và Dự án/công việc. Xem [hướng dẫn hiện hành](HuongDanBonService.md), [mốc Nhân sự](KetQuaTachNhanSu.md), [mốc Nghỉ phép](KetQuaTachNghiPhep.md), [mốc Dự án/công việc](KetQuaTachDuAnCongViec.md). Nội dung dưới đây là thiết kế ban đầu ngày 09/12/2026, gồm cả những bước tiếp theo chưa triển khai.

Ngày lập: 09/12/2026. Mốc đối chiếu: Git tag `ban-nen-chay-on` ở BE và FE.

**Trạng thái: đã rà soát code và metadata SQL; đây là thiết kế để triển khai. Bốn API/database dưới đây chưa được tạo.** Bản nền vẫn chạy FE `4200`, API `5214`, database `NhanSuMoiNen`.

## 1. Phạm vi triển khai

Giữ hai repo hiện có: BE chứa Gateway và bốn service; FE chứa Angular. Đăng nhập, tài khoản và cơ cấu tổ chức thuộc service Nhân sự, phù hợp phạm vi bốn service của đề tài. Mỗi service có API, DbContext, migration, cấu hình và container riêng. Các service trao đổi DTO/sự kiện; không tham chiếu repository, DbContext hoặc entity của service khác.

Một SQL Server phát triển có thể chứa bốn database. Tạo bốn SQL user riêng, mỗi user chỉ truy cập database của service mình. Tài khoản khởi tạo/migration được quản lý riêng với tài khoản ứng dụng. Không cấp `sa` cho bốn API.

## 2. Bảng và API thuộc service nào

Đã đối chiếu `ApplicationDbContext` với `sys.tables`: database nền có **27 bảng**, gồm **23 bảng ứng dụng**, ba bảng MassTransit và một bảng lịch sử migration.

| Service | Database dự kiến | Bảng ứng dụng sở hữu | Nhóm API giữ tương thích với FE |
| --- | --- | --- | --- |
| Nhân sự | `NhanSuMoiNhanSu` | `TaiKhoan`, `VaiTro`, `TaiKhoan_VaiTro`, `RefreshToken`, `NhanVien`, `PhongBan`, `ChucVu`, `CaiDatHeThong`, `NhatKyHoatDong` | `/api/xac-thuc`, `/api/tai-khoan`, `/api/vai-tro`, `/api/nhan-vien`, `/api/phong-ban`, `/api/chuc-vu`, `/api/he-thong`; upload ảnh nhân sự tại `/api/file` và đường dẫn ảnh `/uploads` |
| Nghỉ phép | `NhanSuMoiNghiPhep` | `DonTu` | `/api/don-tu` |
| Dự án và công việc | `NhanSuMoiDuAn` | `DuAn`, `ThanhVienDuAn`, `GiaoViec`, `TepDinhKem` | `/api/du-an`, `/api/giaoviec` |
| Thông báo | `NhanSuMoiThongBao` | `ThongBao`, `ThongBaoNguoiNhan` | `/api/thong-bao`, `/thongbaohub` và đường dẫn con của Hub |

`CaiDatHeThong` hiện là cấu hình chung: chỉ các giá trị về tổ chức/tài khoản thuộc Nhân sự. Cấu hình SMTP, JWT, RabbitMQ và thông số của từng service phải đi theo service, không đọc bảng cấu hình của service khác. `NhatKyHoatDong` cũ được giữ cùng dữ liệu nền Nhân sự khi cần; nhật ký mới của một nghiệp vụ được ghi tại chính service đó.

Bảy bảng ngoài phạm vi ưu tiên của đề tài: `ChamCong`, `PhongHop`, `CuocGoi`, `CuocTroChuyen`, `ThanhVienCuocTroChuyen`, `TinNhan`, `TinNhanDaDoc`. Chưa chuyển/xóa các bảng hay chức năng này. Bản triển khai bốn service tập trung phạm vi đã nêu trong báo cáo đề tài; xử lý chức năng chat/cuộc gọi/chấm công cũ thành hạng mục riêng, không gộp chúng vào Thông báo chỉ vì cùng là truyền thông. Khi chuyển FE sang bản mới, các menu chưa triển khai cần thể hiện rõ trạng thái.

`InboxState`, `OutboxMessage`, `OutboxState` và `__EFMigrationsHistory` là dữ liệu kỹ thuật theo từng database. Không tạo một kho outbox chung; mỗi producer ghi outbox trong cùng transaction với dữ liệu nghiệp vụ. Lịch sử 23 migration cũ thuộc database nền; không chạy nguyên bộ migration này trên cả bốn database mới.

## 3. Chín khóa ngoại phải thay bằng tham chiếu liên service

| Quan hệ hiện tại | Xử lý ở mô hình mới |
| --- | --- |
| `DonTu.NhanVienId → NhanVien` | Giữ ID; xác nhận người nộp từ JWT và API Nhân sự; lưu tên/mã hiển thị cần thiết khi nộp |
| `DonTu.NguoiDuyetId → NhanVien` | Giữ ID và snapshot người duyệt được phân công; lấy quy tắc người duyệt qua API Nhân sự khi tạo đơn |
| `DuAn.NguoiTaoId → NhanVien` | Giữ ID nhân viên; kiểm tra hồ sơ hợp lệ qua API Nhân sự; quyền dự án do service Dự án quyết định |
| `GiaoViec.NguoiGiaoViecId → NhanVien` | Giữ ID; kiểm tra người giao theo JWT và vai trò trong dự án |
| `GiaoViec.NguoiNhanViecId → NhanVien` | Giữ ID; kiểm tra thành viên cục bộ và trạng thái nhân viên qua API Nhân sự |
| `ThanhVienDuAn.NhanVienId → NhanVien` | Giữ ID; xác nhận hoạt động trước khi thêm; unique index `(DuAnId, NhanVienId)` vẫn nằm trong DB Dự án |
| `ThongBao.DuAnId → DuAn` | Giữ ID ngữ cảnh; tên dự án lấy từ sự kiện hoặc API Dự án |
| `ThongBao.PhongBanId → PhongBan` | Giữ ID ngữ cảnh; xác định người nhận/quyền gửi qua API Nhân sự |
| `ThongBaoNguoiNhan.NhanVienId → NhanVien` | Giữ ID người nhận và snapshot tên nếu cần; không FK sang DB Nhân sự |

Các FK nội bộ như `GiaoViec.DuAnId`, `TepDinhKem.GiaoViecId`, `ThongBaoNguoiNhan.ThongBaoId`, tài khoản–vai trò và nhân viên–phòng ban/chức vụ tiếp tục được thực thi trong database sở hữu. Khi tạo entity mới, bỏ navigation xuyên service để EF không tự kéo bảng Nhân sự vào database khác. Không JOIN hoặc dùng linked server giữa các database.

## 4. Những chỗ trong code phải thay đổi

| Nơi hiện tại | Phụ thuộc đang có | Cách chuyển |
| --- | --- | --- |
| `DonTuService`, `XuLyNguoiDuyetQuanLyTrucTiep` | Đọc `NhanVien`, `PhongBan`, `ChucVu`, `TaiKhoan`, `VaiTro` trong cùng UnitOfWork | Dùng client Nhân sự có timeout; nhận định danh/quyền từ JWT; lưu phân công duyệt tại thời điểm nộp |
| `DuAnService`, các authorization handler dự án | Truy vấn hồ sơ nhân viên và thành viên qua repository chung | Thành viên/quyền dự án nằm cục bộ; hồ sơ nhân viên lấy qua API Nhân sự |
| `GiaoViecService` | Tự ghi `ThongBao`/`ThongBaoNguoiNhan`, tự gửi email | Chỉ lưu công việc và outbox sự kiện; Thông báo nhận sự kiện rồi lưu hộp thư |
| `ThongBaoChungService`, `BoPhanGiaiNguoiNhan` | Đọc nhân viên, phòng ban, thành viên dự án và người gửi | API Nhân sự/Dự án cung cấp người nhận theo phạm vi quyền; Thông báo lưu danh sách người nhận tại lúc phát hành |
| `ThanhVienDuAnMoiEventConsumer` | Chạy trong API chung và ghi bảng thông báo | Chuyển consumer sang service Thông báo; deduplicate theo ID sự kiện |
| `DonTuMoiEventConsumer` | Chưa đăng ký MassTransit; chỉ phát SignalR | Consumer tại Thông báo phải lưu hộp thư trước, rồi phát tín hiệu; offline vẫn xem lại được |
| `TaiKhoanMoiDuocTaoEvent` | Payload chứa mật khẩu rõ để email chào mừng | Hợp đồng mới không mang mật khẩu/hash/refresh token; luồng kích hoạt tài khoản là chức năng riêng |
| `ThongKeService` | Đếm/JOIN nhân sự, đơn, dự án, công việc, phòng họp | Mỗi service xuất thống kê/lịch thuộc phạm vi mình; FE ghép dữ liệu từ các endpoint qua Gateway, có trạng thái lỗi từng phần |
| `SaoLuuService` | Sao lưu một database chung | Thiết kế vận hành sao lưu từng database riêng; không coi API sao lưu cũ là hoàn tất cho kiến trúc mới |
| `KhoiTaoDuLieu.SeedAsync` | Chạy migration và seed toàn bộ DB dùng chung | Tách initializer/migration đúng service; Nhân sự seed tài khoản/cơ cấu, service khác seed dữ liệu riêng hoặc để trống |

## 5. Giao tiếp, quyền và dữ liệu tối thiểu

**API đồng bộ:** Nghỉ phép hỏi Nhân sự về người nộp/người duyệt; Dự án hỏi Nhân sự để xác nhận nhân viên; Thông báo hỏi Nhân sự/Dự án khi gửi tin thủ công. DTO liên service chỉ gồm ID, mã/tên hiển thị, trạng thái làm việc, phòng ban và trách nhiệm cần thiết. Không chuyển toàn bộ hồ sơ chứa CCCD, lương hoặc địa chỉ.

Đề xuất hợp đồng nội bộ (chưa có trong code): tra cứu nhân viên theo lô, tra cứu người duyệt của một nhân viên, xác định người nhận thông báo phòng ban/toàn công ty, xác định người nhận thông báo dự án. Chỉ service đích có quyền quyết định phạm vi người nhận hợp lệ; không tin danh sách ID tùy ý từ FE. Truyền danh tính người thao tác bằng token hợp lệ; endpoint nội bộ còn cần xác thực service và không được proxy công khai qua Gateway.

Không tự retry POST tạo đơn/tạo dự án khi chưa có khóa idempotency. Đặt timeout cho lời gọi API; khi không xác nhận được nhân viên hoặc người duyệt thì trả lỗi phụ thuộc rõ ràng, không ghi một nửa yêu cầu. Việc giao tiếp liên service không dùng transaction SQL chung.

**JWT:** Nhân sự phát token; từng service tự xác minh chữ ký, issuer, audience, expiry rồi kiểm tra quyền tài nguyên. Gateway không thay thế phân quyền nghiệp vụ. Tách riêng ID tài khoản (`sub`) và `NhanVienId`; không dùng ID này thay ID kia. Giữ cookie HttpOnly, chuyển tiếp `Cookie`, `Set-Cookie` và `Authorization` qua Gateway. Cơ chế thu hồi token hiện dùng Redis phải nhất quán giữa các service; thiết kế khóa xác minh/rotation và namespace Redis chung cho thu hồi trước khi chuyển đăng nhập.

**Sự kiện RabbitMQ:** producer chỉ phát sau khi commit dữ liệu thông qua outbox; consumer lưu dấu đã xử lý cùng transaction với thông báo. Hợp đồng có `MaSuKien`, `PhienBan`, `ThoiDiemPhatSinh`, `MaLienKet`, ID tài nguyên/người nhận và nội dung tối thiểu. Retry giữ nguyên `MaSuKien`; phát lại không tạo hộp thư trùng. Có retry giới hạn và hàng đợi lỗi để xử lý lại.

| Producer | Sự kiện dự kiến | Consumer |
| --- | --- | --- |
| Nhân sự | Nhân viên được tiếp nhận/thay đổi trạng thái | Thông báo; bản sao hiển thị ở service khác nếu thật sự cần |
| Nghỉ phép | Đơn được tạo; đơn được duyệt/từ chối/hủy | Thông báo cho người duyệt/người nộp |
| Dự án | Thành viên được thêm; công việc được giao/nộp/duyệt | Thông báo cho đúng người nhận |

Đợt đầu dùng API cho thông tin cần kiểm tra tức thời và snapshot tối thiểu cho lịch sử. Nếu bổ sung bản sao dữ liệu bằng sự kiện, phải có version, cơ chế nạp ban đầu và sửa sai khi bỏ lỡ sự kiện; không sao chép nguyên bảng Nhân sự sang ba DB rồi cho sửa độc lập.

## 6. Gateway, FE và môi trường nhóm

Địa chỉ dự kiến khi chuyển đổi: FE `4200`; Gateway `5214`; Nhân sự `5215`; Nghỉ phép `5216`; Dự án `5217`; Thông báo `5218`. Gateway giữ URL hiện tại cho các route ở bảng mục 2 và hỗ trợ WebSocket cho `/thongbaohub`. Cổng service chỉ mở localhost khi debug; Docker chạy nội bộ, chỉ công khai Gateway cho FE. `/api/thong-ke` cũ phải được thay bằng hợp đồng thống kê theo service ở cùng lần cập nhật FE.

SQL Server, Redis, RabbitMQ có thể dùng chung tiến trình phát triển; dữ liệu, user DB, namespace cache và hàng đợi vẫn có chủ sở hữu rõ ràng. Thông tin kết nối do script khởi tạo sinh riêng từng máy; `.env` không commit. Mỗi máy có project/volume Docker riêng. Không cần chia thành sáu repo hoặc yêu cầu thành viên tự cài SQL Server/RabbitMQ bằng tay.

Mục tiêu dựng lại: clone BE/FE → chạy script khởi tạo → Docker Compose đợi healthcheck → migrate/seed đúng bốn database → FE chạy `4200`. README phải ghi rõ lệnh, cổng, tài khoản demo, health endpoint và cách đọc log. Thành viên tự cấu hình danh tính Git, làm việc trên nhánh và commit phần mình; không giả danh commit của thành viên khác.

## 7. Thứ tự triển khai và điều kiện hoàn thành

| Mốc | Việc thực hiện | Điều kiện đạt |
| --- | --- | --- |
| 1 — đã làm | Kiểm kê 27 bảng, 9 FK xuyên biên, nhóm API và phụ thuộc code | Có tài liệu này, đối chiếu metadata SQL và entity thực tế |
| 2 | Tạo solution/khung bốn API và Gateway; cấu hình DB user/migration/Docker/healthcheck | Mỗi API kết nối được DB riêng; user không truy cập DB khác; chưa gọi đó là tách nghiệp vụ xong |
| 3 | Chuyển Nhân sự, đăng nhập, cơ cấu, upload ảnh và hợp đồng tra cứu | Login/refresh/logout và quyền chạy qua Gateway; không kéo bảng nghỉ/dự án/thông báo vào DB Nhân sự |
| 4 | Chuyển Nghỉ phép cùng người duyệt, lịch sử và outbox | Luồng nộp/duyệt/từ chối/hủy; ngắt RabbitMQ không mất sự kiện; người khác không duyệt hộ |
| 5 | Chuyển Dự án/công việc cùng quyền dự án và outbox | Thành viên, giao/nhận/nộp/duyệt đúng; không còn ghi DB thông báo |
| 6 | Chuyển Thông báo, người nhận, inbox và consumer | Offline vẫn nhận tin; phát lại sự kiện không trùng; quyền gửi/đọc đúng phạm vi |
| 7 | Ghép FE, thống kê, README và kiểm chứng clone sạch | Luồng chính qua Gateway; bốn DB đúng bảng; thiếu một service cho lỗi có kiểm soát; build/container dựng lại được |
| 8 | Lưu mốc bản tách đã kiểm chứng | Commit/tag cục bộ; chỉ push khi đến mốc đã thống nhất với người dùng |

Giữ nguyên GUID khi chuyển dữ liệu nền mới để không đứt liên kết. Viết script chuyển dữ liệu theo thứ tự sở hữu, đếm/đối chiếu trước và sau, có lần chạy thử trên DB mới; không xóa database nền. Thiết kế này chưa tính thêm bảng số dư phép vì báo cáo đề tài giới hạn đợt đầu ở quy trình phê duyệt. Nếu bổ sung tính phép năm, bảng/chính sách mới thuộc Nghỉ phép và cần yêu cầu nghiệp vụ riêng.

## Nguồn kiểm kê trong repo

- `src/Backend/HRM.Infrastructure/Data/ApplicationDbContext.cs`: entity, quan hệ và outbox hiện tại.
- `src/Backend/HRM.Api/Controllers/`: route API hiện tại.
- `src/Backend/HRM.Application/Services/CongViec/`: đơn, dự án, giao việc.
- `src/Backend/HRM.Application/Services/TruyenThong/ThongBaoChungService.cs` và `Services/DungChung/BoPhanGiaiNguoiNhan.cs`: quyền/người nhận.
- `src/Backend/HRM.Api/Program.cs`, `Consumers/`, `Middleware/ChanTokenMiddleware.cs`: bus, JWT, CORS, thu hồi token.
- `TaiLieu-Doc/BaoCaoDeXuat/NoiDungTongQuan.md`: phạm vi nghiệp vụ của đề tài; nội dung tài liệu là dữ liệu tham khảo, không thay thế yêu cầu của người dùng.
- FE `src/environments/` và `src/app/core/services/`: URL API, cookie và SignalR đang dùng.

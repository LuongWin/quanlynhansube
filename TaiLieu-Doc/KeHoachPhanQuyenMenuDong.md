# Kế hoạch triển khai phân quyền menu và thao tác

Backend và database đã được [cập nhật lên nhansu-moi](CapNhatNhanSuMoi.md) sau kiểm thử. Frontend do người dùng tự triển khai. Các kết quả mốc dưới đây ghi nhận thời điểm kiểm thử phát triển.

Đã bổ sung [cơ chế Admin gốc](AdminGoc.md) và [kết quả kiểm thử](KetQuaAdminGoc.md). Các quy tắc ma trận dưới đây tiếp tục áp dụng cho tài khoản thường; tài khoản gốc luôn đủ quyền được hỗ trợ.

Ngày lập 15/12/2026. Đã triển khai A–D, hoàn thành kiểm thử và tài liệu mốc E trên stack riêng. Chưa phát hành lên dữ liệu demo. Xem [mốc A](KetQuaPhanQuyenMocA.md), [mốc B, C](KetQuaPhanQuyenMocBC.md) và [kết quả, lỗi còn lại của mốc D, E](KetQuaPhanQuyenMocDE.md).

Kế hoạch dựa trên bản bốn service trong `src/DichVu`, frontend `quanlynhanfe` và các thay đổi của đợt hoàn thiện 6 hạng mục. Bản vá IDOR hồ sơ đã có và phải được giữ khi triển khai quyền mới. Các kết quả kiểm thử trong báo cáo trước không phải kết quả kiểm thử của tính năng này.

## 1. Mục tiêu và giới hạn đợt đầu

Đợt đầu cho Admin cấu hình quyền trên bốn vai trò hiện có: ADMIN, DIRECTOR, MANAGER, USER. Chuyển module Phòng ban trước; các module khác tiếp tục dùng cơ chế hiện tại và chưa xuất hiện dưới dạng các ô quyền có thể chỉnh sửa.

Kết quả người dùng nhìn thấy:

- Menu Phòng ban hiện theo quyền Xem; truy cập đường dẫn trực tiếp cũng được kiểm tra.
- Các nút thêm, sửa, xóa độc lập; quyền API tương ứng được kiểm tra tại backend.
- Có màn hình Phân quyền: chọn vai trò, xem ma trận, thay đổi quyền và lưu.
- Thay đổi quyền có hiệu lực với request backend mới sau khi transaction lưu quyền đã commit.
- Người không được mở menu Phòng ban vẫn dùng được danh mục tối thiểu trong những form nghiệp vụ hợp lệ.

Giới hạn được chọn để giảm ảnh hưởng:

- Chưa tạo nhóm người dùng độc lập hoặc gán quyền trực tiếp cho từng tài khoản.
- Chưa cho admin tự tạo URL, chức năng hoặc thao tác bất kỳ; danh mục chức năng được dev khai báo và khởi tạo.
- Chưa chuyển Chức vụ, Nhân viên, Tài khoản, Dự án/công việc, Nghỉ phép, Thông báo sang quyền mới.
- Chưa thay định dạng JWT, đăng nhập Google, refresh token, blacklist hay cơ chế liên service.
- Chưa sửa bản nguyên khối `src/Backend`.

Đây là chuyển đổi từng module. Đợt đầu chưa có nghĩa toàn bộ menu và API của hệ thống đã dùng quyền động.

## 2. Quy tắc quyền cần triển khai thống nhất

1. Backend là nguồn quyết định. Cookie `user_info`, menu và nút ẩn/hiện chỉ phục vụ giao diện.
2. Với module đã chuyển, thiếu bản ghi cấp quyền nghĩa là không có quyền; không tự suy ngược về tên vai trò để cho qua.
3. Quyền hiệu lực là hợp các quyền của các vai trò còn hợp lệ mà tài khoản đang có trong database. Chưa có cơ chế quyền phủ định. Xóa quyền của một vai trò không làm mất quyền nếu vai trò khác vẫn cấp quyền đó.
4. Request nghiệp vụ phải qua quyền thao tác và điều kiện tài nguyên/nghiệp vụ tương ứng. Quyền mới không bỏ kiểm tra hồ sơ chính chủ, phòng ban, người duyệt, thành viên dự án, trạng thái hay phiên bản dữ liệu.
5. Với CRUD của đợt đầu, cấp Thêm/Sửa/Xóa phải kèm Xem. Backend từ chối ma trận không hợp lệ; giao diện hướng dẫn rõ khi chọn/bỏ Xem.
6. Quyền chỉ được cấu hình cho module và thao tác đã có backend thực thi. Danh mục này được xác định trong mã nguồn, không cho admin tự bật đánh dấu “đã chuyển”.
7. API quản trị quyền chỉ dành cho tài khoản đang có vai trò ADMIN trong database. Quyền vào trang quản trị này độc lập với quyền Phòng ban để Admin có thể khôi phục cấu hình nếu tự bỏ quyền Phòng ban.
8. Không đọc/ghi quyền của service khác bằng JOIN xuyên database. Đợt đầu toàn bộ quyền mới nằm trong service Nhân sự.

Nếu database không truy cập được, yêu cầu kiểm quyền thất bại theo lỗi dịch vụ; không cấp quyền mặc định và không biến lỗi hạ tầng thành kết luận người dùng không có quyền.

## 3. Thiết kế dữ liệu tối thiểu

| Thành phần | Thiết kế đề xuất |
| --- | --- |
| Enum `HoatDong` | Giá trị số tường minh, ổn định: Xem, Them, Sua, Xoa, PhanCongTruongPhong, XemNhanSu. Các thao tác NhapExcel, XuatExcel, Duyet, Huy, Khoa, MoKhoa, DatLaiMatKhau được bổ sung khi chuyển module liên quan, không mở ô cấu hình trước. |
| Bảng `ChucNang` | Id, MaChucNang duy nhất, TenChucNang, ChucNangChaId, DuongDan, BieuTuong, ThuTu và thông tin cơ sở. Đợt đầu khởi tạo chức năng PHONG_BAN. Mã chức năng ổn định, không dùng tên hiển thị làm khóa quyền. |
| Bảng `VaiTro_Quyen` | VaiTroId, ChucNangId, HoatDong; khóa ghép/unique trên ba trường; FK trong database Nhân sự. Bản ghi là một quyền được cấp. |
| Cột `VaiTro.PhienBanKhoiTaoQuyen` | Số phiên bản khởi tạo quyền, mặc định 0. Đánh dấu đã cấp bộ quyền ban đầu, kể cả khi admin chủ động xóa hết quyền về sau. |
| `NhatKyHoatDong` hiện có | Dùng TaiKhoanId, DuLieuCu, DuLieuMoi, HanhDong, ThoiGian để ghi thay đổi ma trận quyền; không cần bảng nhật ký mới. |

Quyền mẫu được tạo sau khi bộ vai trò hiện tại đã được khởi tạo. Cấp bộ quyền lần đầu và cập nhật PhienBanKhoiTaoQuyen trong cùng transaction. Chạy seed lần hai không cấp lại quyền vừa bị Admin thu hồi. Khi chuyển module tiếp theo, tăng phiên bản khởi tạo và chỉ bổ sung quyền mặc định cho module mới.

Không sửa migration cũ. Tạo migration bổ sung bằng tài khoản migration hiện có; API thường tiếp tục không có quyền DDL. Kiểm tra trên cả database đang có dữ liệu và database mới.

## 4. Ma trận mặc định của Phòng ban

| Vai trò | Xem | Thêm | Sửa | Xóa | Phân công trưởng phòng | Xem nhân sự |
| --- | --- | --- | --- | --- | --- | --- |
| ADMIN | Có | Có | Có | Có | Có | Có, toàn bộ |
| DIRECTOR | Có | Có | Có | Có | Có | Có, toàn bộ |
| MANAGER | Có | Không | Không | Không | Không | Có, phòng được quản lý hợp lệ |
| USER | Không | Không | Không | Không | Không | Không |

Đây là cấu hình khởi tạo đề xuất, không lấy mọi chỗ lệch giữa FE và API cũ làm hành vi bắt buộc phải giữ.

Các giới hạn quan trọng:

- Xem thông tin phòng ban không tự đồng nghĩa xem hồ sơ nhân sự trong phòng. Endpoint danh sách nhân sự hiện trả cả thông tin cá nhân, nên cần XemNhanSu và kiểm phạm vi ở backend.
- Phạm vi danh sách nhân sự lấy từ quan hệ và vai trò nghiệp vụ đang có: quản trị toàn bộ; quản lý đúng phòng. Cấp XemNhanSu không tự biến người dùng thành quản lý. Chưa xây màn hình cấu hình phạm vi dữ liệu trong đợt đầu.
- Việc sửa TruongPhongId tác động cơ cấu và có thể ảnh hưởng xác định người duyệt nghỉ phép. Tạo mới có trưởng phòng, đổi trưởng phòng hoặc xóa phân công đều phải có PhanCongTruongPhong ngoài quyền Thêm/Sửa. Quyền Sửa chỉ sửa tên/mô tả không mặc nhiên cho đổi trưởng phòng.
- Kiểm tra trùng mã/tên, người được phân công hợp lệ, giới hạn một người quản lý một phòng và không xóa phòng còn nhân viên tiếp tục được giữ.

Hai thay đổi có chủ đích cần ghi vào tài liệu phát hành: USER bị chặn API quản trị Phòng ban thay vì chỉ bị ẩn menu; MANAGER không được đọc danh sách nhân sự ngoài phòng được quản lý. Danh mục tối thiểu vẫn có đường tra cứu riêng.

## 5. Hợp đồng API đợt đầu

| API | Người được gọi và nội dung |
| --- | --- |
| `GET /api/phan-quyen/cua-toi` | Đã đăng nhập; trả quyền hiệu lực đọc từ DB, thông tin menu đã chuyển và cờ được quản trị quyền. Không nhận TaiKhoanId tùy ý từ client. |
| `GET /api/phan-quyen/danh-muc` | ADMIN; trả chức năng đã chuyển, thao tác được hỗ trợ và danh sách vai trò hiện có. |
| `GET /api/phan-quyen/vai-tro/{id}` | ADMIN; trả ma trận quyền của vai trò và ETag của cấu hình hiện tại. |
| `PUT /api/phan-quyen/vai-tro/{id}` | ADMIN; thay thế quyền thuộc các chức năng đã chuyển, kiểm If-Match, kiểm dữ liệu, ghi quyền và nhật ký trong một transaction. |
| `GET /api/phong-ban/danh-muc` | Đã đăng nhập và còn hoạt động; chỉ Id, MaPhongBan, TenPhongBan phục vụ ô chọn, không hồ sơ nhân sự hay nội dung quản trị. Giữ phạm vi hẹp hơn nếu màn hình gọi có yêu cầu riêng. |
| `GET /api/phong-ban/ung-vien-truong-phong` | Có quyền Xem và PhanCongTruongPhong; trả thông tin tối thiểu để chọn người, không mở rộng API danh sách hồ sơ nhân viên. |
| `GET /api/phong-ban` và `GET /api/phong-ban/{id}` | Cần PhongBan.Xem. |
| `GET /api/phong-ban/{id}/nhan-vien` | Cần Xem và XemNhanSu; kiểm thêm phạm vi dữ liệu theo người gọi. |
| `POST /api/phong-ban` | Cần Xem và Them; kiểm thêm PhanCongTruongPhong nếu có gán trưởng phòng. |
| `PUT /api/phong-ban/{id}` | Cần Xem và Sua; kiểm thêm PhanCongTruongPhong nếu TruongPhongId thay đổi, bao gồm đổi về null. |
| `DELETE /api/phong-ban/{id}` | Cần Xem và Xoa; giữ kiểm tra phòng còn nhân viên. |

ETag được tính từ ma trận quyền đã chuẩn hóa. Việc đọc để so phiên bản và thay thế quyền phải được tuần tự hóa theo VaiTroId trong transaction SQL Server, tránh hai Admin cùng ghi đè. Thiếu If-Match trả 428; phiên bản cũ trả 412. Danh sách rỗng là yêu cầu thu hồi toàn bộ quyền của vai trò trên phần đã chuyển, không bị seed phục hồi ở lần chạy sau.

Mã HTTP: chưa đăng nhập 401; thiếu quyền 403; đối tượng hợp lệ về quyền nhưng không tồn tại 404; ràng buộc dữ liệu 409; input/quyền không hợp lệ 400. Tái sử dụng LoiNghiepVuException và middleware hiện có.

## 6. Danh sách công việc theo thứ tự

### Bước 0 — Chốt bộ đối chiếu

- Ghi nhận phiên bản code cùng các thay đổi chưa commit của đợt 6 hạng mục; không reset hoặc bỏ các thay đổi này.
- Chốt ma trận mặc định ở mục 4 và ghi rõ hai thay đổi có chủ đích.
- Lập bộ tài khoản thử riêng cho từng vai trò, hai phòng và các trường hợp nhiều vai trò.
- Ghi danh sách luồng phụ thuộc: ô chọn phòng tại Nhân viên/Thông báo; chọn trưởng phòng tại danh sách/chi tiết Phòng ban; tab nhân sự và tab thông báo.

Hoàn tất khi có các trường hợp mong đợi để so sánh trước/sau; không lấy kết quả build làm bằng chứng quyền đúng.

### Bước 1 — Bổ sung dữ liệu và dịch vụ kiểm quyền

- Thêm enum, danh mục chức năng, hai bảng và cột đánh dấu khởi tạo; cấu hình FK/index, migration và seed.
- Thêm IPhanQuyenService, PhanQuyenService và cơ chế YeuCauQuyen dùng chung.
- Tra quyền theo TaiKhoanId từ phiên đã xác thực; đọc trạng thái tài khoản, quan hệ vai trò và grant hiện tại từ DB.
- Đợt đầu không dùng cache quyền qua nhiều request. Có thể dùng kết quả chung trong cùng một request để tránh truy vấn lặp.
- API quản trị xác minh ADMIN hiện tại trong DB; không dựa vào chuỗi vai trò do frontend gửi.

Hoàn tất khi migration/seed chạy được cả mới và cũ; xóa quyền rồi chạy seed lại không làm quyền xuất hiện lại; tài khoản có nhiều vai trò nhận hợp quyền chính xác.

### Bước 2 — API quyền và các API hỗ trợ

- Tạo các API ở mục 5, ghi nhật ký và kiểm phiên bản khi sửa quyền.
- Bổ sung route `/api/phan-quyen/{**con}` ở Gateway; đường danh mục dưới `/api/phong-ban` dùng route hiện có.
- Thêm API danh mục phòng ban tối thiểu, API ứng viên trưởng phòng và kiểm phạm vi danh sách nhân sự.
- Chuyển các ô chọn phòng ban ở Nhân viên/Thông báo sang API danh mục mới trước khi siết GET quản trị.

Hoàn tất khi không có API hỗ trợ nào vô tình trả toàn bộ hồ sơ cá nhân hoặc cho phép cập nhật quyền của người khác ngoài ADMIN.

### Bước 3 — Thực thi quyền tại module Phòng ban

- Áp dụng quyền mới cho toàn bộ sáu endpoint chính và hai endpoint hỗ trợ theo hợp đồng.
- Thay điều kiện Roles cũ ở các action đã chuyển. Giữ Authorize xác thực; không để Roles cũ tiếp tục chặn người đã được cấp quyền mới.
- Các kiểm tra động liên quan TruongPhongId và phạm vi nhân sự đặt ở tầng xử lý có dữ liệu thực tế, tránh chỉ tin trường client gửi.
- Giữ transaction, kiểm dữ liệu và bản vá IDOR hiện tại của Nhân viên.

Hoàn tất khi được cấp quyền thì API làm đúng, thiếu quyền thì API chặn ngay cả khi gọi trực tiếp và quyền không lan sang dữ liệu nhạy cảm ngoài phạm vi.

### Bước 4 — Trạng thái quyền, menu và guard frontend

- Thêm model quyền, PhanQuyenService, store quyền và guard/directive dùng chung; theo quy ước tên tiếng Việt không dấu của repo.
- Tải quyền khi đăng nhập và khôi phục phiên; guard chờ tải xong trước khi quyết định. Gộp các yêu cầu tải trùng.
- Xóa state quyền khi đăng xuất, đổi tài khoản hoặc refresh thất bại. Không lưu toàn bộ quyền vào cookie user_info.
- Tải lại quyền khi điều hướng vào module đã chuyển, quay lại cửa sổ hoặc sau khi sửa quyền. Khi API trả 403, cập nhật quyền và hiển thị từ chối; không tự lặp lại thao tác ghi.
- Menu Phòng ban dùng dữ liệu/quyền mới, giao diện menu khác vẫn theo cơ chế cũ. Điều kiện môi trường bật/tắt chức năng vẫn có hiệu lực.
- Thay guard vai trò tại hai route Phòng ban bằng guard quyền. Guard cũ tiếp tục phục vụ module chưa chuyển.
- Điều chỉnh điểm vào hệ thống: chọn trang thực sự truy cập được, có trang thông báo không có chức năng phù hợp; không tạo vòng lặp chuyển hướng.

Hoàn tất khi F5 tại URL trực tiếp, đăng nhập/đăng xuất và chuyển tài khoản không làm lóe menu trái quyền hoặc giữ quyền của người dùng trước.

### Bước 5 — Màn Phòng ban và màn quản trị quyền

- Tách nút Thêm/Sửa/Xóa ở cả danh sách và màn chi tiết; không dùng isAdmin hoặc isTruongPhongOrAdmin để thay cho quyền thao tác đã chuyển.
- Chỉ tải ứng viên trưởng phòng khi được phép; trường trưởng phòng chỉ chỉnh được khi có PhanCongTruongPhong. Sửa thông tin khác giữ nguyên giá trị hiện tại nếu không có quyền đổi trưởng phòng.
- Tab nhân sự cần quyền riêng; tab gửi thông báo tiếp tục qua quyền nghiệp vụ Thông báo hiện có, không suy ra từ quyền Sửa Phòng ban.
- Thêm màn Phân quyền: chọn vai trò, hiển thị ma trận được hỗ trợ, lưu, báo xung đột cấu hình và nạp lại dữ liệu khi cần.
- Chỉ ADMIN vào được trang cấu hình; cập nhật store của chính người thao tác sau khi lưu.

Hoàn tất khi frontend và backend thống nhất từng thao tác; người chỉ có Xem không gọi thêm các API danh sách nhân viên đầy đủ một cách không cần thiết.

### Bước 6 — Kiểm thử, tài liệu và phát hành

- Chạy bộ kiểm thử tại mục 8, build frontend/backend và kiểm trên stack Docker hiện có bằng database phát triển riêng.
- Kiểm migration và seed khi khởi động lại stack; không thay tài khoản API thành tài khoản migration.
- Cập nhật OpenAPI, Postman, hướng dẫn sử dụng và báo cáo kết quả của tính năng mới.
- Chuẩn bị phiên bản backend/frontend tương thích cùng nhau và cấu hình quyền đã khởi tạo trước khi chuyển giao diện.

Hoàn tất khi có bằng chứng các ca quyền đúng/sai, quyền bị thu hồi, danh mục phụ thuộc và hồi quy nghiệp vụ đều đạt.

## 7. Bản đồ file triển khai

Đường dẫn backend tính từ `src/DichVu/NhanSu.Api`:

| Nhóm | File/vị trí |
| --- | --- |
| Dữ liệu sửa | `Mien/VaiTro.cs`, `DuLieu/ApplicationDbContext.cs`, `DuLieu/KhoiTaoDuLieu.cs`; thêm migration mới, cập nhật snapshot sinh tự động |
| Dữ liệu thêm | `Mien/ChucNang.cs`, `Mien/VaiTro_Quyen.cs`, `Mien/Enums/HeThong/HoatDong.cs`; danh mục chức năng/thao tác được hỗ trợ |
| Xử lý thêm | `UngDung/Interfaces/IPhanQuyenService.cs`, `UngDung/Services/PhanQuyenService.cs`, DTO/validator quyền, attribute/handler kiểm quyền và controller quyền |
| Phòng ban sửa | `Controllers/NhanSu/PhongBanController.cs`, `UngDung/Interfaces/IPhongBanService.cs`, `UngDung/Services/NhanSu/PhongBanService.cs`, DTO Phòng ban |
| Đăng ký/cổng vào | `Program.cs`; `../Gateway.Api/appsettings.json` |

Đường dẫn frontend tính từ `quanlynhanfe/src/app`:

| Nhóm | File/vị trí |
| --- | --- |
| Nền tảng thêm | `models/phan-quyen.model.ts`, `core/services/phan-quyen.service.ts`, `store/phan-quyen.store.ts`, `core/guards/phan-quyen.guard.ts`; directive nếu cần dùng lặp |
| Phiên/điều hướng sửa | `core/services/xac-thuc.service.ts`, `store/xac-thuc.store.ts`, `core/interceptors/error.interceptor.ts`, `app.routes.ts`, điểm chuyển trang ở màn đăng nhập nếu cần |
| Menu sửa | `pages/tong-quan/tong-quan.component.ts` và `.html` |
| Phòng ban sửa | Hai cặp TS/HTML trong `pages/phong-ban/` và `pages/chi-tiet-phong-ban/`; `core/services/phong-ban.service.ts` |
| Phụ thuộc sửa hẹp | Lời gọi danh mục và kiểu dữ liệu tương ứng trong `pages/nhan-vien/nhan-vien.component.ts`, `pages/quan-ly-thong-bao/quan-ly-thong-bao.component.ts` |
| Quản trị thêm | Component TS/HTML Phân quyền và trạng thái lỗi/quyền cần thiết |

Các thay đổi ở Nhân viên/Thông báo trong đợt đầu chỉ phục vụ lời gọi danh mục và tương thích dữ liệu; chưa chuyển quyền nghiệp vụ của hai module đó. Không dùng cơ hội này để đổi bố cục, đổi toàn bộ tên hàm hay dọn mã ngoài phạm vi.

## 8. Kế hoạch kiểm thử

| Nhóm ca | Điều kiện phải đạt |
| --- | --- |
| Chưa đăng nhập | API quản trị/danh mục/quyền cá nhân trả 401; route được bảo vệ |
| Quyền mặc định | Bốn vai trò đúng ma trận; nút và API khớp nhau |
| Quyền độc lập | Chỉ Xem không Thêm/Sửa/Xóa; cấp từng quyền làm thao tác tương ứng hoạt động; không để Roles cũ chặn ngược |
| Truy cập trực tiếp | Gõ URL, gọi API thủ công và giả thông tin user_info đều không vượt kiểm quyền backend |
| Nhiều vai trò | Hợp quyền, loại trùng; thu hồi một nguồn cấp nhưng nguồn còn lại vẫn được tính |
| Thu hồi quyền | Request mới sau khi lưu bị từ chối nếu không còn grant; request đã xử lý trước commit không bị coi là lỗi thu hồi |
| Phiên frontend | F5, refresh token, logout/login tài khoản khác, quay lại tab, lỗi tải quyền; không giữ quyền cũ hoặc lặp chuyển hướng |
| Cập nhật ma trận | Sai enum/chức năng chưa chuyển/thiếu Xem bị chặn; hai bản chỉnh cùng lúc phát hiện If-Match cũ; không ghi nửa chừng |
| Khởi tạo | Database mới và cũ đều nâng cấp được; seed chạy lại không hồi sinh quyền đã xóa; không đổi các vai trò của nhân viên |
| Danh mục phụ thuộc | Người không mở menu Phòng ban vẫn dùng được danh mục tối thiểu trong form hợp lệ; không trả hồ sơ đầy đủ |
| Trưởng phòng | Không có quyền phân công thì không đổi/clear được TruongPhongId; có quyền vẫn qua kiểm tra dữ liệu hiện tại |
| Nhân sự trong phòng | Thiếu XemNhanSu không xem tab/API; quản lý phòng A không đọc danh sách nhạy cảm phòng B; quản trị đúng phạm vi toàn bộ |
| Ràng buộc CRUD | Trùng mã/tên 409; không tồn tại 404 sau khi qua quyền; không xóa phòng còn nhân viên; sai quyền ưu tiên trả 403 |
| Nhật ký | Có người sửa, vai trò mục tiêu, quyền trước/sau và thời điểm; không ghi token/mật khẩu |
| Hồi quy | Giữ các ca IDOR hồ sơ mới vá, tự sửa hồ sơ, tạo/sửa nhân viên, nghỉ phép, gửi thông báo và quyền PM/TeamLead hiện có |

Kế thừa các script hiện có và bổ sung `Scripts/KiemTraPhanQuyen.ps1`. Bổ sung kiểm thử có ý nghĩa cho hợp quyền, seed không cấp lại, transaction/phiên bản cấu hình và phạm vi dữ liệu; kiểm giao diện bằng các luồng người dùng thực tế. Không chạy bộ tạo fixture trên dữ liệu đang dùng để bảo vệ/demo.

## 9. Triển khai và quay lui

Thứ tự trên môi trường thử: ghi nhận dữ liệu quyền trước thay đổi → migration/seed → backend Nhân sự/Gateway → frontend → kiểm thử chấp nhận. Ngừng dùng các màn chịu ảnh hưởng trong cửa sổ chuyển phiên bản; không để FE cũ phụ thuộc API danh sách quản trị đã siết quyền.

Các thay đổi schema là bổ sung. Nếu cần quay lui, triển khai lại cặp backend/frontend ở mốc trước đợt quyền, giữ các bảng/cột mới để đối soát; không drop dữ liệu hay chạy Down migration ngay. Khi triển khai lại bản mới, không seed mặc định đè cấu hình quyền đã lưu. Không thêm một đường API bỏ kiểm quyền chỉ để thuận tiện quay lui.

## 10. Các mốc bàn giao và mở rộng

| Mốc | Sản phẩm có thể kiểm tra độc lập |
| --- | --- |
| A | Schema, seed, dịch vụ quyền; chưa chuyển API nghiệp vụ |
| B | API quản trị/quyền cá nhân, danh mục hỗ trợ, nhật ký và kiểm xung đột |
| C | API Phòng ban thực thi đầy đủ quyền và phạm vi; có bộ thử HTTP |
| D | Frontend menu/guard/nút và trang cấu hình; các form phụ thuộc chạy được |
| E | Stack Docker, OpenAPI/Postman, kết quả hồi quy và hướng dẫn quay lui |

A–D là các mốc phát triển để review và thử trên môi trường riêng, không mặc nhiên là những lần phát hành từng phần vào hệ thống đang dùng.

Sau mốc E, mới lần lượt mở rộng: Chức vụ → Nhân viên/Tài khoản → Nghỉ phép → Dự án/công việc → Thông báo. Khi chạm nhiều service, lập riêng quyết định truyền quyền và thu hồi quyền; chưa mặc định chuyển sang JWT chứa toàn bộ quyền hay gọi Nhân sự cho mọi request.

Nếu cần nhóm người dùng độc lập, thêm nhóm, quan hệ tài khoản–nhóm và quyền của nhóm riêng. Không lưu nhóm tùy ý vào bảng VaiTro vì cập nhật nhân viên, đồng bộ tổ chức và seed hiện tại còn quản lý bảng này theo nghiệp vụ.

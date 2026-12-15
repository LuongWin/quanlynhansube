# Phương án Dự án → Giai đoạn → Task

Ngày 15/12/2026. Chỉ phân tích mã nguồn VPDT và dự án Nhân sự, chưa triển khai code, migration, DB, Docker hoặc giao diện. Chưa chạy kiểm thử trong đợt rà soát này.

Đề xuất ban đầu dưới đây đã được mở rộng theo yêu cầu lãnh đạo tạo dự án/chỉ định PM và phân quyền động. Kế hoạch hiện hành là [Kế hoạch ba tầng và phân quyền Dự án](KeHoachBaTangVaPhanQuyenDuAn.md). Trong kế hoạch mới, lãnh đạo có quyền và đúng phạm vi cũng được tạo đầu việc lớn; không còn mặc định chỉ PM. Phần bên dưới giữ để đối chiếu lần rà soát trước.

## 1. Mô hình đã thống nhất theo yêu cầu

- Tầng 1 là dự án, giữ quyền tạo và quản lý dự án hiện có.
- Tầng 2 là đầu việc lớn, gọi thống nhất là Giai đoạn trong dữ liệu và API. PM của đúng dự án được tạo, sửa và quản lý tầng này. Giữ ngoại lệ admin gốc theo yêu cầu bảo vệ tài khoản đã có.
- Tầng 3 là task thực hiện. Thành viên đang tham gia dự án được tạo task cho mình trong giai đoạn đã có. PM giao task cho thành viên khác. Quyền giao task và duyệt của TeamLead hiện có được giữ, không đồng nghĩa có quyền tạo giai đoạn.
- Nhân viên thấy dự án, chọn giai đoạn, rồi mới thấy nút Tạo task. Quyền xem chi tiết vẫn theo phạm vi dự án hiện có, không tự thêm phạm vi chỉ xem task cá nhân.
- Đây là ba loại đối tượng cố định, chưa cần cây task cha/con đệ quy hoặc thêm tầng Nhóm/Team như ảnh tham khảo.

## 2. Xác nhận trong VPDT

Mã nguồn có cấu trúc liên kết đáp ứng việc tổ chức dự án, giai đoạn và công việc.

| Tệp VPDT | Bằng chứng |
| --- | --- |
| Application.Infrastructure/Entities/QuanLyDuAn/DA_GiaiDoanEntity.cs | Giai đoạn có DuAnId, thứ tự, tên, ngày bắt đầu, thời hạn và trạng thái nghiệm thu |
| Application.Infrastructure/Services/Implementations/QuanLyDuAn/DA_DuAnService.KeHoach.cs | AddGiaiDoanAsync gọi LoadForEditAsync; kiểm thứ tự và hạn giai đoạn thuộc hạn dự án |
| Application.Infrastructure/Services/Implementations/QuanLyDuAn/DA_DuAnService.cs | LoadForEditAsync kiểm khả năng xem, quan hệ quản lý dự án và trạng thái có thể sửa |
| Application.Infrastructure/Entities/QuanLyCongViec/CV_CongViecEntity.cs | Công việc lưu DuAnId và GiaiDoanId, ngoài ra còn tùy chọn HangMucId |
| Application.Infrastructure/Services/Implementations/QuanLyCongViec/CV_CongViecService.Sources.cs | ValidateAndBuildSourceAsync kiểm dự án nhìn thấy được, đang thực hiện và giai đoạn thuộc đúng dự án |
| Application.Infrastructure/Models/Request/QuanLyCongViec/CV_Requests.cs | Tìm kiếm công việc có bộ lọc DuAnId, GiaiDoanId |

Cần phân biệt hai cơ chế cùng tồn tại trong VPDT. Cấu trúc dự án/giai đoạn là cơ chế phù hợp với ảnh người dùng. Cap và CongViecChaId trong CV_CongViec lại mô tả Cục → phòng → nhân viên, là một trục khác. Không dùng Cap để thay ba đối tượng Dự án → Giai đoạn → Task.

VPDT hiện linh hoạt hơn yêu cầu mới. GiaiDoanId của công việc có thể trống; quyền sửa dự án bao gồm quản trị, người tạo, Trưởng ban và Phó ban, kèm mã quyền ở controller. Vì vậy không kết luận VPDT đã bắt buộc mọi task qua giai đoạn hoặc chỉ duy nhất PM được tạo giai đoạn. Các ràng buộc đó phải được xác định riêng cho Nhân sự.

## 3. Phần đang có trong Nhân sự có thể dùng lại

- DuAn, ThanhVienDuAn, vai trò PM/TeamLead/Member đã có trong DB của DuAn.Api.
- GiaoViec hiện là task thực hiện, có người giao, người nhận, ngày hạn, báo cáo nén, điểm và nhận xét.
- Thành viên chỉ được tự giao cho mình, quản lý được giao người khác. Người nhận phải là thành viên đang tham gia và được xác nhận hồ sơ qua API Nhân sự.
- Quy trình đang có là ChuaNhan → DangLam → DanhGia → DaDong. Báo cáo là điều kiện gửi đánh giá, người quản lý khác người thực hiện mới được đóng.
- Có rowversion, kiểm If-Match khi được gửi, Idempotency-Key, lịch sử và outbox/RabbitMQ. Không cần thay quy trình đóng task bằng cơ chế cập nhật 100% của VPDT.

Điểm cần chú ý là CoQuyenQuanLy hiện bao gồm ADMIN/DIRECTOR, người tạo và PM/TeamLead. ChuyenDuAn còn trả CurrentUserRole = PM cho tất cả người thỏa điều kiện này. Không dùng hàm hoặc chuỗi đó để cấp quyền tạo giai đoạn mới theo yêu cầu chỉ PM.

## 4. Thay đổi dữ liệu tối thiểu

Thêm bảng GiaiDoanDuAn với Id, DuAnId, TenGiaiDoan, MoTa, ThuTu, NgayBatDau, NgayHanChot, TrangThai, NguoiTaoId, NgayTao, NgayCapNhat và PhienBan. Chưa bổ sung thành viên riêng của giai đoạn, hợp đồng hoặc vòng đời nghiệm thu tài chính.

Thêm GiaiDoanId nullable vào GiaoViec. Giữ nguyên Id, DuAnId, báo cáo, đánh giá và người giao/nhận của toàn bộ task cũ. Thêm chỉ mục phục vụ lọc theo dự án/giai đoạn. Ràng buộc khóa ngoại phải bảo đảm giai đoạn và task cùng dự án, có thể dùng khóa ngoại ghép (DuAnId, GiaiDoanId). Không cascade xóa task.

Task cũ chưa có giai đoạn được trả trong nhóm Chưa phân giai đoạn/Backlog. Nhóm này không phải một giai đoạn do nhân viên tự tạo. PM có thao tác chuyển task cũ vào giai đoạn cùng dự án, giữ nguyên nội dung và trạng thái. Nếu cần bắt buộc mọi dữ liệu đều đủ ba tầng, phải có bước phân loại trước khi chuyển sang chế độ chặt.

## 5. Quy tắc cần bổ sung

1. Kiểm PM từ ThanhVienDuAn còn hiệu lực của đúng DuAnId, không suy ra từ chức vụ trưởng phòng hoặc quyền quản lý chung. Admin gốc giữ ngoại lệ đã thống nhất. Client Nhân sự hiện chưa trả thông tin admin gốc, nên cần bổ sung cách xác minh đáng tin cậy nếu muốn phân biệt root với ADMIN thường; không nhận cờ root từ request và không mở DB liên service.
2. Task mới phải có giai đoạn trong chế độ ba cấp. Kiểm cả quyền tham gia dự án, giai đoạn thuộc dự án và trạng thái dự án/giai đoạn cho phép thêm task.
3. Nhân viên tự tạo task cho mình, PM giao cho thành viên. Giữ quyền giao và duyệt hiện tại của TeamLead nếu không có yêu cầu thay đổi riêng.
4. Khoảng ngày của task nằm trong giai đoạn, giai đoạn nằm trong dự án. Nếu rút hạn cha mà task hiện hữu không còn hợp lệ, từ chối và yêu cầu điều chỉnh trước. Không áp ngày mới làm task cũ không thể nhận/nộp/duyệt.
5. Không xóa giai đoạn còn task. Không cho nhân viên đổi giai đoạn bằng API chuyển task. Chuyển phải cùng dự án, kiểm thời hạn và phiên bản hiện tại.
6. Tiến độ lấy số task DaDong chia tổng task trong phạm vi, chưa có task thì 0%. Task chờ đánh giá chưa tính hoàn thành. Tính ở DB trước phân trang; thống kê FE hiện chỉ lấy tối đa 100 task nên không dùng làm nguồn tổng số cho dữ liệu lớn. Tiến độ dự án tính theo tổng task, không lấy trung bình đơn giản phần trăm giai đoạn.
7. Trả cờ CoTheTaoGiaiDoan, CoTheTaoTask, CoTheGiaoTask, CoTheDuyetTask theo người gọi và trạng thái. BE kiểm tra lại ở từng lệnh ghi. Có thể giữ CurrentUserRole cho FE cũ trong giai đoạn chuyển tiếp.
8. Kiểm xung đột giữa thêm task và đóng/xóa giai đoạn trong cùng transaction hoặc cơ chế khóa phù hợp. Rowversion đơn thuần trên giai đoạn không tự bảo vệ nếu thêm task không cập nhật/khóa giai đoạn.

## 6. Vị trí ảnh hưởng

Tất cả đường dẫn dưới đây tính từ thư mục quanlynhansube, trừ các dòng FE ghi rõ.

| Vị trí | Thay đổi dự kiến |
| --- | --- |
| src/DichVu/DuAn.Api/Mien/ThucTheDuAn.cs | Entity giai đoạn, enum trạng thái, liên kết task |
| src/DichVu/DuAn.Api/DuLieu/DuLieuDichVu.cs và Migrations | Bảng, khóa ngoại, chỉ mục, migration bổ sung |
| src/DichVu/DuAn.Api/UngDung/DTOs/YeuCauDuAn.cs | Request giai đoạn, liên kết và lọc task, cờ thao tác |
| src/DichVu/DuAn.Api/UngDung/Interfaces/IDuAnService.cs và Repositories/IDuAnRepository.cs | Hợp đồng CRUD giai đoạn, thống kê, chuyển/lọc task |
| src/DichVu/DuAn.Api/HaTang/Repositories/DuAnRepository.cs | Truy vấn cùng dự án, tổng hợp trước phân trang, kiểm task phụ thuộc |
| src/DichVu/DuAn.Api/UngDung/Services | Service giai đoạn mới, sửa TaoGiaoViecAsync, lọc danh sách và kiểm trạng thái giai đoạn khi xử lý task |
| src/DichVu/DuAn.Api/Controllers | API giai đoạn và chuyển task; giữ các API nhận việc/nộp/duyệt hiện tại |
| src/DichVu/NhanSu.Api và hợp đồng nội bộ | Chỉ khi bổ sung xác minh admin gốc cho thao tác mới; không triển khai đồng bộ toàn bộ ma trận quyền |
| Scripts/KiemTraDuAn.ps1 và kiểm thử liên quan | Hồi quy cũ cùng các ca quyền, migration và đồng thời mới |
| TaiLieu-Doc/OpenAPI/duan.json và Postman | Hợp đồng API cho người làm FE |
| FE src/app/pages/du-an/chi-tiet-du-an | Màn danh sách giai đoạn, điều hướng vào giai đoạn, quyền nút và thống kê |
| FE src/app/pages/giao-viec và services/giao-viec.service.ts | Truyền GiaiDoanId, lọc danh sách và gửi task vào đúng giai đoạn |

FE chỉ được đọc trong lần phân tích này. Khi triển khai có thể làm BE/DB và bàn giao API để người dùng tự xử lý FE như đã yêu cầu trước đó.

Thông báo task hiện có có thể giữ nguyên sự kiện, người nhận và đường dẫn dự án. Nếu thêm hành động TaoGiaiDoan/SuaGiaiDoan vào DuAnThayDoiEvent thì phải sửa consumer ThongBao.Api trước hoặc cùng đợt. Consumer hiện ném lỗi với hành động lạ. Không phát hành động mới mà bỏ qua chỗ này. Giai đoạn đầu có thể chỉ ghi lịch sử và chưa phát thông báo giai đoạn riêng.

Không cần dựng service thứ năm, database thứ năm hoặc đồng bộ ma trận phân quyền qua RabbitMQ cho riêng cấu trúc ba cấp. Vai trò PM/thành viên và dữ liệu giai đoạn/task đều do DuAn.Api quản lý. Xác minh admin gốc là vấn đề riêng cần xử lý qua hợp đồng tin cậy hiện có/mở rộng nhỏ.

## 7. Thứ tự triển khai ít ảnh hưởng

1. Thêm dữ liệu, migration bổ sung và API giai đoạn. GiaiDoanId còn nullable, các API task cũ tiếp tục hoạt động. Xác minh root và quyền PM chính xác, thêm cờ thao tác.
2. Thêm task theo giai đoạn, bộ lọc, thống kê và chuyển task cũ. Kiểm thử ở DB riêng, chưa bật bắt buộc cho FE cũ.
3. Bàn giao hợp đồng để FE hiển thị ba màn và chỉ tạo task trong giai đoạn. Đối chiếu thông báo vẫn mở được task/dự án.
4. Khi FE tương thích, bật yêu cầu giai đoạn cho task mới ở BE. Giữ task cũ Backlog đọc và xử lý được, hoặc PM phân loại xong rồi chuyển toàn bộ sang chế độ ba cấp.

Không thể vừa giữ nguyên request tạo task không có GiaiDoanId của FE cũ, vừa lập tức bắt buộc task mới phải vào giai đoạn. Phải có bước chuyển tiếp hoặc phát hành BE/FE cùng lúc.

## 8. Kiểm thử bắt buộc trước áp dụng

- Migration trên bản sao dữ liệu hiện hữu: giữ số lượng/ID/nội dung task, báo cáo, đánh giá, thành viên, lịch sử; task chưa có giai đoạn vẫn thao tác theo luồng cũ.
- PM A tạo giai đoạn A thành công, không tạo vào B nếu không là PM B. Member, Viewer và TeamLead không được tạo giai đoạn. Kiểm root có quyền, ADMIN thường không bị nhận nhầm root.
- Thành viên tạo task cho mình trong giai đoạn hợp lệ; giả người nhận khác, giai đoạn dự án khác, giai đoạn đã đóng/xóa và dự án tạm dừng đều bị chặn đúng trường hợp.
- PM giao việc, nhân viên nhận việc/nộp báo cáo, quản lý khác duyệt/chấm điểm, từ chối và tự duyệt vẫn đúng quy trình hiện tại.
- Ngày không hợp lệ, rút hạn cha, xóa giai đoạn có task, chuyển task trái quyền và chuyển qua dự án khác đều bị chặn.
- Tạo trùng, phiên bản cũ và thêm task đồng thời với đóng/xóa giai đoạn có kết quả nhất quán, không task mồ côi.
- Thống kê đúng khi trên 100 task, nhiều trang, giai đoạn rỗng và task chờ đánh giá; không làm tròn thành 100% khi vẫn còn task chưa đóng.
- Thông báo task cũ, retry/outbox và đường dẫn mở từ thông báo vẫn hoạt động. Nếu thêm hành động sự kiện mới, consumer phải có ca kiểm thử tương ứng.

Đánh giá phạm vi: thay đổi có mức ảnh hưởng trung bình, tập trung ở DuAn.Api, DB Dự án và màn công việc FE. Có thể phát triển tăng dần, giữ phần lớn luồng task hiện có; không cần viết lại bốn service. Đây là đánh giá qua đọc code, chưa phải kết quả kiểm thử một bản triển khai.

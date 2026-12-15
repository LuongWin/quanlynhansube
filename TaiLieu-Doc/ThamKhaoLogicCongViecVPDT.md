# Đối chiếu logic công việc VPDT và dự án Nhân sự

Ngày 15/12/2026. Phạm vi chỉ đọc mã nguồn để tham khảo, chưa thay đổi code, database hoặc container của hai hệ thống. Chưa chạy lại các bộ kiểm thử VPDT.

Sau khi người dùng làm rõ bằng ảnh, mô hình cần áp dụng là Dự án → Giai đoạn/đầu việc lớn → Task, khác trục Cục → phòng → nhân viên trong phần phân tích CV_CongViec bên dưới. Xem [Phương án ba cấp dự án](PhuongAnBaCapDuAn.md) để lấy phương án hiện hành, phạm vi sửa, cách giữ dữ liệu cũ và các bước chuyển tiếp BE/FE.

Nguồn VPDT tại C:/Users/Dell/Desktop/TECA PRO/Văn phòng điện tử/VPDT. Đã đối chiếu controller, service, validation, phạm vi đọc, ánh xạ quyền thao tác, liên kết nguồn, giao dịch tổng hợp tiến độ và các ca kiểm thử trong source.

## 1. Phân biệt các nhóm mã

API api/cong-viec đi vào CV_CongViecController và CV_CongViecService. Đây là nhóm mã chính được dùng để rút ra kết luận trong tài liệu này.

Ngoài ra còn có KHNB_NhiemVu cùng các helper TaskWorkflowRules, TaskReadScope, TaskManagementScope và TaskProcessingAssignments. Mã trạng thái và quy tắc của nhóm này khác CV_CongViec. Không lấy quy tắc của helper TaskWorkflowRules rồi áp mặc định cho API CV_CongViec.

Trong phần đã rà soát, có công việc cá nhân độc lập qua POST api/cong-viec/ca-nhan. Chưa tìm thấy một loại dự án cá nhân độc lập tương ứng trong nhóm DA_DuAn. Cần dùng đúng thuật ngữ khi chọn quy tắc áp dụng.

## 2. Luồng tạo và phân công trong CV_CongViec

CV_CongViecEntity có ba cấp, liên kết qua CongViecChaId.

| Cấp | Ý nghĩa |
| --- | --- |
| 1 | Nhiệm vụ cấp Cục giao phòng |
| 2 | Đầu việc của phòng, có thể giao người cụ thể hoặc mở cho phòng |
| 3 | Công việc cá nhân, độc lập hoặc thuộc một đầu việc cấp trên |

CreateCoreAsync xác định cấp và đích thực hiện ở server. Endpoint đầu việc yêu cầu quyền GiaoPhong. Tạo trong chế độ cá nhân yêu cầu CaNhanTao, có hồ sơ cán bộ, thuộc phòng của người tạo và chỉ được giao chính mình.

Người có GiaoNhanVien trong phạm vi phù hợp có thể tạo việc giao người khác. Cán bộ được chọn phải hoạt động và thuộc phòng nhận việc. Công việc con cùng phòng với cha, không phát sinh con dưới cấp cá nhân, không vượt hạn cha, không được thêm dưới cha hoàn thành hoặc quá hạn.

MoChoPhong ở cấp phòng cho phép nhân viên trong phòng thấy đầu việc và tự tạo phần việc bên dưới khi có quyền cá nhân tương ứng. Đây là cơ chế lựa chọn phần việc của một đầu việc mở.

GiaoViecAsync là thao tác phân công lại công việc đang có. Nó kiểm tra khả năng xem, quyền giao tương ứng với cấp, trạng thái, người thực hiện và hạn. Khi đã có việc con, không đổi phòng tùy ý hoặc rút hạn cha xuống dưới hạn của việc con.

## 3. Vai trò và phạm vi

Quyền giao người khác gắn với mã quyền và phạm vi được cấp. Không thể chỉ suy ra từ nhãn trưởng phòng.

CV_CongViecService.Authorization tách người quản lý công việc, người tạo, người giao, người thực hiện, người duyệt, người phối hợp và người theo dõi. Xem được bản ghi không tự đồng nghĩa được sửa, xóa, đổi phân công hoặc duyệt.

CongViecReadScope dùng chung cho API và chọn người nhận thông báo. Nhân viên có thể thấy việc được giao, việc mình tham gia và đầu việc mở trong phòng. Quyền cá nhân không tự mở toàn bộ nhiệm vụ cấp Cục hoặc việc riêng của đồng nghiệp.

MapDetailResponse chỉ trả ID và tên công việc cha nếu có quyền xem cha. Nhận việc con không tự làm lộ nội dung cấp trên.

Backend trả cờ hành động như CoTheSua, CoTheXoa, CoTheGiaoViec, CoTheChiaViecCon và CoTheCapNhatTienDo. Đây là cách giảm việc giao diện phải tự suy luận từ nhiều vai trò. API ghi vẫn kiểm tra lại.

## 4. Tiến độ, hoàn thành và lịch sử

Luồng CapNhatTienDoAsync hiện tại nhận phần trăm từ 0 đến 100. Dưới 100 là đang làm, trừ trường hợp ban đầu vẫn chờ làm. Đạt 100 chuyển thẳng HoanThanh. CreateCoreAsync và GiaoViecAsync hiện gán TuDuyet bằng true.

Dù vẫn có trạng thái ChoDuyet và API DuyetAsync, không nên mô tả nhánh cập nhật 100% hiện tại thành quy trình luôn chờ quản lý duyệt. Tests/CongViecStageOneChecks cũng ghi kỳ vọng tự hoàn thành ở 100%.

Việc có con không cho nhập đè tiến độ. Tỷ lệ cha bằng số con hoàn thành chia tổng số con. Khi mọi con hoàn thành, cha tự hoàn thành, trừ trường hợp cha đang TuChoi được giữ để xử lý rõ ràng. Khi yêu cầu làm lại một việc con, thay đổi được tổng hợp ngược qua chuỗi cha.

SaveAndRecalculateParentChainAsync lưu thao tác và cập nhật các cấp cha trong một transaction. Thông báo được gọi sau khi commit. Lỗi thông báo được ghi nhận, không làm hỏng dữ liệu đã lưu. Đây là cách xử lý khác với outbox RabbitMQ đang có trong Nhân sự.

Chỉ xóa việc đang chờ làm, chưa có con và chưa có log xử lý thực tế. Không chỉ kiểm một trường trạng thái.

## 5. Liên kết dự án và nguồn công việc

Công việc có thể bắt nguồn từ công việc ngoài, tài liệu, dự án, giai đoạn/hạng mục hoặc hợp đồng, kèm biên bản họp phù hợp. Bộ chọn nguồn và kiểm nguồn dùng phạm vi xem thật của phân hệ nguồn.

Việc con kế thừa nguồn cha. Khi có cha hoặc đã có con, thay đổi nguồn bị giới hạn để không đứt liên kết nghiệp vụ.

DA_DuAn quản lý vòng đời riêng, giai đoạn, hạng mục và Ban quản lý dự án. Quản lý dự án gồm quản trị, người tạo, Trưởng ban/Phó ban. Ban có tối đa một Trưởng ban và từ khi trình duyệt phải luôn giữ được Trưởng ban. Các trạng thái trình, duyệt, thực hiện, tạm dừng, bàn giao và quyết toán có điều kiện riêng.

Chức vụ trưởng phòng và vai trò lãnh đạo một dự án cần được nhận diện theo quan hệ tương ứng.

## 6. Đối chiếu với Nhân sự

| Nội dung | VPDT | Nhân sự hiện tại |
| --- | --- | --- |
| Task cá nhân | Có thể độc lập hoặc là việc con | Tự giao cho mình trong dự án đang tham gia |
| Phân cấp công việc | Ba cấp, có cha và con | GiaoViec gắn vào dự án, chưa có cây cha–con tương ứng |
| Quản lý | Mã quyền, phạm vi, quan hệ công việc | ADMIN/DIRECTOR, người tạo dự án, PM/TeamLead theo code hiện có |
| Hoàn thành | Nhánh cập nhật tiến độ hiện tự hoàn thành ở 100% | Nhận việc, nộp báo cáo, quản lý khác đánh giá và đóng |
| Tiến độ cấp cha | Tự tính từ số việc con hoàn thành | Chưa có cơ chế cha–con tương ứng |
| Thông báo | Gọi sau commit, bắt lỗi riêng | Sự kiện qua outbox và RabbitMQ |
| Đồng thời | Cần đánh giá riêng theo repository/transaction | Có kiểm phiên bản, If-Match và khóa yêu cầu chống tạo trùng ở luồng hiện có |

## 7. Phần phù hợp để tham khảo

Có thể dùng cách tổ chức của VPDT để mô tả rõ bốn câu hỏi trong service Dự án hiện tại.

1. Người gọi có quyền thao tác nào.
2. Người gọi có quan hệ gì với dự án/công việc.
3. Người nhận có thuộc tập người được phép giao việc hay không.
4. Trạng thái và dữ liệu hiện tại cho phép thực hiện thao tác hay chưa.

Việc gom các quy tắc đang có thành hàm riêng và trả cờ hành động cho giao diện là hướng có phạm vi ảnh hưởng tương đối hẹp nếu giữ nguyên kết quả nghiệp vụ.

Cây việc cha–con, đầu việc mở cho phòng và việc cá nhân ngoài dự án là chức năng bổ sung. Các phần này cần thay đổi mô hình dữ liệu, quyền đọc, API, thông báo và kiểm thử. Không thể chỉ sao chép validation để có ngay đầy đủ tính năng.

Quy trình nộp báo cáo, quản lý khác duyệt và đóng có chấm điểm của Nhân sự đang có giá trị riêng. Chưa có yêu cầu thay nó bằng cơ chế tự hoàn thành 100% của VPDT.

Các đoạn SQL JOIN trong VPDT đang dựa trên database của chính hệ thống đó. Khi tham khảo cho bốn service Nhân sự, phải giữ quyền sở hữu dữ liệu của từng service và các API nội bộ hiện có.

## 8. Điểm vào mã nguồn để đọc lại

Trong VPDT, ưu tiên các tệp sau.

- Application.API/Controllers/QuanLyCongViec/CV_CongViecController.cs
- Application.Infrastructure/Services/Implementations/QuanLyCongViec/CV_CongViecService.cs
- Application.Infrastructure/Services/Implementations/QuanLyCongViec/CV_CongViecService.Validation.cs
- Application.Infrastructure/Services/Implementations/QuanLyCongViec/CV_CongViecService.Authorization.cs
- Application.Infrastructure/Services/Implementations/QuanLyCongViec/CV_CongViecService.Mapping.cs
- Application.Infrastructure/Utilities/CongViecReadScope.cs
- Application.Infrastructure/Services/Implementations/QuanLyCongViec/CV_CongViecService.Sources.cs
- Application.Infrastructure/Services/Implementations/QuanLyDuAn/DA_DuAnService.cs
- Application.Infrastructure/Utilities/ProjectWorkflowRules.cs
- tests/CongViecStageOneChecks/Program.cs
- tests/ProjectWorkflowChecks/Program.cs

Trong Nhân sự, đối chiếu với src/DichVu/DuAn.Api/UngDung/Services/DuAnService.cs, CongViecService.cs và Scripts/KiemTraDuAn.ps1.

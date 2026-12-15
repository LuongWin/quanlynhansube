# Quản Lý Nhân Sự (HRM)

Ngôn ngữ miền thống nhất cho hệ thống Quản lý nhân sự gồm các phân hệ Nhân sự, Nghỉ phép, Dự án và Thông báo.

## Tổ chức & Phân quyền

**Admin gốc**:
Tài khoản quản trị tối cao duy nhất của hệ thống, luôn có đầy đủ quyền truy cập và cấu hình quyền mà không thể bị khóa, xóa hay thu hồi quyền.
_Avoid_: Super admin, admin thường, root user

**Vai trò hệ thống**:
Nhóm quyền cấp tổ chức được gán cho tài khoản để quyết định quyền hạn trên các phân hệ chung và phạm vi quản trị (`ADMIN`, `DIRECTOR`, `MANAGER`, `USER`).
_Avoid_: Nhóm quyền, vai trò dự án

**Phòng ban chủ trì**:
Phòng ban chịu trách nhiệm chính đối với một **Dự án**; có thể để trống đối với **Dự án cấp công ty** thuộc phạm vi toàn đơn vị.
_Avoid_: Phòng ban người tạo, phòng ban thành viên

**Trưởng phòng**:
Nhân viên đang được phân công phụ trách trực tiếp một phòng ban cụ thể, chỉ có phạm vi quản lý trên các **Dự án** thuộc phòng ban đó và tự động mất phạm vi này khi thôi phụ trách phòng.
_Avoid_: Quản lý chung, bất kỳ tài khoản nào có vai trò MANAGER

## Dự án & Công việc

**Dự án**:
Đơn vị công việc cấp cao nhất thuộc một **Phòng ban chủ trì** hoặc **Dự án cấp công ty**, chứa các **Giai đoạn** và danh sách thành viên tham gia.
_Avoid_: Hạng mục, chiến dịch

**Dự án cấp công ty**:
Một **Dự án** không gắn **Phòng ban chủ trì** cụ thể, do cấp lãnh đạo toàn đơn vị khởi tạo và chỉ chịu quản lý ở phạm vi toàn đơn vị cùng **PM** của dự án.
_Avoid_: Dự án công khai, dự án chung

**Dự án công khai**:
Một **Dự án** cho phép nhân viên ngoài danh sách thành viên truy cập với tư cách **Viewer**.
_Avoid_: Dự án cấp công ty, dự án toàn bộ

**Vai trò dự án**:
Vai trò nội bộ của một thành viên trong đúng một **Dự án** cụ thể (`PM`, `TeamLead`, `Member`, `QA`, `BA`), độc lập với **Vai trò hệ thống**.
_Avoid_: Chức vụ, vai trò hệ thống

**PM**:
Thành viên có **Vai trò dự án** quản lý trực tiếp một **Dự án** cụ thể, độc lập với người khởi tạo dự án; mỗi **Dự án** luôn phải duy trì ít nhất một **PM** đang hoạt động.
_Avoid_: Người tạo dự án, chủ dự án

**Viewer**:
Nhân viên không phải thành viên của một **Dự án công khai**, chỉ được xem thông tin chung, danh sách **Giai đoạn** và tiến độ **Công việc dự án**, không được xem nội dung báo cáo kết quả hay điểm đánh giá chi tiết.
_Avoid_: Khách, người theo dõi

**Giai đoạn**:
Tầng phân rã trung gian trực tiếp dưới một **Dự án** dùng để gom nhóm và theo dõi tiến độ các **Công việc dự án**; nhiều **Giai đoạn** có thể mở song song, có thứ tự hiển thị duy nhất, chỉ được đóng khi toàn bộ công việc bên trong đã đóng và chỉ được xóa mềm khi rỗng.
_Avoid_: Đầu việc lớn, epic, work package, sprint

**Công việc dự án**:
Đơn vị thực thi thuộc mô hình ba tầng chặt, luôn gắn đồng thời vào đúng một **Dự án** và một **Giai đoạn** đang mở của dự án đó.
_Avoid_: Task backlog, việc tự do trong dự án

**Công việc ngoài dự án**:
Đơn vị thực thi độc lập không gắn vào bất kỳ **Dự án** hay **Giai đoạn** nào, gồm **Công việc cá nhân tự tạo** (do nhân viên tự khởi tạo cho chính mình và tự hoàn tất) và **Công việc giao ngoài dự án** (do lãnh đạo hoặc **Trưởng phòng** giao trong phạm vi quản lý và bắt buộc người quản lý khác duyệt đóng).
_Avoid_: Task mồ côi, backlog dự án

**Tự hoàn tất**:
Quyền kết thúc trực tiếp không qua bước chấm điểm duyệt đóng, chỉ áp dụng duy nhất cho **Công việc ngoài dự án** do chính người thực hiện tự khởi tạo; mọi **Công việc dự án** và mọi công việc do cấp trên giao vẫn bắt buộc người quản lý khác nghiệm thu.
_Avoid_: Tự duyệt dự án, bỏ qua đánh giá

**Quản lý & Giao việc**:
Không gian làm việc dành cho cấp trên theo phạm vi quản lý để theo dõi, giao việc cho cấp dưới, trả việc, chuyển **Giai đoạn** và duyệt đóng công việc.
_Avoid_: Màn hình tất cả công việc

**Công việc cá nhân**:
Không gian làm việc dành cho từng nhân viên để xem các công việc của chính mình (không thấy việc riêng của đồng nghiệp), tự tạo việc cho bản thân, nhận việc và nộp báo cáo.
_Avoid_: Việc phòng ban

# Đối chiếu luồng quản lý công việc mẫu

Ngày 16/12/2026. Nguồn là trang đang đăng nhập do người dùng chỉ định tại https://qlcv-cndn.com/web-user/project-hierarchy. Đã mở trực tiếp các màn qua trình duyệt. Chỉ xem dữ liệu, mở/đóng form và điều hướng. Không tạo nhiệm vụ, lưu thay đổi, gửi thông báo hoặc sửa quyền trên hệ thống mẫu.

Tài liệu ghi lại cấu trúc tương tác. Không sao chép dữ liệu nhiệm vụ, thông tin liên hệ hoặc danh sách thành viên thật sang phương án HRM.

## 1. Luồng đã đi trực tiếp

1. Tổng quan phân cấp Nhóm, Team và các thẻ Dự án.
2. Chọn một dự án để mở tổng quan Giai đoạn và Backlog.
3. Chọn một giai đoạn để xem danh sách nhiệm vụ trong giai đoạn đó.
4. Mở một nhiệm vụ để xem khung chi tiết và lịch sử hoạt động.
5. Mở form tạo nhiệm vụ để xem các trường bối cảnh, người thực hiện và người duyệt, sau đó đóng form mà không nhập/lưu dữ liệu.
6. Xem thanh bên mở rộng và quay lại Tổng quan phân cấp ban đầu.

Lối Cài đặt và Admin IT không mở màn quản trị mới trong lần thao tác. Chưa xem được ma trận quyền hoặc kiểm tra bằng các tài khoản khác trên hệ thống mẫu. Vì vậy chưa kết luận cách thực thi phân quyền backend hoặc cách quyền được kế thừa giữa Nhóm, Team và Dự án.

## 2. Điểm tạo nên luồng dễ theo dõi

| Vùng | Cách tổ chức đã quan sát |
|---|---|
| Tổng quan | Nhóm chứa Team, Team chứa các thẻ dự án, có trạng thái riêng tư và số lượng tổng hợp |
| Dự án | Có tiến độ dự án, thẻ từng giai đoạn và đường vào Backlog |
| Giai đoạn | Có danh sách chọn nhanh giai đoạn, thời hạn, mục tiêu, tiến độ và nhiệm vụ trong đúng bối cảnh |
| Danh sách nhiệm vụ | Có bộ lọc, góc nhìn tất cả/của tôi và chuyển Danh sách/Kanban |
| Chi tiết nhiệm vụ | Mở trong khung có thể mở rộng, giữ bối cảnh phía sau, gom mô tả, người thực hiện, người tạo, người duyệt, thời hạn và lịch sử |
| Tạo nhiệm vụ | Bối cảnh Nhóm/Team/Dự án/Giai đoạn nhận sẵn từ vị trí đang làm việc, người dùng không phải tự tìm lại toàn bộ |
| Điều hướng | Đường dẫn phân cấp luôn cho biết đang đứng ở đâu và có lối quay về cấp trên |

Trục làm việc chính của mẫu là Nhóm → Team → Dự án → Giai đoạn → Nhiệm vụ. Đường vào Task của tôi phục vụ truy cập nhanh việc cá nhân, không thay cho bối cảnh dự án và giai đoạn.

## 3. Điều chỉnh định hướng giao diện HRM

Người dùng đã chốt giữ **Phòng ban → Dự án → Giai đoạn → Nhiệm vụ**, không thêm Nhóm/Team. Giữ hướng giảm tải công cụ quản trị cho BTL, đồng thời lấy cách dẫn luồng của mẫu làm tham chiếu chính cho phần Dự án/Công việc. Sơ đồ màn hình cụ thể đã cập nhật tại mục 3.1 của [phương án chính](PhuongAnDonGianHoaPhanQuyenVaGiaoDien.md).

- Tổng quan có các phòng ban mở rộng/thu gọn chứa thẻ dự án được phép xem, từ đó đi xuống giai đoạn và nhiệm vụ.
- Trong dự án, nhìn thấy các giai đoạn cùng tiến độ trước khi vào danh sách nhiệm vụ.
- Tạo nhiệm vụ từ một giai đoạn thì nhận sẵn dự án và giai đoạn. Không mở một form mặc định rỗng làm mất bối cảnh.
- Khung chi tiết nhiệm vụ có người thực hiện, người giao/người duyệt phù hợp, báo cáo, tệp và lịch sử đang có của HRM.
- Các hành động tạo, giao, nhận, báo cáo, đánh giá đặt tại đúng tài nguyên và theo quyền hiện tại.
- Việc của tôi và Chờ tôi duyệt là lối tắt theo người dùng. Người dùng vẫn quay lại được dự án/giai đoạn gốc.
- Bảng quyền chi tiết nằm ở khu vực quản trị. Luồng làm việc thường ngày dùng các vai trò được phân công tại đúng dự án.

Phương án trước đã đặt nặng việc gom vào một màn Công việc và tra cứu quyền. Sau khi xem mẫu, cần nhấn mạnh hơn cây phân cấp và việc giữ bối cảnh xuyên suốt các màn.

## 4. Quyết định áp dụng và các khác biệt được giữ

### 4.1. Giữ Phòng ban làm cấp trên Dự án

Hệ thống mẫu có cả Nhóm và Team. HRM hiện đang có Phòng ban chủ trì → Dự án → Giai đoạn → Công việc.

Theo lựa chọn đã xác nhận, HRM giữ Phòng ban → Dự án → Giai đoạn → Nhiệm vụ. Áp dụng cách mở rộng/thu gọn, thẻ dự án/giai đoạn, đường dẫn phân cấp và khung chi tiết của mẫu vào các thực thể đang có. Không tạo bảng, thành viên hay phạm vi quyền Nhóm/Team. Vai trò TeamLead trong dự án hiện tại tiếp tục tồn tại.

Cây không thay thế cách kiểm quyền. Người tham gia dự án khác phòng, dự án công khai và dự án toàn công ty vẫn được xử lý theo HRM. Không cấp toàn bộ dự án chỉ vì nhìn thấy phòng ban. Việc ngoài dự án vẫn có lối vào Công việc riêng. Không tự tạo phòng ban hoặc dự án giả để đưa các việc này vào cây.

### 4.2. Quy trình duyệt và trạng thái

Form của mẫu có thông tin người duyệt tự động theo phân cấp và hướng dẫn rằng việc tự giao vào trạng thái nháp chờ duyệt. Lịch sử nhiệm vụ được xem có các bước người thực hiện hoàn thành và người quản lý xác nhận đóng.

HRM giữ các luồng riêng, gồm việc cá nhân ngoài dự án có cờ tự hoàn tất, việc ngoài dự án do quản lý giao cần đánh giá và việc dự án cần duyệt độc lập. Không đưa quy tắc tự giao thành nháp chờ duyệt của mẫu vào HRM trong phương án này.

### 4.3. Phạm vi giao việc và cách chấm điểm

Form mẫu mô tả giới hạn giao việc giữa trưởng phòng, Lead và nhân viên trực thuộc. Chưa kiểm chứng thực thi các giới hạn đó trên server. HRM giữ bộ quyền và phạm vi giao việc hiện tại, không sao chép các giới hạn từ dòng hướng dẫn của mẫu.

Mẫu có cách hiển thị điểm/độ khó khác HRM. HRM hiện chấm điểm đánh giá 1–5. Học bố cục khung chi tiết không đồng nghĩa tự thay thang điểm hoặc thêm một hệ thống tính điểm mới.

### 4.4. Backlog và các chức năng bổ sung

Mẫu có Backlog riêng và form có các lựa chọn loại việc, checklist, người duyệt, độ khó và trợ lý AI. HRM giữ dữ liệu việc cũ chưa phân giai đoạn trong mục “Chưa phân giai đoạn”, theo quyền hiện tại. Việc dự án mới vẫn cần giai đoạn hợp lệ. Không bổ sung luồng tạo Backlog mới trong phạm vi này.

Các chức năng chưa có như checklist, loại bug/nhiệm vụ con hoặc AI không được tự coi là yêu cầu phải bổ sung chỉ vì xuất hiện trên mẫu. Phần đề xuất giao diện có thể áp dụng ngay cách tổ chức bối cảnh cho những nghiệp vụ HRM đang có.

## 5. Phạm vi giữ nhẹ

Vẫn giữ quyết định chưa làm công cụ chọn người/tài nguyên/hành động để giải thích quyền, API tính tác động toàn hệ thống hoặc bảng job đồng bộ mới. Những phần này độc lập với việc xây dựng một luồng dự án, giai đoạn và nhiệm vụ dễ sử dụng theo mẫu.

Đã cập nhật sơ đồ màn hình, bảng đối chiếu chức năng, trình tự triển khai và tiêu chí nghiệm thu của phương án chính theo lựa chọn Phòng ban → Dự án → Giai đoạn → Nhiệm vụ. Chỉ sửa tài liệu, chưa viết code hoặc thay đổi dữ liệu của HRM.

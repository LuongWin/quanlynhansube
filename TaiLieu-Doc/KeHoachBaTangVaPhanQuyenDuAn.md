# Kế hoạch triển khai ba tầng và phân quyền động Dự án

Ngày lập 15/12/2026. Trạng thái là kế hoạch, chưa triển khai. Lần này chỉ đọc mã nguồn và cập nhật tài liệu, không sửa code, migration, database, Docker hoặc frontend. Các kết quả kiểm thử cũ là mốc tham chiếu, không phải bằng chứng cho chức năng dự kiến dưới đây.

Tài liệu này thay phần đề xuất ban đầu trong [Phương án ba cấp](PhuongAnBaCapDuAn.md). Các mốc A–G ở đây thuộc kế hoạch Dự án mới, độc lập với các mốc phân quyền Phòng ban đã hoàn thành.

## 1. Mục tiêu và giới hạn

Mô hình dữ liệu là **Dự án → Giai đoạn/đầu việc lớn → Task thực hiện**. Dùng tên GiaiDoanDuAn trong code và API, có thể hiển thị “Đầu việc lớn” ở giao diện. Chưa thêm tầng Nhóm/Team, cây task đệ quy, sprint, ngân sách hay hợp đồng.

Mô hình trách nhiệm đề xuất cho chế độ mới như sau. Đây là bộ quyền khởi tạo, có thể cấu hình lại trong phạm vi nghiệp vụ hợp lệ.

| Chủ thể | Phạm vi và quyền mặc định |
| --- | --- |
| Admin gốc | Đủ quyền truy cập và quản trị, xác minh từ DB Nhân sự; vẫn tuân thủ trạng thái, tính toàn vẹn và quy tắc không tự duyệt |
| ADMIN thường | Khởi tạo quyền quản lý toàn bộ để tương thích, có thể thu hồi; không được nhận nhầm thành admin gốc |
| Giám đốc | Tạo/quản lý dự án, chỉ định PM, tạo đầu việc lớn và theo dõi toàn đơn vị khi được cấp quyền |
| Trưởng phòng | Các thao tác quản lý được cấp trên dự án của phòng mình thực sự phụ trách |
| PM | Quản lý giai đoạn, thành viên, giao task, đánh giá và đóng task của đúng dự án |
| TeamLead | Giữ quyền giao việc/duyệt task trong dự án theo cấu hình khởi tạo; chưa mặc định được tạo giai đoạn |
| Member, QA, BA | Xem dự án tham gia, tạo task cho mình trong giai đoạn, nhận việc và nộp báo cáo của mình |
| Viewer | Chỉ xem nội dung dự án công khai được phép xem, không tạo hoặc xử lý task |

Lãnh đạo và PM cùng được tạo đầu việc lớn khi có quyền và đúng phạm vi. Đây là cập nhật từ đề xuất ban đầu “chỉ PM”. Trưởng phòng không mặc nhiên là PM của mọi dự án trong phòng.

Phạm vi thực hiện sau này ưu tiên BE và DB. FE do người dùng xử lý theo yêu cầu trước đó; mốc bàn giao sẽ cung cấp API, payload, cờ thao tác và điều kiện chuyển chế độ. Không tự sửa FE khi bắt đầu các mốc BE.

## 2. Những hành vi hiện tại cần ghi nhận trước khi thay đổi

1. TaoAsync của DuAnService chưa giới hạn tạo dự án theo chức vụ; người có phiên hợp lệ và hồ sơ hoạt động có thể đi qua luồng tạo. Người tạo được tự thêm làm PM.
2. CoQuyenQuanLy hiện cho ADMIN/DIRECTOR, người tạo hoặc PM/TeamLead. ChuyenDuAn trả CurrentUserRole = PM cho cả nhóm này. Không dùng chuỗi đó làm nguồn quyền mới.
3. XoaThanhVienAsync chặn gỡ người tạo; DoiVaiTroAsync chặn hạ người tạo khỏi PM. Phải xử lý đồng bộ với việc tách người tạo và PM ở chế độ mới.
4. GiaoViec gắn trực tiếp DuAnId. Thành viên tạo cho mình, quản lý giao cho người khác. Các ID, báo cáo nén, điểm, nhận xét, ngày hạn và lịch sử cần được giữ nguyên.
5. Nhận việc → làm → nộp báo cáo → đánh giá → đóng là quy trình hiện có. Không dùng phần trăm tiến độ để bỏ qua duyệt/chấm điểm hoặc cho phép tự duyệt.
6. API task có kiểm phiên bản nếu client gửi If-Match; hiện không bắt buộc tất cả request cũ phải có header. Không siết toàn bộ API cũ trong một migration.
7. Phân quyền động đang dành riêng Phòng ban. QuanLyQuyenService có truy vấn một chức năng duy nhất, danh mục và payload chỉ chứa quyền Phòng ban. Mở rộng trực tiếp danh sách chức năng hoặc PUT cũ có nguy cơ lỗi SingleOrDefault và xóa/ghi đè nhầm grant.
8. HoatDong hiện có giá trị 1–6; DB có check constraint chỉ chấp nhận các giá trị này. Thêm enum mới phải bổ sung constraint tương ứng, không đổi số cũ.
9. Seed quyền dùng dấu mốc theo vai trò. Không tăng mốc chung rồi chạy lại cấp mặc định Phòng ban, vì có thể phục hồi quyền đã bị thu hồi.
10. DuAn chưa có PhongBanChuTriId. Thông tin thành viên có TenPhongBan dạng chữ, không đủ làm căn cứ quyền trưởng phòng.
11. Consumer Thông báo chỉ chấp nhận các HanhDong đã liệt kê. Phát hành động giai đoạn mới mà chưa cập nhật consumer sẽ gây lỗi tiêu thụ.
12. FE hiện lấy tối đa 100 task để tính một số thống kê. Thống kê mới phải lấy từ DB trước phân trang.

“Giữ chức năng cũ” nghĩa là giữ dữ liệu, API tương thích trong thời gian chuyển tiếp và quy trình xử lý task. Các thay đổi như không cho nhân viên thường tạo dự án mới hoặc không tự cho người tạo quyền PM là thay đổi nghiệp vụ có chủ đích; chỉ bật ở mốc chuyển đổi và báo rõ, không gọi đó là hành vi không thay đổi.

## 3. Thiết kế quyền đề xuất

### 3.1 Nguồn dữ liệu và quyết định

- NhanSu.Api giữ tài khoản hoạt động, admin gốc, vai trò hệ thống, mã chức năng, grant, phạm vi tổ chức và cấu hình quyền mẫu theo vai trò dự án.
- DuAn.Api giữ dự án, phòng chủ trì, thành viên/PM thực tế, giai đoạn, task và trạng thái. Chỉ service này quyết định quan hệ người gọi với đối tượng cụ thể.
- Mỗi request ở chế độ quyền mới đọc một bộ thông tin quyền từ API nội bộ Nhân sự, dùng lại trong phạm vi request. Chưa cache liên request, chưa dựng bảng đồng bộ quyền qua RabbitMQ.
- API nội bộ xác định người gọi từ token được kiểm tra và tài khoản thật. Không nhận TaiKhoanId/LaAdminGoc/PhongBanQuanLyIds từ body để tin dùng. Dùng cả xác thực người dùng và khóa service như kết nối hiện có; không public route nội bộ qua Gateway.
- Phản hồi gồm TaiKhoanId, NhanVienId đã đối chiếu, trạng thái, LaAdminGoc, các grant/phạm vi hiện tại, ID phòng thực sự phụ trách, mẫu quyền dự án và phiên bản chính sách. JWT dùng chứng minh danh tính, không dùng role cũ trong JWT làm nguồn quyền cuối cùng.
- Không lấy quyền toàn đơn vị từ kết quả ToanBo của API phạm vi nhân sự hiện có. Phạm vi Dự án phải được tính theo grant Dự án của chính nó.

Kiểm tra một thao tác theo thứ tự **xác thực tài khoản → grant áp dụng được → phạm vi đối tượng → quan hệ với dự án/task → trạng thái và dữ liệu**. Quyền đọc không mặc nhiên cho quyền ghi.

### 3.2 Hai loại vai trò

Vai trò hệ thống ADMIN/DIRECTOR/MANAGER/USER đã tồn tại trong Nhân sự. Vai trò dự án PM/TeamLead/Member/QA/BA đã tồn tại trong DuAn. Không tạo PM thành vai trò hệ thống hoặc gán PM toàn cục cho tài khoản.

Để cấu hình động cả hai loại, phương án là dùng lại VaiTro_Quyen cho grant hệ thống và thêm bảng QuyenVaiTroDuAn ở Nhân sự cho mẫu grant theo mã vai trò dự án. Bảng mẫu không chứa DuAnId hoặc danh sách thành viên. DuAn chỉ áp dụng mẫu PM khi người đó đang là PM của đúng dự án đang xét.

Phạm vi grant hệ thống của riêng phân hệ Dự án lưu bằng bảng bổ sung PhamViQuyenDuAn gắn khóa (VaiTroId, ChucNangId, HoatDong), không đổi khóa hay ý nghĩa grant Phòng ban. Các phạm vi ban đầu gồm ToanBo, PhongPhuTrach và DuAnThamGiaHoacCongKhai cho quyền đọc phù hợp. Mẫu vai trò dự án chỉ áp dụng trong dự án tham gia; hạn chế xử lý task của chính mình được kiểm tra tại DuAn.

Grant cộng theo phép hợp sau khi lọc đúng đối tượng và phạm vi; không có deny ưu tiên trong đợt đầu. Thu hồi một nguồn quyền có thể vẫn còn quyền từ nguồn khác. API giải thích quyền/cờ thao tác phải thể hiện nguồn hệ thống hoặc vai trò dự án. Không cấp quyền quản lý chính sách cho PM chỉ vì PM có quyền quản lý dự án.

Quyền Xem phải có hiệu lực trong ngữ cảnh tương ứng trước thao tác khác. Quy tắc kết hợp vai trò phải nhất quán với quyền hợp grant hiện có, tránh lấy Xem ở phòng A làm điều kiện ghi dự án phòng B.

### 3.3 Danh mục thao tác

| Mã chức năng | Thao tác dự kiến |
| --- | --- |
| DU_AN | Xem, Them, Sua, Xoa, QuanLyThanhVien, ChiDinhPM, XemLichSu, GuiThongBao |
| GIAI_DOAN_DU_AN | Xem, Them, Sua, Xoa, DongGiaiDoan, MoLaiGiaiDoan |
| CONG_VIEC_DU_AN | Xem, Them, GiaoViec, NhanViec, NopBaoCao, TraViec, DuyetDong, ChuyenGiaiDoan |

Tên là đề xuất cho hợp đồng cuối cùng ở mốc 0. Giữ Xem/Them/Sua/Xoa bằng số enum đã có; thao tác mới thêm số mới từ 7 trở lên, không đổi số cũ. Không thêm quyền sửa/xóa task nếu chưa có chức năng nghiệp vụ tương ứng.

Danh mục quyền và điều kiện được kiểm ở BE. FE nhận cờ thao tác theo đối tượng; ẩn nút chỉ là thể hiện kết quả. Giữ CurrentUserRole cho FE cũ, thêm VaiTroDuAnThucTe và QuyenThaoTac cho giao diện mới.

### 3.4 API và tương thích Phòng ban

Tạo nhóm API quản trị riêng dưới /api/phan-quyen/du-an cho danh mục, grant vai trò hệ thống và grant mẫu vai trò dự án, kèm GET/PUT, ETag, If-Match và audit. Giữ nguyên GET/PUT /api/phan-quyen/vai-tro/{id} và /danh-muc dành cho Phòng ban trong đợt chuyển tiếp.

Giữ payload /api/phan-quyen/cua-toi cũ; thông tin menu/quyền Dự án cung cấp riêng hoặc bằng API phiên bản mới. Menu Dự án chỉ quyết định khả năng vào phân hệ, không đại diện quyền trên mọi dự án. PM có vai trò hệ thống USER vẫn phải xem được dự án tham gia dù USER không có quyền tạo dự án.

API nội bộ đề xuất POST /noi-bo/du-an/quyen-hien-tai. Client chỉ gửi thông tin giao thức cần thiết, không được tự khai vai trò của mình. Quyền mẫu có thể trả cùng context vì chỉ có năm vai trò chuẩn. Nếu dữ liệu tăng, tối ưu sau khi có số đo.

### 3.5 Thu hồi quyền và lỗi dịch vụ

Ở chế độ mới, request kế tiếp bắt đầu sau khi thay đổi quyền đã commit phải đọc quyền mới. Tắt/xóa tài khoản, đổi phòng phụ trách, gỡ PM hoặc gỡ thành viên không phải chờ JWT hết hạn để có hiệu lực với các API đã chuyển.

Một request đang thực hiện có bộ quyền tại thời điểm kiểm tra, ghi phiên bản chính sách vào audit. Không cam kết hủy nguyên tử mọi giao dịch đang chạy giữa hai DB khi quyền bị thu hồi. Với thao tác nhạy cảm cần kiểm tra lại trước ghi khi hợp lý; không dựng transaction phân tán trong phạm vi này.

Token sai/hết hạn trả 401, thiếu quyền/phạm vi trả 403 hoặc 404 nhất quán để tránh lộ đối tượng. Không xác minh được quyền do Nhân sự/DB lỗi trả 503, timeout trả 504 theo hợp đồng. Không rơi về role JWT, quyền mặc định hoặc cơ chế cũ khi một thao tác của dự án đã bật quyền mới gặp 403/503. Admin gốc cũng cần được xác minh đáng tin cậy, không suy từ tên admin.

Chấp nhận thêm phụ thuộc sẵn sàng của API Nhân sự cho mọi request Dự án đã chuyển. Giới hạn thời gian gọi, không retry mù lệnh ghi, đo độ trễ thực tế trước khi áp dụng rộng.

## 4. Dữ liệu bổ sung và cách bảo toàn

### 4.1 DB Nhân sự

- Thêm danh mục ba chức năng và các mã hoạt động được hỗ trợ, mở rộng check constraint.
- Grant hệ thống tiếp tục ở VaiTro_Quyen; thêm PhamViQuyenDuAn và QuyenVaiTroDuAn như mục 3.
- Thêm dấu mốc khởi tạo riêng cho phân hệ/chủ thể để seed chạy lặp không cấp lại quyền đã thu hồi. Không dùng việc thiếu hàng grant làm dấu hiệu chưa seed.
- Không thay quyền Phòng ban, mật khẩu, tài khoản, vai trò hiện hữu hoặc trigger bảo vệ root.
- Cập nhật quyền đầy đủ của root theo danh mục Dự án bằng nguồn DB riêng, không phụ thuộc các hàng ADMIN trong ma trận.

### 4.2 DB Dự án

| Dữ liệu | Thay đổi |
| --- | --- |
| DuAn | Thêm PhongBanChuTriId nullable cho dữ liệu cũ; CheDoDuAn có giá trị mặc định cũ; giữ NguoiTaoId như thông tin lịch sử |
| GiaiDoanDuAn | Bảng mới với Id, DuAnId, TenGiaiDoan, MoTa, ThuTu, NgayBatDau, NgayHanChot, TrangThai, DaXoa, người/ngày tạo-cập nhật và PhienBan |
| GiaoViec | Thêm GiaiDoanId nullable; giữ toàn bộ cột và giá trị nghiệp vụ cũ |
| LichSuDuAn | Có thể thêm GiaiDoanId nullable và phiên bản chính sách để truy vết, không đổi dữ liệu cũ |

Giai đoạn có Mo, TamDung, DaDong. Không tự đóng dự án/giai đoạn khi phần trăm đạt 100%; PM/lãnh đạo có quyền đóng khi các điều kiện hoàn thành đã đạt. Mở lại cần lý do, quyền tương ứng và dự án còn cho phép xử lý.

Thêm khóa ngoại cùng dự án, ưu tiên khóa ghép (DuAnId, GiaiDoanId) tham chiếu (DuAnId, Id) của giai đoạn. Không cascade xóa task/lịch sử. Chỉ xóa mềm giai đoạn rỗng; còn task thì chặn. Chỉ mục phục vụ lọc và thống kê theo dự án/giai đoạn, kiểm trùng thứ tự còn hiệu lực.

PhongBanChuTriId của dự án cũ không suy ra bằng TenPhongBan hoặc tự lấy phòng hiện tại của người tạo. Có báo cáo dự kiến mapping và thao tác gán có audit; dự án chưa xác minh giữ chế độ cũ. Dự án mới theo luồng mới phải chọn phòng chủ trì hợp lệ, có kiểm phạm vi tại Nhân sự.

### 4.3 Ba chế độ trên từng dự án

| Chế độ | Quyền | Task mới | Task cũ |
| --- | --- | --- | --- |
| Cu | Cơ chế hiện tại | Request cũ tiếp tục dùng được | Không đổi |
| QuyenDong | Kiểm quyền mới | Tạm cho thiếu giai đoạn để FE chuyển tiếp | Xử lý theo quy trình cũ với quyền mới |
| BaTang | Kiểm quyền mới | Bắt buộc giai đoạn hợp lệ | Task chưa phân loại vẫn đọc/nhận/nộp/duyệt được trong Backlog |

CheDoDuAn chỉ được đổi bằng thao tác quản trị chuyển đổi riêng có audit, không nhận tự do trong request tạo/sửa thông thường. Không cho client chọn chế độ cũ để vượt chính sách. Cấu hình tạo dự án mới là một cổng riêng, về cuối phải áp dụng cho cả route cũ và mới để không lách qua route cũ.

Không âm thầm di chuyển task hiện hữu. Backlog là nhóm truy vấn GiaiDoanId trống. PM có quyền chuyển task vào giai đoạn cùng dự án, kiểm thời hạn và If-Match, ghi lịch sử, giữ báo cáo/điểm/người thực hiện/ID/trạng thái. Chưa bắt buộc phân loại hết dữ liệu lịch sử trước khi cho phép xử lý công việc đang dở.

## 5. Quy tắc nghiệp vụ cần giữ và bổ sung

1. Người tạo dự án và PM là hai thông tin độc lập ở luồng mới. Lãnh đạo chọn PM, không tự được thêm làm PM chỉ vì tạo dự án. Dự án cũ giữ danh sách PM và người tạo hiện có, không tự hạ ai.
2. Chế độ mới phải có ít nhất một PM còn hiệu lực. Mọi đường thêm/sửa thành viên với vai trò PM, gồm ThemThanhVienAsync và DoiVaiTroAsync, phải kiểm ChiDinhPM. Không chỉ bảo vệ endpoint mới rồi để lách qua endpoint cũ.
3. Gỡ/hạ PM cuối bị chặn. Không còn buộc người tạo dự án mới phải giữ vai trò PM. Quy tắc bảo vệ người tạo của dự án cũ được giữ ở chế độ Cu, khi chuyển chế độ phải có báo cáo trước/sau về thay đổi quyền.
4. Tạo task cá nhân cần quyền Them và đang tham gia dự án, người nhận là chính mình. Giao người khác cần GiaoViec, người nhận là thành viên hoạt động. TeamLead giữ mặc định quyền giao/duyệt nhưng quyền tạo giai đoạn cấu hình riêng.
5. Kiểm dự án/giai đoạn đang mở cho thêm task. Khi tạm dừng hoặc đóng, dùng bảng chuyển trạng thái rõ ràng; không chặn đọc và không thay trạng thái task tự động.
6. Task mới có ngày phù hợp dự án và giai đoạn; rút hạn cha không được làm dữ liệu con sai. Task cũ quá hạn vẫn có thể nhận/xử lý/nộp/duyệt theo quy tắc hiện tại; không áp validation ngày tạo mới lên mọi cập nhật trạng thái.
7. Giữ yêu cầu có báo cáo trước DanhGia, người quản lý khác người thực hiện duyệt và chấm điểm 1–5. Root đủ quyền nhưng không bỏ quy tắc không tự duyệt.
8. Tiến độ lấy DaDong/tổng task, tính trên DB trước phân trang. Chưa có task là 0%; chờ đánh giá chưa tính hoàn thành. Dự án lấy tổng số task, không lấy trung bình đơn giản phần trăm các giai đoạn. Khi còn task chưa đóng không hiển thị 100% do làm tròn.
9. Request mới có If-Match bắt buộc với cập nhật/xóa/chuyển/đóng tài nguyên, thiếu 428, cũ 412 theo hợp đồng mới. Không đổi mã lỗi và yêu cầu header của route cũ trước bước chuyển đổi đã công bố.
10. Thêm task đồng thời đóng/xóa giai đoạn, gỡ thành viên đồng thời giao việc, đổi PM đồng thời duyệt phải có giao dịch/khóa hoặc kiểm phiên bản chung. Chỉ thêm rowversion trên giai đoạn không tự bảo vệ nếu lệnh tạo task không chạm/khóa giai đoạn.
11. Cờ thao tác được sinh từ cùng bộ kiểm quyền dùng cho lệnh ghi, tránh FE được báo có quyền nhưng API dùng một nhánh điều kiện khác.
12. Danh sách, chi tiết, thành viên, tìm nhân viên, lịch sử, thống kê, việc của tôi và API phân giải người nhận thông báo đều phải được rà quyền. Không chỉ gắn policy lên các nút tạo/sửa.

## 6. Các mốc triển khai và điều kiện nghiệm thu

Mỗi mốc có thay đổi, bằng chứng kiểm thử, phần chưa chuyển và hướng quay lui. Chỉ sang mốc phụ thuộc sau khi mốc trước đạt. Không coi build thành công là đã đạt kiểm thử nghiệp vụ.

### Mốc 0 — Chốt hợp đồng và dựng đường cơ sở

**Công việc**

- Lập danh sách toàn bộ endpoint Dự án và điểm gọi nội bộ, quyền/trạng thái hiện tại và đường lách qua endpoint khác.
- Chốt tên/mã thao tác, bộ quyền khởi tạo mục 1, hai loại vai trò, phạm vi và ba chế độ chuyển tiếp.
- Ghi bộ dữ liệu mẫu cho PM, trưởng phòng thực sự, MANAGER không phụ trách phòng, giám đốc, admin thường, root, Member, Viewer và người ngoài dự án.
- Chuẩn bị stack kiểm thử riêng khi bắt đầu triển khai, cổng và volume riêng. Phục hồi bản sao dữ liệu trên DB riêng cho kiểm migration; chưa chạy script tạo fixture lên nhansu-moi.
- Chạy lại baseline hiện tại trước sửa code. Kết quả lịch sử tham chiếu gồm 53 ca SQL/HTTP phân quyền/root và 335 ca hồi quy bốn service; không tự nhận chúng còn xanh trước khi chạy lại.

**Đạt khi** danh sách API và hành vi cũ đầy đủ, baseline chạy lại có kết quả, lỗi sẵn có được phân biệt với lỗi mới. Bộ payload FE cũ được lưu làm kiểm thử tương thích. Chưa thay runtime chính.

### Mốc A — Dữ liệu và API quản trị quyền Dự án

**Công việc**

- Migration Nhân sự cho danh mục, enum/constraint, bảng phạm vi, quyền mẫu vai trò dự án và dấu mốc seed riêng.
- API /api/phan-quyen/du-an riêng với kiểm quyền quản trị hiện có, ETag/If-Match, khóa khi ghi và audit.
- Seed một lần, không đụng grant Phòng ban. Root có quyền mới độc lập ma trận ADMIN.
- Chưa chuyển API nghiệp vụ Dự án sang quyền mới.

**Kiểm thử** migration DB mới/cũ, chạy seed hai lần, thu hồi hết rồi restart không hồi quyền, grant nhiều vai trò, scope không hợp lệ, mã thao tác lạ, ETag cạnh tranh, root, tài khoản thường không tự cấp quyền. Gửi nguyên payload PUT Phòng ban cũ và xác nhận quyền Dự án không thay đổi, làm ngược lại cũng vậy.

**Đạt khi** Phòng ban và bảo vệ root không hồi quy, quyền mới đọc/ghi đúng nhưng chưa đổi hành vi API Dự án cũ. Quay lui bằng bỏ kích hoạt chức năng quản trị mới, giữ schema bổ sung.

### Mốc B — Cầu nối quyền Nhân sự và bộ kiểm quyền Dự án

**Công việc**

- Hợp đồng nội bộ lấy context mục 3, cập nhật INhanSuClient/client và xử lý lỗi tương ứng.
- Tạo bộ kiểm quyền tập trung tại DuAn, kiểm theo chức năng/thao tác/phạm vi/quan hệ, nhận diện root thật.
- Cùng một request chỉ gọi lấy quyền một lần; lấy vai trò dự án thực tế từ DB Dự án.
- Chạy đối chiếu quyết định cũ/mới trên dự án chế độ Cu, chỉ ghi khác biệt có kiểm soát và không ghi token/thông tin nhạy cảm. Các API mới dùng quyền mới thật, không dùng đối chiếu như quyền cho phép.

**Kiểm thử** sai khóa nội bộ, giả tài khoản/phòng, token hết hạn, tài khoản bị khóa sau khi phát JWT, DB Nhân sự lỗi, timeout, gỡ PM, đổi trưởng phòng, thu hồi quyền sau commit, đa vai trò và giới hạn phạm vi. Đo số cuộc gọi/độ trễ; kiểm một lỗi quyền không tạo nhiều lần gọi lại.

**Đạt khi** có thể giải thích mọi quyết định bằng grant + phạm vi + quan hệ, API mới không fallback khi lỗi. Dự án Cu vẫn chạy như baseline; báo cáo khác biệt xác định được tác động khi chuyển.

### Mốc C — Schema ba tầng và API giai đoạn

**Công việc**

- Migration Dự án thêm giai đoạn, cột nullable, chế độ mặc định Cu, khóa ngoại/chỉ mục, không sửa nội dung task cũ.
- API mới danh sách/chi tiết/tạo/sửa/xóa mềm/đóng/mở lại giai đoạn dưới /api/du-an/{id}/giai-doan.
- Kiểm quyền lãnh đạo/PM đã cấp đúng phạm vi, trạng thái và hạn cha/con. Thêm GiaiDoanId vào lịch sử khi cần.
- Kiểm dữ liệu phòng chủ trì bằng ID thật qua Nhân sự. Chưa gán hàng loạt phòng hoặc chuyển chế độ dự án đang chạy.
- Giai đoạn đầu chỉ ghi lịch sử giai đoạn, chưa phát thêm loại sự kiện giai đoạn riêng. Sự kiện task cũ giữ nguyên.

**Kiểm thử** migration bản sao, hash các cột cũ/ID/số dòng và báo cáo nén, FK khác dự án, PM A thao tác B, lãnh đạo ngoài phòng, TeamLead mặc định không tạo giai đoạn, ngày sai, phiên bản cũ và đóng/xóa đồng thời tạo task.

**Đạt khi** API giai đoạn mới chạy đúng, toàn bộ task/API cũ vẫn tương thích trên dự án Cu, không có task mồ côi hoặc cascade xóa. Schema mới còn đó khi tắt tính năng.

### Mốc D — Task theo giai đoạn và luồng lãnh đạo chỉ định PM

**Công việc**

- Bổ sung tạo task có GiaiDoanId, lọc danh sách theo giai đoạn, Backlog và API chuyển task cùng dự án.
- API tạo dự án theo hợp đồng mới để lãnh đạo chọn phòng chủ trì/PM. Giữ đường tạo cũ trong giai đoạn tương thích, nhưng có thiết kế cổng chính sách áp dụng được cho cả hai route lúc chuyển đổi.
- Áp bộ quyền mới cho mọi endpoint khi đối tượng là dự án QuyenDong/BaTang; ngăn dùng endpoint thành viên cũ để tự cấp PM hoặc vượt scope.
- Tách người tạo khỏi PM ở chế độ mới, kiểm PM cuối, giữ NguoiTaoId lịch sử và PM cũ ở dự án chưa chuyển.
- Giữ vòng đời task, báo cáo, điểm, chống tự duyệt, chống tạo trùng, If-Match cũ, lịch sử và outbox.
- Thống kê backend theo toàn bộ dữ liệu, trả cờ thao tác theo đối tượng và dữ liệu phân trang mới qua hợp đồng bổ sung. Route danh sách cũ tiếp tục trả dạng cũ.

**Kiểm thử** ba chế độ, retry cùng khóa trước/sau đổi quyền, không lách endpoint cũ, tác vụ đang dở/quá hạn, thành viên bị gỡ, PM bị hạ, phân công chéo dự án, trên 100 task, thống kê Backlog và giai đoạn rỗng. Mọi kết quả retry phải qua kiểm quyền hiện tại trước khi trả dữ liệu.

**Đạt khi** luồng ba tầng hoàn chỉnh bằng API, các API cũ không là cửa vượt quyền trên dự án đã chuyển, task cũ vẫn nhận/nộp/duyệt được. Không tự đưa nhansu-moi vào chế độ mới.

### Mốc E — Bàn giao hợp đồng FE và công cụ xem trước chuyển đổi

**Công việc**

- Cập nhật OpenAPI/Postman, ví dụ request/response, danh mục enum, header, mã lỗi và ma trận cờ theo vai trò.
- Bàn giao luồng giao diện Dự án → Giai đoạn → Task, menu Dự án, ma trận quyền riêng và cách hiển thị Backlog cho người làm FE.
- API/công cụ xem trước chuyển đổi báo dự án thiếu phòng, thiếu PM, task chưa phân loại, ngày ngoài khung và người sẽ mất/được thêm quyền.
- Thao tác chuyển chế độ có kiểm quyền quản trị, audit, phiên bản và kiểm điều kiện dữ liệu. Chỉ sửa dữ liệu nghiệp vụ bằng lệnh rõ ràng, không để xem trước tự ghi.
- Với hợp đồng thông báo task, giữ payload cũ và mở được dự án/task. Nếu quyết định thêm thông báo giai đoạn riêng, bổ sung consumer và kiểm thử trước producer trong một phần việc riêng của mốc này.

**Đạt khi** người làm FE có đủ hợp đồng, FE cũ kiểm tương thích được, dữ liệu cần phân loại được liệt kê cụ thể. Chưa bật BaTang trên dự án chính khi FE chưa gửi GiaiDoanId. Không sửa/build FE nếu chưa được giao thêm.

### Mốc F — Kiểm thử tổng hợp trên stack riêng

**Công việc**

- Chạy build, SQL thật, HTTP thật và hồi quy bốn service, Phòng ban, root, Nhân sự/Nghỉ phép/Thông báo.
- Chạy migration trên bản sao dữ liệu, đối chiếu hash cột cũ và số lượng dữ liệu trước/sau, thử restore backup ở DB riêng.
- Kiểm đồng thời, lỗi mạng/DB, thu hồi quyền, restart seed, outbox/retry, chuyển chế độ và quay lại cùng phiên bản hỗ trợ schema.
- Kiểm FE mới do người dùng cung cấp khi sẵn sàng: nhân viên chỉ thấy nút Tạo task ở màn cuối, PM/lãnh đạo thấy đúng nút, đổi quyền/đăng nhập/F5 không giữ quyền cũ. Nếu FE chưa sẵn sàng, ghi rõ phần trình duyệt chưa đạt nghiệm thu thay vì nhận hoàn tất toàn bộ.

**Đạt khi** không có lỗi mới nghiêm trọng, các nhóm tương thích cũ đạt, các thay đổi quyền chủ đích đã có ca kiểm thử riêng. Có bảng đạt/lỗi/chưa kiểm/ảnh hưởng và bằng chứng. Không sửa test cũ để che một lỗi hồi quy; có thể thêm nhóm kỳ vọng mới cho hành vi chuyển đổi.

### Mốc G — Áp dụng có chọn lọc lên nhansu-moi

Đây là phần thực hiện tương lai khi được giao triển khai, không thuộc lần lập kế hoạch này.

1. Tạo backup mới ngay trước áp dụng, verify và ghi nhận image/schema/mode/grant, không dựa riêng backup ngày lập kế hoạch. Tạm dừng ghi khi cần để đối chiếu dữ liệu nhất quán. Giữ nguyên volume và Redis/RabbitMQ hiện có.
2. Áp dụng schema bổ sung, seed riêng và API nội bộ trước. Các dự án cũ mặc định Cu, không đổi quyền tất cả cùng lúc. Không copy DB test lên DB thật.
3. Kiểm sức khỏe, dữ liệu, đăng nhập root, Phòng ban và các luồng task cũ. Chỉ cập nhật các image BE/DB cần thiết, không build FE thay người dùng.
4. Chọn một dự án phù hợp, xem trước mapping phòng/quyền, thử QuyenDong. Xác nhận PM, nhân viên và lãnh đạo thao tác đúng trên dữ liệu thực tế.
5. Sau khi FE tương thích, chuyển dự án thử sang BaTang, yêu cầu task mới có giai đoạn. Task Backlog cũ vẫn xử lý được, PM phân loại khi phù hợp.
6. Chuyển từng dự án còn lại theo cùng quy trình. Bật chính sách lãnh đạo tạo dự án cho cả route cũ/mới tại thời điểm công bố, không để đường tạo cũ tiếp tục tạo dự án tránh kiểm quyền.
7. Theo dõi lỗi 401/403/409/412/503/504, độ trễ lấy quyền và lỗi consumer. Báo riêng từ chối đúng quyền với lỗi hệ thống.

**Đạt khi** backup hợp lệ, dữ liệu nghiệp vụ cũ còn nguyên, dự án thử hoàn tất chu trình tạo → giao → nhận → báo cáo → duyệt đóng, quyền thu hồi có tác dụng và không ảnh hưởng các service ngoài phạm vi. Những dự án chưa chuyển và phần FE chưa sẵn sàng phải được nêu rõ.

## 7. Bản đồ tệp dự kiến thay đổi

Các đường dẫn dưới đây tính từ quanlynhansube. Tên mới là đề xuất, chưa tạo source file nào.

| Nhóm | Tệp/vị trí và mục đích |
| --- | --- |
| Danh mục quyền | src/DichVu/NhanSu.Api/UngDung/Constants/DanhMucChucNang.cs; Mien/Enums/HeThong/HoatDong.cs; mở danh mục theo module mà giữ API Phòng ban |
| Lưu quyền | NhanSu.Api/Mien, DuLieu/ApplicationDbContext.cs, Migrations; bảng phạm vi/mẫu vai trò dự án và constraint |
| Seed | NhanSu.Api/DuLieu/KhoiTaoPhanQuyen.cs và lớp seed Dự án riêng; không cấp lại quyền Phòng ban |
| API quyền | Controller/service/DTO quyền Dự án mới ở NhanSu.Api; giữ QuanLyQuyenService và payload Phòng ban cũ ổn định |
| API nội bộ | NhanSu.Api/Controllers/NoiBoDuAnController.cs hoặc controller nội bộ tách riêng; lấy danh tính/phạm vi/quyền từ DB |
| Hợp đồng liên service | src/DichVu/HopDong.LienService; DTO quyền mới, không đổi định dạng sự kiện task cũ |
| Client và bộ kiểm | DuAn.Api/UngDung/Interfaces/INhanSuClient.cs, HaTang/LienService/NhanSuClient.cs, bộ kiểm quyền scoped mới, Program.cs |
| Dữ liệu dự án | DuAn.Api/Mien/ThucTheDuAn.cs, DuLieu/DuLieuDichVu.cs, Migrations; bổ sung schema |
| Nghiệp vụ | DuAn.Api/UngDung/Services/DuAnService.cs, CongViecService.cs và service giai đoạn/chuyển chế độ mới |
| Repository | DuAn.Api/UngDung/Interfaces/Repositories/IDuAnRepository.cs, HaTang/Repositories/DuAnRepository.cs; lọc/khóa/tổng hợp |
| API công khai | DuAn.Api/Controllers/DuAnController.cs và controller giai đoạn mới; giữ route cũ, thêm hợp đồng mới rõ ràng |
| Thông báo | DuAn.Api/Controllers/NoiBoThongBaoController.cs phải kiểm GuiThongBao ở dự án mới; chỉ sửa consumer khi thêm hành động mới |
| Gateway | src/DichVu/Gateway.Api/appsettings.json chỉ chỉnh nếu cần route mới; kiểm route nội bộ không bị public, giữ route đang có |
| Kiểm thử | KiemThu và Scripts/KiemTraDuAn.ps1, kiểm thử quyền/root/Phòng ban và hồi quy liên service; thêm nhóm mới, không ghi dữ liệu thử vào demo |
| Hợp đồng bàn giao | TaiLieu-Doc/OpenAPI/duan.json, tài liệu quyền Nhân sự, Postman và báo cáo nghiệm thu từng mốc |
| FE do người dùng làm | quanlynhanfe/src/app/pages/du-an, pages/giao-viec, model/service tương ứng, menu và màn ma trận quyền mới |

Không refactor toàn bộ bốn service hoặc thư mục Backend cũ. Không sửa IDOR Nhân viên, Excel, Nghỉ phép hay các luồng ngoài phạm vi chỉ vì có thể dùng chung một helper.

## 8. Ma trận kiểm thử tối thiểu

| Nhóm | Ca trọng yếu |
| --- | --- |
| Root/quản trị | Root đầy đủ khi ADMIN rỗng, admin thường bị thu hồi đúng, không giả root bằng username/JWT/body, trigger bảo vệ vẫn hoạt động |
| Lãnh đạo | Giám đốc có grant toàn đơn vị; trưởng phòng chỉ phòng phụ trách thực tế; MANAGER không là trưởng phòng không tự có phạm vi |
| PM/TeamLead | PM A không quản lý B, TeamLead chỉ hành động được cấp, hạ PM tác dụng request sau, không gỡ PM cuối |
| Member/Viewer | Tự tạo cho mình, không giao người khác, không tạo giai đoạn, Viewer chỉ đọc, không đọc lén báo cáo qua endpoint khác |
| Hợp grant | Một người nhiều vai trò, grant khác phạm vi, thu hồi một nguồn còn nguồn khác, thiếu Xem và không tự cấp PM |
| Chuyển quyền | Sửa grant sau login, khóa/xóa tài khoản, đổi trưởng phòng, gỡ thành viên; không cần đợi JWT hết hạn ở API đã chuyển |
| Migration | DB mới/cũ, giữ task/báo cáo/điểm/ID, nullable cũ, FK cùng dự án, seed lại không hồi quyền và không đổi ma trận Phòng ban |
| Quy trình | Nhận → làm → báo cáo → đánh giá → đóng, trả làm lại, cấm tự duyệt, dự án/giai đoạn tạm dừng và task quá hạn cũ |
| Cạnh tranh | Hai người sửa quyền, tạo trùng, thêm task/đóng giai đoạn, chuyển task/sửa hạn, gỡ thành viên/giao việc, thay PM/duyệt |
| API cũ | Payload tạo/list/status/duyệt cũ trên Cu, If-Match tùy chọn cũ, endpoint cũ trên dự án mới không vượt quyền |
| Thống kê | Trên 100 task, nhiều trang, Backlog, giai đoạn rỗng, chờ đánh giá, dự án nhiều giai đoạn không cộng trùng và không 100% giả |
| Liên service | Sai khóa, 401, 503/504, không fallback, một lần lấy context/request, outbox/consumer không mất hoặc trùng thông báo |
| FE khi có bản mới | Menu, ba màn, nút theo cờ, deep link thông báo, F5, đổi tài khoản, thu hồi quyền, lỗi mạng, ETag và retry |
| Chuyển chế độ | Xem trước không ghi, đổi mode có audit, task Backlog vẫn xử lý, không lách tạo dự án qua route cũ |

## 9. Quay lui và báo cáo sau mỗi mốc

- Ưu tiên lùi tính năng/mode bằng phiên bản BE vẫn hiểu schema mới. Không chạy Down migration xóa bảng/cột hay restore đè dữ liệu mới như thao tác quay lui mặc định.
- Tắt quyền mới để quay về Cu sẽ khôi phục quyền cũ rộng hơn; đây là thay đổi bảo mật phải được báo rõ, có audit và chỉ người quản trị thao tác. Không tự fallback trong từng request lỗi.
- Sau khi đã tạo giai đoạn, không đảm bảo image cũ không hiểu schema vẫn thực hiện đúng toàn bộ nghiệp vụ. Dừng ghi liên quan nếu cần, sửa tiến hoặc dùng bản tương thích, không âm thầm che dữ liệu mới.
- Giữ image trước áp dụng và backup kiểm chứng. Chỉ restore dữ liệu khi có kế hoạch phục hồi riêng xử lý được phần phát sinh sau backup.
- Không xóa volume, không chạy down -v, không reset DB hoặc chạy script dọn trên stack chính.

Mỗi báo cáo mốc cần nêu: tệp/schema/API đã thay, số ca đạt/tổng/không chạy, lỗi cũ/mới, dữ liệu so sánh trước/sau, chức năng cũ có thay đổi gì, mode đang bật ở đâu và cách quay lui. Chỉ đánh dấu hoàn thành phạm vi đã kiểm chứng.

## 10. Điều kiện kết thúc toàn bộ kế hoạch

Ba tầng hoạt động xuyên API và FE đã bàn giao; lãnh đạo chỉ định PM theo phạm vi; PM/thành viên thao tác đúng quyền động; root vẫn đầy đủ quyền; không còn route cũ vượt quyền trên dự án đã chuyển; task cũ và báo cáo/đánh giá giữ nguyên; ma trận Phòng ban không bị thay đổi; hồi quy và thử phục hồi đạt. Dự án còn ở Cu hoặc FE chưa chuyển phải được liệt kê, không nhận hoàn tất áp dụng toàn hệ thống.

Thứ tự thực hiện là **0 → A → B → C → D → E → F → G**. Mốc A/B tạo nền quyền nhưng chưa chuyển hàng loạt nghiệp vụ; C/D hoàn thiện BE ba tầng; E bàn giao và xem trước; F kiểm chứng; G mới áp dụng có chọn lọc vào dữ liệu đang dùng.

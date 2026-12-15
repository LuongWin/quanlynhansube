# Rà soát logic cũ và bốn service

Ngày rà soát: 15/12/2026. Bản mới: BE `04fb98e`, FE `6efd194`, nhánh `winlt`. Bản đối chiếu: `src/Backend` ở mốc nền `ban-nen-chay-on` (`4d866f7`). Phần nguyên khối trong repo đã được dọn chú thích; khi cần đối chiếu đúng mã gốc dùng tag nền. Kiểm tra cấu trúc cú pháp xác nhận đợt dọn chú thích không đổi phần xử lý.

## Kết luận và phạm vi

**Giữ nền tảng tách service và các cải thiện về tính nhất quán/bảo mật. Không đưa toàn bộ logic về bản cũ.** Cần xử lý riêng những thay đổi quyền nghiệp vụ, khả năng hoàn tất công việc và tính năng chưa chuyển đủ.

Đã đọc controller, service, phân giải người duyệt/người nhận, xác thực, hợp đồng sự kiện, consumer và các điểm tích hợp FE của bốn nghiệp vụ. Đây là rà soát mã nguồn có đối chiếu các kết quả kiểm thử trước; chưa phải chạy hai hệ thống song song trên cùng bộ dữ liệu và so toàn bộ kết quả. Đợt này không đổi mã nghiệp vụ, database hoặc hạ tầng, không chạy lại bộ thử tạo fixture. Các con số 235/348 trong tài liệu trước là kết quả của các đợt đó, không phải số kiểm tra tương đương cũ–mới mới chạy.

Phân loại trong tài liệu:

- **Giữ:** logic đã kế thừa đúng hoặc cải thiện có căn cứ.
- **Giữ kỹ thuật, bổ sung nghiệp vụ:** kiến trúc đúng nhưng cần xử lý tình huống còn thiếu.
- **Nên điều chỉnh:** khác biệt không bắt buộc bởi tách service, có khả năng làm mất hành vi hợp lệ cũ.
- **Cần chốt quy tắc:** có đánh đổi nghiệp vụ; chưa có căn cứ tự động quay về cũ hoặc giữ mới.

Cập nhật cấu trúc sau rà soát: ba service Nghỉ phép/Dự án/Thông báo đã tách interface service, interface repository, triển khai repository và Unit of Work dùng chung DbContext scoped. Các đề xuất thay đổi quyền/trạng thái trong báo cáo vẫn là nội dung rà soát, chưa tự động áp dụng vào nghiệp vụ.

## 1. Những phần nên giữ

| Mã | Phần đã có | Nhận định |
| --- | --- | --- |
| G01 | Bốn DB, API, SQL login ứng dụng và migration riêng | Giữ. Một SQL Server phát triển chứa bốn DB vẫn đáp ứng sở hữu dữ liệu riêng. Không quay lại JOIN/FK xuyên DB để làm giống bản cũ. |
| G02 | HTTP qua API nguồn, JWT người thao tác và khóa service riêng | Giữ. Nhân sự quyết định hồ sơ/cơ cấu; Dự án quyết định thành viên/quyền dự án. Gateway không công khai `/noi-bo/*`. |
| G03 | HTTP client có timeout 5 giây, lỗi nguồn 503/504 | Giữ. Không dùng dữ liệu mặc định để tiếp tục ghi khi chưa xác nhận được nguồn. Tin dự án gọi Nhân sự rồi Dự án nên tổng thời gian có thể vượt 5 giây; 5 giây là mỗi lời gọi. |
| G04 | Dữ liệu nghiệp vụ, lịch sử và outbox cùng transaction | Giữ. Bản cũ có chỗ SaveChanges trước rồi publish trực tiếp; broker lỗi có thể khiến client nhận lỗi dù dữ liệu đã lưu. Không khôi phục cách này. |
| G05 | Idempotency-Key, fingerprint, unique index và rowversion | Giữ. Bảo vệ retry và tranh chấp giữa nhiều request. Khi sửa quy tắc nghiệp vụ vẫn phải giữ tính nguyên tử và chống trùng này. |
| G06 | Consumer chống trùng theo MaSuKien, inbox/outbox, retry hữu hạn và queue lỗi | Giữ. Đây là điều kiện để giao tiếp ít nhất một lần không tạo nhiều hộp thư cho cùng sự kiện. |
| G07 | PENDING → xác nhận đã lưu hộp thư → COMPLETED | Giữ. Trạng thái gửi độc lập với Chờ xét duyệt/Đã duyệt/Từ chối/Hủy. Mất ACK thì giữ chờ, thử lại cùng sự kiện để lấy kết quả cũ. |
| G08 | Snapshot dữ liệu hiển thị, đọc dữ liệu cũ không cần nguồn online | Giữ hướng thiết kế. Nếu cần cập nhật tên/chức vụ hiện tại thì dùng projection/sự kiện cập nhật, không bắt mọi GET gọi lại Nhân sự. Snapshot hiển thị không được coi là bằng chứng quyền hiện tại. |
| G09 | JWT tại từng API; blacklist hash thống nhất; SignalR kiểm tra hạn và token thu hồi trước khi phát | Giữ. Hash SHA256 trước đây có nơi dùng hex, nơi dùng Base64; thống nhất Base64 sửa bất nhất. SignalR gửi ID sau commit và FE đọc lại qua API có quyền là cải thiện hợp lý. |
| G10 | Kiểm tra quyền đọc dự án riêng tại service, bao gồm thành viên/công việc/báo cáo | Giữ. Bản cũ có endpoint chỉ yêu cầu đăng nhập rồi lấy dữ liệu theo ID, không đầy đủ kiểm tra dự án ở service. Không phục hồi các đường đọc thiếu kiểm soát này. |

Bằng chứng chính: [HTTP Nghỉ phép](../src/DichVu/NghiPhep.Api/HaTang/LienService/NhanSuClient.cs), [HTTP Dự án](../src/DichVu/DuAn.Api/HaTang/LienService/NhanSuClient.cs), [HTTP Thông báo](../src/DichVu/ThongBao.Api/HaTang/LienService/NguoiNhanClient.cs), [consumer Thông báo](../src/DichVu/ThongBao.Api/TiepNhan/LuuThongBaoSuKien.cs), [SignalR](../src/DichVu/ThongBao.Api/TiepNhan/ThongBaoHub.cs), [luồng PENDING và số liệu thử lỗi](LuongNghiPhepThongBao.md).

## 2. Nhân sự và xác thực

Trước đợt dọn chú thích, đã so nội dung sau khi bỏ BOM, dòng trống và khoảng trắng ở đầu/cuối dòng: **XacThucService, PhongBanService, ChucVuService, VaiTroService, CauHinhToChucService, MaHoaService và QuetMaDocDefenderService giống bản nền** theo cách chuẩn hóa đó. Điều này chứng minh phần lớn mã được kế thừa; không chứng minh mọi cấu hình, quyền endpoint hoặc môi trường thực thi đều tương đương.

| Mã | Cũ → mới | Kết luận và tác động |
| --- | --- | --- |
| NS01 | BCrypt, kiểm tra mật khẩu, khóa sau 5 lần sai trong 15 phút, refresh token rotation và OTP được kế thừa | **Giữ.** Không viết lại cơ chế đăng nhập chỉ vì đổi kiến trúc. [XacThucService](../src/DichVu/NhanSu.Api/UngDung/Services/XacThucService.cs). |
| NS02 | Tạo tài khoản và hồ sơ được đưa về một lần lưu cùng outbox | **Giữ.** Tránh tài khoản đã tạo nhưng hồ sơ thất bại. Quy tắc dữ liệu/role vẫn phải đối chiếu riêng. [TaiKhoanService](../src/DichVu/NhanSu.Api/UngDung/Services/TaiKhoanService.cs). |
| NS03 | Admin/Director trước đây có thể bị lọc bởi PhongBanId trong JWT; bản mới chỉ ép phạm vi phòng cho người không phải Admin/Director | **Giữ sửa phạm vi này.** Đúng ý nghĩa quản trị toàn công ty; quản lý phòng vẫn bị giới hạn. [Controller](../src/DichVu/NhanSu.Api/Controllers/NhanSu/NhanVienController.cs). |
| NS04 | Email chào mừng chứa mật khẩu tạm và event chứa mật khẩu được thay bằng event định danh/hộp thư | **Giữ việc bỏ mật khẩu khỏi email/event.** Tuy nhiên mất kênh email không đồng nghĩa đã chuyển đủ chức năng: nếu cần tiếp nhận nhân viên qua email, bổ sung luồng kích hoạt/đặt mật khẩu, không đưa mật khẩu rõ trở lại. [Diff nghiệp vụ ở NhanVienService](../src/DichVu/NhanSu.Api/UngDung/Services/NhanSu/NhanVienService.cs). |
| NS05 | Cookie Development chuyển sang HTTP localhost phù hợp môi trường; ngoài Development vẫn Secure/HttpOnly | **Giữ cho phát triển.** Không dùng cấu hình Docker Development như xác nhận an toàn khi triển khai công khai. JWT từng API vẫn phải tự xác minh, dù sau này thêm JWT tại Gateway. |

### Các vấn đề bảo mật không nên giữ chỉ vì có trong bản cũ

**NS06 – Ưu tiên cao: đọc chi tiết hồ sơ theo ID.** [NhanVienController](../src/DichVu/NhanSu.Api/Controllers/NhanSu/NhanVienController.cs) có Authorize cấp lớp nhưng endpoint chi tiết không kiểm tra người xem là chủ hồ sơ/quản lý trong phạm vi; [LayChiTietNhanVienAsync](../src/DichVu/NhanSu.Api/UngDung/Services/NhanSu/NhanVienService.cs) trả cả CCCD, lương, địa chỉ và thông tin liên hệ, chưa thấy kiểm tra chủ thể tại phương thức này. Tình trạng này được kế thừa từ base. Cần kiểm chứng bằng tài khoản nhân viên đọc ID người khác và bổ sung ma trận quyền/trường dữ liệu nếu tái hiện; không coi việc giữ nguyên mã cũ là đã bảo mật.

**NS07 – Hiệu lực khóa tài khoản/đổi quyền giữa các service.** [SuaTaiKhoanAsync/DoiMatKhauAsync](../src/DichVu/NhanSu.Api/UngDung/Services/TaiKhoanService.cs) xóa cache tài khoản, nhưng xóa cache không sửa các claim role nằm trong JWT đã phát. Các API còn lại chủ yếu kiểm tra JWT + blacklist từng token. Chưa thấy cơ chế thu hồi toàn bộ token theo tài khoản/security version ở luồng sửa này. Có điểm kế thừa từ base, nhưng tách DB làm việc dựa vào dữ liệu/quyền cũ rõ hơn. Cần chốt thời gian có hiệu lực: chờ JWT hết hạn hay vô hiệu hóa ngay. Nếu cần ngay, dùng trạng thái/security version chia sẻ hoặc sự kiện thu hồi; không bắt mọi request đọc trực tiếp DB Nhân sự.

**NS08 – Xóa nhân sự/tài khoản và dữ liệu liên service.** Base có các quan hệ DB; bản mới không còn FK sang đơn, thành viên và công việc. [XoaTaiKhoanAsync](../src/DichVu/NhanSu.Api/UngDung/Services/TaiKhoanService.cs) vẫn xóa hồ sơ/tài khoản. Cần nghiệp vụ nghỉ việc/vô hiệu hóa/giữ định danh lịch sử và bàn giao công việc. Không khắc phục bằng nối lại FK xuyên DB; không mặc định xóa toàn bộ lịch sử ở service khác.

**NS09 – Quét file trong Linux.** [QuetMaDocDefenderService](../src/DichVu/NhanSu.Api/HaTang/QuetMaDocDefenderService.cs) trả thành công nếu không có Windows Defender CLI; trên container Linux điều kiện này có thể xảy ra. [API ảnh](../src/DichVu/NhanSu.Api/Controllers/TaiLenTepController.cs) có kiểm tra extension/magic bytes nhưng không gọi scanner trong luồng đã đọc. Mã giống base không bảo đảm môi trường mới có cùng mức bảo vệ. Cần kiểm kê endpoint nào cần quét và provider phù hợp Linux; chưa sửa hoặc tuyên bố đã quét virus đầy đủ.

## 3. Nghỉ phép

| Mã | Cũ → mới | Kết luận và cách xử lý đề xuất |
| --- | --- | --- |
| NP01 | Ưu tiên quản lý trực tiếp, nếu chưa có thì trưởng phòng | **Giữ.** [Resolver cũ](../src/Backend/HRM.Application/Services/DungChung/XuLyNguoiDuyetQuanLyTrucTiep.cs) và [API nguồn mới](../src/DichVu/NhanSu.Api/Controllers/NoiBoNghiPhepController.cs) cùng thứ tự. Người duyệt ID đã được lưu trong đơn ở bản cũ; không được hiểu nhầm snapshot là tự đổi người được duyệt. |
| NP02 | Bản cũ kiểm tra ngày và trạng thái chờ; bản mới kiểm tra enum, lý do, hồ sơ hoạt động, chặn tự duyệt, chỉ duyệt/từ chối | **Giữ các chặn dữ liệu sai và tự duyệt** theo hướng phân tách người nộp/người xét duyệt. Cũ cho phép một số giá trị trạng thái đi qua phương thức duyệt ngoài Duyệt/Từ chối; không phục hồi khả năng ghi trạng thái tùy ý. [DonTuService mới](../src/DichVu/NghiPhep.Api/UngDung/Services/DonTuService.cs). |
| NP03 | Tên/phòng/chức vụ đọc từ quan hệ hiện tại → snapshot khi nộp | **Giữ kỹ thuật, cần chốt hiển thị.** Lịch sử theo thời điểm nộp là hợp lý. Nếu danh sách cần tên hiện tại, dùng read model cập nhật và giữ riêng snapshot lịch sử; không thay người duyệt đã phân công chỉ vì nhân viên đổi phòng. |
| NP04 | LaQuanLy trước đây xét trưởng phòng + tên chức vụ + vai trò; mới chỉ xét MANAGER/DIRECTOR/ADMIN trong JWT | **Nên điều chỉnh cách suy ra tại Nhân sự.** Trưởng phòng hoặc chức vụ Leader có thể bị hiển thị là nhân viên nếu role chưa đồng bộ. Điều này ảnh hưởng bộ lọc Đơn Nhân viên/Đơn Quản lý trên FE, không phải yêu cầu tách service. Khôi phục ý nghĩa cũ trong API nguồn lúc nộp, rồi lưu snapshot; không gọi Nhân sự mỗi lần đọc đơn. [Cũ](../src/Backend/HRM.Application/Services/CongViec/DonTuService.cs), [mới](../src/DichVu/NhanSu.Api/Controllers/NoiBoNghiPhepController.cs). |
| NP05 | Đơn đã lưu nhưng publish lỗi có thể trả lỗi → đơn + lịch sử + outbox/PENDING lưu nguyên tử | **Giữ mới.** 200 xác nhận đã lưu đơn; trạng thái gửi tra cứu riêng. Không đổi tên PENDING thành Chờ xét duyệt hoặc ngăn người duyệt xử lý một đơn đã lưu chỉ vì chưa có ACK thông báo. |

## 4. Dự án và công việc

| Mã | Cũ → mới | Kết luận và tác động |
| --- | --- | --- |
| DA01 | Danh sách theo thành viên/người tạo/công khai; PM/Lead quản lý, người thường tự giao cho mình | **Giữ luồng kế thừa.** Đã đối chiếu [DuAnService cũ](../src/Backend/HRM.Application/Services/CongViec/DuAnService.cs) với [mới](../src/DichVu/DuAn.Api/UngDung/Services/DuAnService.cs), cùng mô hình public/private cơ bản. |
| DA02 | Đọc thành viên/việc/báo cáo theo ID chưa đủ kiểm tra dự án → kiểm tra tại service cho từng tài nguyên | **Giữ mới.** Đây là cải thiện chống đọc vượt quyền. Dự án công khai vẫn cho Viewer đọc theo quy tắc hiện tại; không mở quyền ghi cho Viewer. |
| DA03 | Ghi trạng thái khá rộng → chỉ Chưa nhận → Đang làm → Đánh giá, quản lý có thể trả Đánh giá → Đang làm, đóng qua endpoint đánh giá | **Giữ chặn vượt bước; cần chốt trạng thái HoanThanh.** Base có HoanThanh riêng và manager có thể ghi qua API trạng thái; bản mới vẫn giữ enum nhưng không có đường ghi tương ứng. FE chi tiết hiện dùng luồng nộp báo cáo/duyệt đóng, vẫn đọc được HoanThanh/DaDong. Nếu HoanThanh là một bước độc lập hợp lệ của nghiệp vụ cũ thì cần bổ sung đường chuyển có kiểm soát; không khôi phục cập nhật trạng thái tùy ý. [Cũ](../src/Backend/HRM.Application/Services/CongViec/GiaoViecService.cs), [mới](../src/DichVu/DuAn.Api/UngDung/Services/CongViecService.cs). |
| DA04 | PM/Lead có thể duyệt việc của mình → bản mới chặn người nhận tự đánh giá | **Cần chốt quy tắc, nghiêng về giữ phân tách người duyệt.** Trường hợp chỉ có một PM tự nhận việc có thể không có người duyệt khác trong dự án; cần đường chỉ định người đánh giá/bàn giao hoặc quản trị khác. Không coi đây chỉ là thay đổi kỹ thuật bắt buộc. |
| DA05 | Chưa chặn theo trạng thái dự án ở các thao tác này → tạo/nhận/nộp báo cáo/duyệt đều bị chặn nếu Tạm dừng/Hoàn thành/Hủy | **Cần điều chỉnh theo loại thao tác.** Chặn tạo/giao thêm việc khi đóng dự án là hợp lý. Chặn cả nộp báo cáo/duyệt phần việc đã làm có thể gây kẹt nếu dự án kết thúc trước khi đóng hết việc. Nên định nghĩa ma trận trạng thái dự án × thao tác thay vì gỡ toàn bộ guard. [Guard mới](../src/DichVu/DuAn.Api/UngDung/Services/CongViecService.cs). |
| DA06 | Có thể gỡ/hạ vai trò người tạo, gỡ người còn việc → chặn người tạo và thành viên còn việc chưa đóng | **Giữ hướng bảo vệ, bổ sung bàn giao.** Bản cũ vốn cho người tạo quyền quản lý ngoài membership nên hạ vai trò không thực sự thu hồi hết quyền. Muốn chuyển chủ dự án phải chuyển cả NguoiTaoId/quyền sở hữu; muốn gỡ người còn việc cần cơ chế chuyển người phụ trách. Chỉ gỡ guard sẽ để lại việc mồ côi. [Mới](../src/DichVu/DuAn.Api/UngDung/Services/DuAnService.cs). |
| DA07 | Người tạo/nhận/được thêm được xác nhận hoạt động qua Nhân sự; đọc việc cũ dùng snapshot | **Giữ kỹ thuật.** Có cửa sổ nhân viên ngừng hoạt động ngay sau lookup; timeout không giải quyết tính nhất quán này. Cần kết hợp NS07/NS08 cho quyền hiện tại và bàn giao, không quay về JOIN xuyên DB. |
| DA08 | Nén GZip báo cáo, danh sách tải nhẹ, chi tiết mới giải nén | **Giữ.** Hai bản đều có hướng này; mới thêm quyền tài nguyên và giới hạn nội dung. Ngày hoàn thành cũ có thể được ghi lúc nộp đánh giá, mới ghi lúc duyệt đóng: cần thống nhất ý nghĩa báo cáo, có thể tách ngày nộp và ngày đóng thay vì đổi ngược tùy tiện. |

## 5. Thông báo

| Mã | Cũ → mới | Kết luận và tác động |
| --- | --- | --- |
| TB01 | Tin thủ công loại người gửi khỏi danh sách nhận → mới có thể bao gồm người gửi | **Nên giữ ý nghĩa cũ cho tin thủ công**, trừ khi chốt có tùy chọn nhận bản sao. Đây không phải điều kiện cần cho RabbitMQ. Nếu sửa, chỉ xử lý trong gửi thủ công sau phân giải người nhận; không lọc toàn bộ consumer vì tin chào mừng/xác nhận tự thao tác có thể cần đến chính người đó. Cần chốt trường hợp chỉ gửi cho chính mình và số người nhận trong lịch sử. [Cũ loại người gửi](../src/Backend/HRM.Application/Services/TruyenThong/ThongBaoChungService.cs), [mới tạo hộp thư](../src/DichVu/ThongBao.Api/UngDung/Services/ThongBaoService.cs). |
| TB02 | HR được gửi toàn công ty/phòng ban → mới chỉ Admin/Director hoặc trưởng phòng đúng phạm vi | **Nên bảo toàn quyền HR nếu tổ chức dùng vai trò này.** Không có lý do kỹ thuật nào buộc bỏ HR. Cần dùng mã role chuẩn và phạm vi rõ ràng, không chỉ khớp tên hiển thị. Seed mặc định không đại diện đầy đủ các role tổ chức có thể thêm. [Resolver cũ](../src/Backend/HRM.Application/Services/DungChung/BoPhanGiaiNguoiNhan.cs), [nguồn mới](../src/DichVu/NhanSu.Api/Controllers/NoiBoThongBaoController.cs). |
| TB03 | Tin dự án: PM hoặc Admin/HR ở resolver cũ → mới cho cả TeamLead/người tạo/Director, nhưng HR không còn ngoại lệ | **Cần chốt bảng quyền riêng của hành động gửi tin.** TeamLead quản lý công việc không tự suy ra được quyền phát thông báo; chiều mở rộng và thu hẹp đều có thật. Giữ Dự án là nơi quyết định quyền, điều chỉnh chính sách tại đó nếu cần. [Cũ](../src/Backend/HRM.Application/Services/DungChung/BoPhanGiaiNguoiNhan.cs), [mới](../src/DichVu/DuAn.Api/Controllers/NoiBoThongBaoController.cs). |
| TB04 | Timeline lấy theo dự án/phòng và quyền hiện tại → mới chỉ tin đã nhận hoặc tự gửi theo snapshot | **Cần chốt bảng tin hay hộp thư lưu trữ.** Mới hạn chế lộ tin ngoài người nhận và đọc được khi nguồn ngắt, nhưng thành viên mới có thể không xem được tin nhóm trước khi vào; người đã rời nhóm vẫn có thể xem tin từng nhận. Nếu cần bảng tin nhóm, bổ sung truy vấn lịch sử nhóm và kiểm tra quyền hiện tại/read model, giữ hộp thư cá nhân hiện có. Không mở lại toàn bộ dữ liệu theo mỗi filter ID. [Cũ](../src/Backend/HRM.Application/Services/TruyenThong/ThongBaoChungService.cs), [mới](../src/DichVu/ThongBao.Api/UngDung/Services/ThongBaoService.cs). |
| TB05 | Dedupe người nhận, đã đọc theo hộp thư của mình, số đếm tại DB, gửi lặp không nhân đôi | **Giữ mới.** Các giới hạn 200 phạm vi/10000 người nhận/100 dòng bảo vệ tài nguyên; cần ghi vào hợp đồng API, chưa phải số đo năng lực hệ thống. |
| TB06 | Một số thông báo/email cũ có tên dự án, tiêu đề việc, điểm và nhận xét → mới gửi nội dung tối thiểu, liên kết về tài nguyên | **Giữ nguyên tắc không đưa mật khẩu/lý do nghỉ/báo cáo nhạy cảm vào event.** Nhưng mức chi tiết người dùng cần xem và kênh email bị giảm phải được ghi nhận. Có thể thêm snapshot nội dung an toàn vào hợp đồng phiên bản mới hoặc tải chi tiết qua API có quyền; SMTP/email hiện chưa được chuyển đầy đủ cho luồng Dự án/chào mừng. |

## 6. Giao tiếp bốn service: giữ gì và bổ sung gì

| Tình huống | Thiết kế hiện tại | Nhận định |
| --- | --- | --- |
| Nhân sự tắt khi nộp đơn/thêm thành viên/giao việc/gửi tin mới | Lookup lỗi 503/504 trước khi ghi nghiệp vụ cần lookup | Giữ. Không lấy hồ sơ giả hoặc ghi một nửa để trả thành công. Quyền đọc cũ không cần quay về Nhân sự mỗi lần. |
| Nhân sự đổi tên/phòng/chức vụ | Snapshot tại Nghỉ phép/Dự án chưa tự cập nhật toàn bộ | Giữ lịch sử theo thời điểm; nếu cần thông tin hiện tại, bổ sung consumer cập nhật projection có version. Không đồng bộ bằng sao chép cả entity/DbContext. |
| Nhân sự khóa/xóa người dùng hoặc đổi quyền | JWT/role cũ còn phụ thuộc hạn token và các cơ chế thu hồi hiện có | Bổ sung chính sách hiệu lực và sự kiện/security version theo NS07/NS08. Đây là vấn đề quyền hiện tại, không thể giải bằng snapshot tên. |
| RabbitMQ hoặc consumer ngắt | Outbox/queue giữ sự kiện; Nghỉ phép PENDING đến khi nhận ACK | Giữ; đã có bằng chứng thử lỗi trong đợt trước. Không hủy đơn đã lưu chỉ vì tin chưa được phát. |
| Thông báo đã lưu nhưng mất ACK | Phát lại cùng MaSuKien; trả kết quả hộp thư cũ, ACK lại | Giữ. Không tạo mã sự kiện mới cho mỗi lần retry và không đặt COMPLETED chỉ vì publisher gửi xong. |
| Đơn được duyệt/hủy trước khi tin tạo đơn được xử lý | Mỗi thay đổi có MaSuKien và tiến trình riêng; thời điểm gốc được giữ | Giữ sự kiện lịch sử độc lập. Nhấp tin phải tải trạng thái đơn hiện tại; không dùng trạng thái trong tin cũ để cho phép duyệt lại. |
| Thông báo hết hạn retry/hợp đồng sai | Queue lỗi, tiến trình có thể còn PENDING | Giữ DLQ và trạng thái chưa biết; cần hướng dẫn quan sát, xử lý lỗi và phát lại đúng sự kiện. Không tự đánh dấu hoàn tất để làm sạch dashboard. |
| Nhiều instance Thông báo | Hộp thư bền; bảng kết nối SignalR ở bộ nhớ một instance | Chưa coi là đã hỗ trợ scale-out. Cần backplane/cơ chế fan-out giữa instance; không đổi hộp thư SQL thành bộ đếm SignalR. |
| JWT và broker | Chung hệ JWT, tài khoản broker dùng trong stack phát triển | Nội bộ đáng tin trong phạm vi hiện tại; production cần phân quyền publisher/consumer, tách secret và kế hoạch rotation. Không kết luận mọi publisher đều đáng tin chỉ vì payload đúng kiểu. |

## 7. Thứ tự xử lý đề xuất

1. **Kiểm chứng và khóa quyền nhạy cảm trước:** NS06 đọc hồ sơ người khác; NS07 khóa/đổi quyền với token đã phát. Đây là rà soát bảo mật thực tế, không phải yêu cầu giữ nguyên hành vi cũ.
2. **Sửa các lệch nghiệp vụ rõ và ít tranh cãi:** NP04 phân loại quản lý; TB02 giữ quyền HR khi có role; TB01 người gửi trong tin thủ công, sau khi định nghĩa rõ case tự gửi.
3. **Chốt ma trận trước khi sửa:** DA03 HoanThanh, DA04 người đánh giá khác, DA05 dự án đóng/tạm dừng, DA06 bàn giao, TB03 quyền TeamLead/HR, TB04 lịch sử nhóm. Không bật lại toàn bộ quyền/trạng thái cũ để vượt test.
4. **Bù phần môi trường/tính năng còn thiếu:** NS09 file scanner Linux, NS04/TB06 email/kích hoạt, hiển thị tên hiện tại nếu cần. Giữ event tối thiểu và API có quyền.
5. **Kiểm thử tương đương từng trường hợp đã chốt, rồi hồi quy luồng liên service.** Việc thay policy ở Nhân sự/Dự án phải được kiểm tra cả từ API công khai và từ yêu cầu gửi Thông báo qua nguồn; không chỉ sửa nút FE.

## 8. Ma trận kiểm chứng bổ sung cần chạy khi xử lý

Các ca dưới đây là kế hoạch bổ sung, **chưa được chạy trong đợt rà soát này**.

| Nhóm | Ca kiểm tra bắt buộc |
| --- | --- |
| NS06 | Nhân viên A đọc hồ sơ B cùng/khác phòng; quản lý đọc đúng/ngoài phòng; tự đọc; admin; kiểm tra trường CCCD/lương trong response. |
| NS07 | Khóa tài khoản, hạ role, đổi/reset mật khẩu, xóa hồ sơ khi đang giữ JWT/cookie/SignalR; kiểm tra cả bốn API và thời điểm có hiệu lực. |
| NS09 | Upload ảnh hợp lệ/giả extension/magic bytes sai; kiểm tra scanner thực sự có chạy trong Linux; provider không tồn tại không được giả làm kết quả quét sạch. |
| NP04 | Trưởng phòng có role nhân viên, chức vụ Leader chưa có MANAGER, MANAGER không là trưởng phòng; kiểm tra bộ lọc FE và snapshot sau chuyển chức vụ. |
| DA03–06 | PM tự nhận việc; dự án chỉ có một người; admin khác duyệt; dự án tạm dừng/đóng khi còn việc; gỡ người còn việc; chuyển chủ; HoanThanh và DaDong theo quy tắc đã chốt. |
| TB01–03 | HR/PM/Lead/Director/nhân viên thường gửi từng loại phạm vi; gửi nhiều dự án, có một dự án ngoài quyền; người gửi thuộc nhóm, chỉ gửi cho mình, nhóm rỗng; số người nhận và số chưa đọc. |
| TB04 | Vào nhóm sau khi có tin, rời nhóm rồi đọc tin cũ, chuyển phòng; đối chiếu hộp thư cá nhân với bảng tin nhóm theo chính sách được chọn. |
| Liên service | Mỗi ca thay quyền/người nhận chạy thêm nguồn down, timeout, broker down, phát lại khác MessageId cùng MaSuKien, mất ACK và hai thao tác đồng thời; không có dữ liệu lưu dở/hộp thư trùng. |

## Kết quả của đợt rà soát

Giữ các cải thiện giao tiếp liên service và kiểm soát tài nguyên đã có căn cứ. Những khác biệt làm thay đổi quyền hoặc khả năng hoàn tất quy trình được tách thành quyết định nghiệp vụ, có mã và vị trí nguồn để xử lý tiếp. Chỉ thêm tài liệu rà soát; không tự động phục hồi logic cũ, không thay policy và không push mã mới trong đợt này.

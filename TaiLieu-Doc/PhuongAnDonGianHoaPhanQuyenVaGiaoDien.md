# Phương án đơn giản hóa phân quyền và giao diện

Ngày 16/12/2026. Bản đề xuất để trao đổi, chưa triển khai. Trong lượt lập phương án chỉ bổ sung tài liệu này, chưa sửa code, dữ liệu, cấu hình quyền hoặc giao diện đang chạy.

## 1. Mục tiêu và căn cứ

Mục tiêu là giúp người dùng trả lời được ba câu hỏi ngay tại nơi làm việc.

- Tôi đang làm việc trong phòng ban hoặc dự án nào.
- Tôi được làm gì ở đây và quyền đó đến từ đâu.
- Tôi cần bấm gì để hoàn thành bước tiếp theo.

Căn cứ gồm các thao tác kiểm thử thủ công đã thực hiện, danh mục quyền hiện tại, cách tính quyền trong `BoKiemQuyenDuAn`, các luồng công việc hiện có và hai tài liệu ADR về quyền hệ thống/quyền nội bộ dự án. Đợt kiểm thử trước bị dừng khi còn một số ca chưa hoàn tất, nên các vấn đề cần tái hiện được phân biệt với các quy tắc đã đọc trong source. Tài liệu này chưa phải xác nhận mọi nghiệp vụ của bản triển khai đã đạt kiểm thử.

Những điểm gây rối đã quan sát được gồm chức vụ chưa gán vai trò nhưng giao diện không giải thích rõ hệ quả, nhiều màn chứa các tên quyền gần giống nhau, thiếu cách tra cứu quyền thực tế theo người và tài nguyên, nhãn trạng thái tài khoản gây hiểu nhầm và nút Tạo thông báo chưa mở form trong lần thử.

## 2. Các nghiệp vụ giữ nguyên

| Nội dung | Quy tắc phải giữ |
|---|---|
| Vai trò hệ thống | ADMIN, DIRECTOR, MANAGER, USER tiếp tục tồn tại và giữ cấu hình đang lưu |
| Admin gốc | Giữ cơ chế bảo vệ khỏi khóa, xóa, hạ quyền. Quyền gốc không bị thu hồi qua ma trận ADMIN thường |
| Chức vụ | Giữ liên kết chức vụ với vai trò và cách đồng bộ tài khoản hiện có. Không suy đoán quyền chỉ từ tên chức vụ |
| Nhiều vai trò | Giữ hợp quyền của các vai trò hoạt động. Bỏ một nguồn quyền có thể vẫn còn quyền từ nguồn khác |
| Phạm vi | Giữ toàn doanh nghiệp, phòng phụ trách, dự án tham gia/công khai và điều kiện áp dụng của từng hành động |
| Nhân sự phòng ban | Giữ quyền Xem nhân sự riêng và điều kiện trưởng phòng thực sự phụ trách. Xem phòng không tự cấp xem hồ sơ |
| Vai trò dự án | Giữ PM, TeamLead, Member, QA, BA. Một người có thể mang vai trò khác nhau ở từng dự án |
| Quyền dự án | Giữ hợp quyền từ hệ thống và vai trò nội bộ theo đúng phạm vi. MANAGER có quyền hệ thống phù hợp vẫn có thể quản lý dự án trong phòng phụ trách dù không là PM |
| Dự án công khai | Giữ quyền đọc theo phạm vi được cấp. Tính công khai không tự cấp quyền ghi hoặc tham gia |
| Tạo dự án | Giữ phòng chủ trì, ngoại lệ toàn công ty theo phạm vi, danh sách PM và khả năng có nhiều PM đang được hỗ trợ |
| Giai đoạn | Giữ ngày hạn, trạng thái, điều kiện đóng/mở lại, lý do mở lại và quy tắc không xóa giai đoạn đang có công việc |
| Công việc | Giữ người giao, người nhận, phạm vi, trạng thái, báo cáo, điểm, nhận xét, chuyển giai đoạn và lịch sử |
| Phê duyệt | Giữ chống tự duyệt, quyền người thực hiện/người đánh giá và điều kiện nghiệp vụ kể cả với người có quyền quản trị |
| Nội dung và tệp | Giữ mô tả, đính kèm, kiểm tra tệp, thông báo và lịch sử. Có thể thu gọn phần nhập ít dùng trên giao diện |
| Đơn từ và nghiệp vụ khác | Giữ vai trò, phạm vi và quy trình đang áp dụng. Việc gom menu không thay đổi quy tắc của các module này |
| Lưu và đồng bộ quyền | Giữ kiểm phiên bản, chặn ghi đè, cơ chế đồng bộ và việc không tự gửi lại lệnh ghi sau lỗi quyền |

Không bổ sung cơ chế “từ chối tuyệt đối” mới, không chuyển hợp quyền thành giao quyền, không áp quy tắc chỉ PM được quản lý mọi trường hợp và không gộp QA/BA chỉ vì mẫu hiện tại giống Member.

## 3. Bố cục điều hướng đề xuất

Thanh bên hiển thị các mục chính theo quyền thực tế.

| Mục | Nội dung |
|---|---|
| Tổng quan | Việc cần làm, việc chờ xử lý và thông báo trong phạm vi của người dùng |
| Công việc | Một điểm vào cho Việc của tôi, Việc tôi giao và Chờ tôi duyệt |
| Dự án | Danh sách dự án được xem, mở chi tiết để làm việc với giai đoạn và thành viên |
| Đơn từ | Giữ các luồng tạo, hủy, duyệt đang có |
| Tổ chức | Nhân sự, Phòng ban, Chức vụ theo quyền được cấp |
| Thông báo | Hộp thư của người dùng và các chức năng gửi hợp lệ |
| Quản trị | Quyền truy cập và cấu hình quản trị. Chỉ người có quyền tương ứng thấy được |

Danh sách từng dự án trên thanh bên chuyển thành phần mở rộng có thể thu gọn. Người dùng vẫn tìm và mở dự án nhanh từ danh sách Dự án. Các đường dẫn cũ được giữ hoặc chuyển tiếp tương thích để thông báo và liên kết đã lưu vẫn mở đúng tài nguyên.

Nhân viên mặc định vào Việc của tôi. Người có quyền giao/duyệt thấy thêm các góc nhìn tương ứng trong cùng màn Công việc. Việc hiển thị không chỉ căn cứ tên vai trò hệ thống, vì USER có thể làm PM ở một dự án.

Ở cửa sổ hẹp, thu gọn thanh bên và đưa các tab ít dùng vào danh sách mở rộng. Nút Lưu, Hủy và hành động chính luôn dễ tìm, không phải cuộn hết danh sách quyền mới thấy. Nhãn, trạng thái và thông báo phải đọc được khi biểu tượng không tải.

## 4. Luồng nhân sự và quyền truy cập

### 4.1. Tạo nhân viên tại một nơi

Form tạo nhân viên chia thành hai phần liên tiếp trên cùng màn.

1. Hồ sơ và đơn vị công tác, gồm thông tin đang có, phòng ban và chức vụ.
2. Quyền truy cập dự kiến, gồm vai trò nhận từ chức vụ, phạm vi và các chức năng chính sẽ dùng được.

Ví dụ phần tóm tắt hiển thị “Vai trò hệ thống MANAGER, nhận từ chức vụ Trưởng phòng” và “Phạm vi nhân sự cần có phân công trưởng phòng phù hợp”. Có liên kết đến cấu hình chức vụ khi người quản trị cần chỉnh quan hệ đó.

Nếu chức vụ chưa gán vai trò, hiển thị cảnh báo rõ trước khi tạo. Vẫn giữ lựa chọn chưa cấp vai trò khi nghiệp vụ hiện có cho phép. Tài khoản được kích hoạt không đồng nghĩa đã được cấp quyền nghiệp vụ. Không tự gán USER, MANAGER hoặc DIRECTOR cho dữ liệu cũ theo tên chức vụ. Một đề xuất mặc định cho tài khoản mới phải được người quản trị nhìn thấy và xác nhận trong form.

Không thêm cơ chế cấp quyền cá nhân đặc biệt mới trong đợt đơn giản hóa. Nếu tài khoản hiện có nhiều nguồn vai trò, phần tóm tắt phải hiển thị đầy đủ các nguồn đang có.

### 4.2. Phân công trưởng phòng

Giữ lựa chọn phân công trong màn Phòng ban và hiển thị ngay trong hồ sơ người được phân công. Trường chọn người có mô tả quyền hệ thống hiện tại để phát hiện tình huống có chức danh hoặc quan hệ quản lý nhưng thiếu quyền thao tác.

Nếu phân công người chưa có quyền cần thiết, giải thích hệ quả và dẫn tới chức năng quản trị hợp lệ. Chỉ thay đổi quyền khi người có thẩm quyền xác nhận thay đổi đó. Mọi việc gán lại chức vụ/quan hệ quản lý vẫn tuân theo quy tắc đồng bộ hiện có và có phần xem trước tác động.

Cho phép tạo phòng chưa có trưởng phòng, bổ sung sau. Không buộc người dùng phải thực hiện một trình tự khởi tạo mới nếu dữ liệu của họ đã có.

### 4.3. Xem một người được làm gì

Hồ sơ nhân sự có mục Quyền truy cập, chỉ người đủ thẩm quyền xem được. Phần này gồm vai trò hệ thống, nguồn từ chức vụ, phòng phụ trách, vai trò ở từng dự án và trạng thái áp dụng quyền.

Có thao tác Tra cứu quyền để chọn tài nguyên và hành động. Kết quả trả lời cụ thể, ví dụ “Được giao việc trong dự án A nhờ vai trò PM” hoặc “Không xem được nhân sự phòng B vì chỉ phụ trách phòng A”. Nếu có nhiều nguồn cùng cho phép, liệt kê tất cả để người quản trị hiểu vì sao bỏ một quyền chưa làm mất quyền thực tế.

Tra cứu này hiển thị quyền thực tế mà không đăng nhập thay tài khoản và không tạo chức năng giả mạo danh tính. Người dùng tự xem lý do quyền của mình chỉ được thấy thông tin tài nguyên họ được phép biết.

## 5. Tổ chức lại màn Quyền truy cập

Màn quản trị có ba phần, phục vụ ba công việc rõ ràng.

| Phần | Cách dùng |
|---|---|
| Người dùng | Tìm người, xem các nguồn vai trò và tra cứu quyền theo tài nguyên |
| Vai trò hệ thống | Bốn thẻ ADMIN, DIRECTOR, MANAGER, USER, xem mô tả phạm vi và nhóm quyền |
| Vai trò trong dự án | Năm thẻ PM, TeamLead, Member, QA, BA, xem mẫu và phạm vi áp dụng |

Trong Vai trò hệ thống, đưa 6 quyền Phòng ban và các nhóm quyền Dự án/Công việc vào cùng chi tiết của vai trò, giữ ranh giới từng module. Người quản trị không phải chọn lại cùng một vai trò ở nhiều màn để hiểu cấu hình. Bản thân các nguồn dữ liệu và service sở hữu quyền vẫn giữ như hiện tại.

Mỗi thẻ hiển thị tóm tắt bằng nghiệp vụ và nút Chỉnh quyền chi tiết. Ví dụ thẻ MANAGER mô tả phạm vi phòng phụ trách và danh sách nhóm thao tác đang bật. Tóm tắt được tính từ cấu hình đang lưu, không viết cố định rằng mọi MANAGER luôn có các quyền giống nhau.

Trong phần chi tiết, giữ đầy đủ từng quyền và điều kiện phụ thuộc. Những nút chọn nhanh chỉ chỉnh bản nháp theo một danh sách quyền được hiển thị trước. Không lưu tự động và không biến nhiều quyền độc lập thành một quyền mới trong backend.

Một lần bấm Lưu không được báo thành công chung nếu chỉ một trong hai nguồn quyền đã lưu. Giao diện đánh dấu riêng phần đã lưu, phần lỗi và cấu hình đang có hiệu lực. Giữ kiểm phiên bản riêng theo API hiện tại, không tạo cảm giác có giao dịch nguyên tử giữa các service khi chưa có cơ chế đó.

### 5.1. Xem trước khi lưu

Phần xác nhận thay đổi hiển thị các quyền thêm/bỏ, phạm vi thay đổi và đối tượng chịu tác động. Số người/dự án chỉ được hiển thị khi đã tính được. Không dùng con số ước lượng như kết quả chắc chắn.

Nếu bỏ Xem, giải thích rõ các quyền phụ thuộc sẽ bị bỏ. Nếu thu hồi toàn bộ, giữ xác nhận đang có. Nếu người dùng còn quyền từ nguồn khác, cảnh báo rằng thao tác bỏ này chưa làm mất quyền thực tế. Không thêm yêu cầu nhập lý do bắt buộc cho mọi lần lưu nếu nghiệp vụ hiện tại không yêu cầu.

### 5.2. Mẫu quyền dự án và đồng bộ

Thay hai thao tác khó liên hệ “Lưu mẫu quyền” và “Đồng bộ toàn bộ dự án” bằng một luồng có giải thích tác động.

- Lưu mẫu cho dự án tạo mới, giữ cách áp dụng mặc định hiện tại.
- Lưu mẫu và áp dụng cho các dự án đang hoạt động, thực hiện đúng phạm vi đồng bộ hiện có sau khi xác nhận tác động.

Không tự áp mẫu mới lên dự án đang chạy khi người dùng chỉ muốn lưu mẫu. Không bổ sung đồng bộ chọn từng dự án nếu nghiệp vụ/API hiện tại chưa hỗ trợ. Giữ khả năng thử lại đồng bộ bị lỗi, với trạng thái và mã phiên bản để đối soát.

Trạng thái hiển thị phân biệt Đã lưu, Đang đồng bộ, Đã xác nhận áp dụng và Đồng bộ lỗi. Giao diện không báo quyền đã áp dụng chỉ vì đã đưa sự kiện vào hàng đợi. Khi cấu hình lỗi hoặc chưa xác định, không tự cấp quyền trên giao diện.

### 5.3. Xung đột và hoàn tác

Giữ bản nháp khi có thể, chỉ rõ cấu hình đã được người khác sửa, cho tải bản mới rồi chọn lại thay đổi. Không tự lưu đè hoặc tự gửi lại lệnh ghi. Hoàn tác vẫn khôi phục bản vừa đọc. Lịch sử cho biết ai sửa, sửa quyền nào và thời điểm áp dụng. Không thay lịch sử nghiệp vụ bằng thông báo giao diện tạm thời.

## 6. Luồng Dự án và thành viên

### 6.1. Tạo dự án

Một form có phần chính gồm tên, phòng chủ trì/phạm vi toàn công ty, thời hạn và danh sách PM. Mô tả dài và tệp đính kèm được thu gọn để mở khi cần. Chỉ hiển thị lựa chọn toàn công ty cho người có quyền phù hợp.

Sau khi lưu, mở chi tiết dự án với các gợi ý theo dữ liệu đang có, chẳng hạn thêm thành viên hoặc tạo giai đoạn. Đây là gợi ý có thể bỏ qua, không phải một quy trình bắt buộc mới. Người tạo không tự được mô tả là PM nếu dữ liệu thành viên không xác nhận điều đó. Giữ hỗ trợ nhiều PM.

### 6.2. Chi tiết dự án

Giữ các nhóm thông tin nhưng đưa việc thường dùng lên trước.

- Công việc và giai đoạn là vùng làm việc chính.
- Thành viên dùng để thêm người và chọn vai trò tại đúng dự án.
- Thông tin chung gồm mô tả, đơn vị chủ trì, ngày hạn và trạng thái.
- Thông báo và lịch sử vẫn truy cập được khi có quyền.

Ở đầu trang hiển thị vai trò thực tế trong dự án và phạm vi quản lý hệ thống liên quan. Ví dụ “PM trong dự án này” hoặc “Quản lý qua phòng phụ trách”. Người có quyền từ cấp hệ thống vẫn thao tác được theo cấu hình, không bị giao diện ép phải nhận vai trò PM.

### 6.3. Thêm người và đổi vai trò

Thêm thành viên và chọn PM/TeamLead/Member/QA/BA trong một hộp thoại. Bên cạnh vai trò có tóm tắt quyền hiện tại, được tính từ mẫu đang áp dụng. Giữ nguyên các quyền khác biệt giữa Giao việc, Quản lý thành viên và Chỉ định PM.

Khi đổi vai trò, cho xem phần quyền tăng/giảm trong đúng dự án này và nhắc quyền hệ thống vẫn có thể tiếp tục cho phép thao tác. Các dự án khác của cùng người không bị thay vai trò. Khi gỡ thành viên hoặc đổi PM, giữ các kiểm tra công việc phụ thuộc và tính hợp lệ đang có.

## 7. Một màn Công việc, đủ các luồng xử lý

### 7.1. Các góc nhìn

Mặc định mở Việc của tôi. Người đủ quyền thấy thêm Việc tôi giao và Chờ tôi duyệt. Các góc nhìn này lọc theo quyền thực tế trên từng tài nguyên. Một người có thể là PM ở A, Member ở B và không có quyền ở C.

Giữ bộ lọc dự án, giai đoạn, nguồn việc, trạng thái, người thực hiện và các bộ lọc nghiệp vụ hiện tại. Giữ danh sách/Kanban và thống kê đầy đủ trước phân trang. Bảng chọn bộ lọc nâng cao có thể thu gọn, không bỏ các điều kiện lọc.

### 7.2. Tạo và giao việc

Hai hành động dễ hiểu là Tạo việc cho tôi và Giao việc, chỉ xuất hiện khi người gọi có quyền tương ứng.

Form nhận sẵn dự án/giai đoạn khi mở từ dự án. Khi mở từ màn Công việc, người dùng chọn bối cảnh hợp lệ. Người nhận chỉ hiện trong phạm vi được phép, còn luồng tự tạo khóa người nhận là chính người tạo như hiện tại.

Trước khi lưu có một dòng mô tả cách hoàn tất. Đây là thông tin được tính từ nghiệp vụ của việc sẽ tạo, không phải quyền lựa chọn tùy ý để bỏ qua duyệt.

| Loại việc | Luồng giữ nguyên | Thông tin hiển thị trước khi lưu |
|---|---|---|
| Việc cá nhân ngoài dự án có cờ tự hoàn tất | Người thực hiện được tự hoàn tất theo điều kiện hiện tại | Có thể tự hoàn tất |
| Việc ngoài dự án được giao theo luồng quản lý | Nhận việc, nộp báo cáo, người có quyền khác duyệt/đóng | Cần người có quyền đánh giá duyệt |
| Việc thuộc dự án, kể cả tự tạo cho mình | Có giai đoạn hợp lệ, nhận việc, nộp báo cáo và duyệt độc lập | Cần duyệt trong phạm vi dự án |

Không suy ra rằng mọi việc ngoài dự án đều được tự đóng. Không suy ra rằng PM tự giao cho mình được tự duyệt. Điều kiện và cờ nghiệp vụ đã lưu quyết định hành động hợp lệ.

### 7.3. Chi tiết việc và hành động tiếp theo

Chi tiết việc tập trung tại một khung gồm người giao/nhận, bối cảnh, thời hạn, mô tả/tệp, lịch sử và vùng hành động. Khi đang Chờ nhận, người nhận thấy Nhận việc. Khi Đang làm, người nhận thấy Nộp báo cáo. Khi Chờ duyệt, người có quyền khác thấy Duyệt hoặc Yêu cầu làm lại.

Giữ báo cáo bắt buộc, lý do trả lại, điểm 1–5, nhận xét và quy tắc không tự duyệt. Cách hiển thị thống nhất nhãn trạng thái, nhưng không sửa hoặc gộp giá trị trạng thái đã lưu và không làm mất trạng thái cũ còn cần đọc/lọc.

## 8. Giải thích quyền và phản hồi thao tác

| Tình huống | Cách thể hiện |
|---|---|
| Không có quyền đối với chức năng/tài nguyên | Ẩn hành động không được phép. Truy cập URL trực tiếp vẫn được xử lý rõ ràng bằng kiểm quyền server |
| Có quyền nhưng trạng thái chưa phù hợp | Giữ hành động có ngữ cảnh ở trạng thái vô hiệu và giải thích điều kiện cần đạt |
| Tự duyệt việc của mình | Nêu rõ phải có người khác đủ quyền đánh giá. Không gợi ý admin bỏ qua quy tắc |
| Chức vụ chưa gán vai trò | Cảnh báo tại form nhân sự và danh mục chức vụ, nêu rõ tài khoản hoạt động chưa đồng nghĩa có quyền nghiệp vụ |
| Một nguồn quyền vừa bị gỡ nhưng người vẫn thao tác được | Hiển thị nguồn quyền còn lại trong Tra cứu quyền |
| Tài khoản hoạt động/khóa | Dùng một cách ánh xạ trạng thái nhất quán ở danh sách, hồ sơ, form sửa và header |
| Lưu thất bại | Giữ dữ liệu nhập phù hợp, chỉ rõ phần thất bại, không báo thành công chung |
| Quyền vừa bị thu hồi | Cập nhật hành động/menu. Server kiểm tra lại từng request, không gửi lại lệnh ghi bị từ chối |
| Đang tải quyền hoặc đồng bộ | Hiển thị trạng thái đang xác định. Không dùng nhãn sai như Khóa để thay cho dữ liệu chưa tải |
| Nút Tạo thông báo không mở form | Tái hiện để xác định nguyên nhân, sau đó kiểm tra đường mở form và phản hồi. Chưa kết luận nguyên nhân từ lần thử trước |

Phần giải thích không tiết lộ tên/nội dung của tài nguyên mà người dùng chưa được phép biết. Không dựa vào việc ẩn nút để bảo vệ API.

## 9. Bảng đối chiếu bảo toàn chức năng

| Chức năng hiện có | Nơi dùng trong phương án mới |
|---|---|
| Ma trận 6 quyền Phòng ban | Vai trò hệ thống, nhóm Phòng ban, chi tiết nâng cao |
| Ma trận 23 quyền Dự án/Công việc theo vai trò hệ thống | Vai trò hệ thống, các nhóm nghiệp vụ tương ứng |
| Mẫu 21 quyền nội bộ dự án | Vai trò trong dự án, giữ năm mẫu độc lập |
| Chức vụ và vai trò nhận từ chức vụ | Hồ sơ nhân sự và cấu hình Chức vụ, có phần xem trước |
| Phân công trưởng phòng, phạm vi nhân sự | Phòng ban và mục Quyền truy cập của nhân sự |
| Tạo dự án, PM, thành viên và phạm vi công khai | Dự án và tab Thành viên |
| Tạo/sửa/xóa/đóng/mở lại giai đoạn | Vùng Công việc và giai đoạn của đúng dự án |
| Giao việc, tự tạo, nhận, báo cáo, trả lại, chấm điểm, đóng | Một màn Công việc và khung chi tiết việc |
| Chuyển giai đoạn, kiểm ngày và trạng thái | Hành động của việc trong dự án, giữ kiểm tra hiện tại |
| Gửi/xem thông báo, tệp và nhật ký | Giữ chức năng theo quyền. Phần ít dùng được thu gọn hoặc đặt trong tab tương ứng |
| Lưu mẫu, đồng bộ dự án đang chạy | Một luồng lưu có lựa chọn phạm vi tác động rõ ràng |
| Xung đột và lịch sử thay đổi quyền | Phản hồi lưu, tải lại quyền, lịch sử ở màn quản trị |
| Nhân sự, nhập/xuất và nghiệp vụ đang có khác | Giữ chức năng tại module hiện tại. Việc đổi điều hướng không loại bỏ thao tác |

## 10. Trình tự triển khai đề xuất sau khi chốt phương án

1. Chuẩn hóa thuật ngữ và phản hồi. Làm rõ vai trò, chức vụ, trạng thái, quyền chưa gán. Tái hiện các lỗi đã ghi nhận. Đối chiếu bản source với bộ image thực sự đang chạy trước khi triển khai.
2. Bổ sung xem trước và tra cứu quyền. Lập bảng ánh xạ mọi hành động hiện có sang vị trí giao diện mới, dùng nguồn quyết định quyền của backend thay vì viết lại công thức ở frontend.
3. Gom điều hướng và màn công việc. Giữ URL tương thích, thống kê, bộ lọc, dữ liệu và luồng riêng của từng loại việc. Chưa đổi mặc định cấu hình quyền.
4. Tổ chức lại màn quản trị. Giữ API/quyền sở hữu dữ liệu của từng service, lưu theo phiên bản và thể hiện đồng bộ đúng trạng thái. Không gom database hoặc service để giải quyết vấn đề bố cục giao diện.
5. Kiểm thử hồi quy bằng các tài khoản và cùng dữ liệu trước/sau. Có kế hoạch hoàn nguyên giao diện khi cần. Các thay đổi quyền có chủ đích được ghi nhận riêng, không bị bản triển khai tự đặt lại.

Mỗi bước có thể bàn giao độc lập và chỉ chuyển tiếp khi các ca trong phạm vi bước đó đạt. Không tự gán lại vai trò, đặt lại mẫu quyền hay xóa dữ liệu hiện có khi đổi giao diện.

## 11. Tiêu chí nghiệm thu

- Tạo nhân viên và nhìn được quyền dự kiến ngay trong một luồng, không cần đi qua màn Phân quyền nếu cấu hình chức vụ đã đúng.
- Tài khoản chưa gán vai trò được giải thích rõ, không bị nâng quyền tự động theo tên chức vụ.
- Tìm một người và một tài nguyên là giải thích được nguồn quyền cho phép hoặc điều kiện đang chặn.
- PM có thể xử lý dự án của mình. Cùng người đó vẫn bị chặn đúng ở dự án ngoài phạm vi.
- MANAGER vẫn xem đúng nhân sự và quản lý đúng dự án theo cấu hình/phòng phụ trách. DIRECTOR và ADMIN thường giữ đúng giới hạn đang có.
- Member, QA, BA, TeamLead và PM giữ đầy đủ sự khác nhau theo mẫu đã lưu. Giao diện không cố định lại các mẫu mặc định.
- Việc tự hoàn tất, việc ngoài dự án cần duyệt và việc dự án đều chạy đúng. Không phát sinh tự duyệt do gom màn.
- Lưu đồng thời không ghi đè, thu hồi quyền có hiệu lực đúng cơ chế hiện có, người có nhiều nguồn quyền được giải thích đúng.
- Admin gốc vẫn được bảo vệ, thao tác nghiệp vụ vẫn chịu ràng buộc của server.
- Mọi mục trong bảng đối chiếu chức năng có ca hồi quy trước/sau, bao gồm tệp, thông báo, lịch sử, số liệu, trạng thái và dữ liệu cũ.

Khuyến nghị chốt trước bố cục, tên gọi, vị trí hành động và cách giải thích quyền trong tài liệu này. Các thay đổi về người nào được thêm/bớt quyền là quyết định nghiệp vụ riêng, cần đối chiếu tác động trước khi thực hiện.


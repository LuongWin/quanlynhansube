## 1 Tổng quan đề tài

### 1 1 Tên đề tài và định hướng

Tên đề tài được đề xuất là Xây dựng hệ thống quản lý nhân sự và công việc theo kiến trúc microservices. Hệ thống hướng đến việc hỗ trợ một doanh nghiệp quản lý hồ sơ nhân viên, giải quyết yêu cầu nghỉ phép và tổ chức công việc theo dự án trên cùng một môi trường làm việc.

Trong phạm vi học phần, nhóm lựa chọn bốn nghiệp vụ: Nhân sự và cơ cấu tổ chức, Nghỉ phép, Dự án và công việc, Thông báo nội bộ. Mỗi nghiệp vụ dự kiến được xây dựng thành một service có trách nhiệm, API và dữ liệu riêng. Người sử dụng truy cập hệ thống qua giao diện web; API Gateway tiếp nhận yêu cầu và chuyển tới service phù hợp.

### 1 2 Lý do lựa chọn đề tài

Các hoạt động nhân sự và công việc có mối liên hệ rõ ràng. Một nhân viên thuộc phòng ban, đảm nhiệm chức vụ và có thể tham gia nhiều dự án. Trong quá trình làm việc, nhân viên được giao nhiệm vụ, cập nhật tiến độ và phát sinh nhu cầu nghỉ phép. Người quản lý cần nắm được các thông tin này để phân công và xử lý yêu cầu đúng thẩm quyền.

Đề tài có thể mô phỏng bằng những tình huống cụ thể như tiếp nhận một nhân viên mới, phân nhân viên vào dự án, giao nhiệm vụ và phê duyệt một đơn nghỉ. Nhờ đó, nhóm có thể trình bày được dữ liệu đầu vào, điều kiện thực hiện, kết quả mong đợi và các quy tắc nghiệp vụ, đồng thời xây dựng kịch bản minh họa dễ theo dõi.

### 1 3 Sự phù hợp với học phần

Nhóm gồm 4 thành viên lựa chọn 4 service nghiệp vụ, mỗi thành viên phụ trách một service và cùng phối hợp tích hợp hệ thống. Phương án đáp ứng yêu cầu phân rã nghiệp vụ của học phần, chưa tính API Gateway. Đề tài tạo điều kiện nghiên cứu API REST, quyền sở hữu dữ liệu, giao tiếp liên service, triển khai container và xử lý lỗi trong quy trình nhiều bước. [1]

Nhóm dự kiến sử dụng luồng tiếp nhận nhân viên và phân vào dự án ban đầu để minh họa sự phối hợp giữa các service. Bên cạnh luồng thành công, hệ thống cần có hướng giải quyết khi service phụ thuộc không phản hồi hoặc kết quả xử lý chưa xác định. Nội dung này giúp kiến trúc được gắn với tình huống nghiệp vụ cụ thể thay vì chỉ dừng ở việc chia các chức năng thành những chương trình riêng.

<!-- trang -->

### 1 4 Bài toán nghiệp vụ

Bối cảnh được lựa chọn là một doanh nghiệp có nhiều phòng ban và các dự án nội bộ. Bộ phận nhân sự quản lý thông tin nhân viên và cơ cấu tổ chức; quản lý phòng ban phụ trách nhân viên và quyết định nghỉ phép; quản lý dự án tổ chức thành viên, giao nhiệm vụ và theo dõi kết quả. Một người có thể đồng thời là nhân viên của một phòng ban và thành viên của nhiều dự án.

Nhu cầu đặt ra là kết nối các hoạt động trên bằng những quy trình thống nhất. Khi tra cứu nhân viên, người có quyền cần biết hồ sơ và trạng thái làm việc. Khi thêm người vào dự án, hệ thống cần xác nhận nhân viên đủ điều kiện. Khi tiếp nhận đơn nghỉ, hệ thống cần xác định người nộp, người duyệt và trạng thái xử lý. Khi giao việc, người quản lý cần theo dõi người thực hiện và tiến độ nhiệm vụ.

### 1 5 Các nhu cầu cần giải quyết

| Nhu cầu | Chức năng dự kiến hỗ trợ |
| --- | --- |
| Theo dõi hồ sơ và cơ cấu tổ chức | Quản lý nhân viên, phòng ban, chức vụ và trạng thái làm việc |
| Xử lý nghỉ phép có trách nhiệm rõ ràng | Gửi đơn, xác định người duyệt, ghi nhận quyết định và lịch sử |
| Tổ chức nhân lực theo dự án | Thêm hoặc gỡ thành viên, phân vai trò và tra cứu danh sách |
| Theo dõi công việc được giao | Phân công nhiệm vụ, cập nhật tiến độ, nộp kết quả và đánh giá |
| Theo dõi một quy trình chung | Liên kết các bước tiếp nhận nhân viên với việc phân dự án |
| Tiếp nhận thông tin nội bộ | Gửi tin theo đối tượng, quản lý hộp thư và trạng thái đã đọc |

### 1 6 Tình huống sử dụng minh họa

Một nhân viên mới được tiếp nhận vào phòng kỹ thuật. Bộ phận nhân sự tạo hồ sơ và chọn dự án ban đầu theo kế hoạch phân công. Sau khi việc tiếp nhận hoàn tất, quản lý dự án giao một nhiệm vụ cho nhân viên đó. Nhân viên đăng nhập để xem nhiệm vụ, cập nhật tiến độ và nộp kết quả; quản lý kiểm tra rồi xác nhận hoàn thành.

Trong một thời điểm khác, nhân viên gửi đơn nghỉ phép với khoảng ngày và lý do. Người quản lý được phân công xem đơn, duyệt hoặc từ chối và ghi nhận nhận xét. Hệ thống lưu lịch sử quyết định để người nộp và người có thẩm quyền tra cứu. Tình huống này xác định cách bốn nghiệp vụ cùng phục vụ hoạt động làm việc trong doanh nghiệp.

<!-- trang -->

## 2 Mục tiêu phạm vi và người sử dụng

### 2 1 Mục tiêu nghiệp vụ

Hệ thống hướng đến việc quản lý thông tin nhân sự có cấu trúc, chuẩn hóa việc gửi và xử lý yêu cầu nghỉ phép, đồng thời hỗ trợ tổ chức dự án và theo dõi nhiệm vụ. Mỗi thao tác quan trọng cần xác định được người thực hiện, tài nguyên liên quan, điều kiện áp dụng và kết quả xử lý.

Đối với nhân viên, mục tiêu là có nơi tra cứu hồ sơ, theo dõi đơn của mình và xử lý công việc được giao. Đối với người quản lý, mục tiêu là biết những yêu cầu đang chờ quyết định, thành viên thuộc phạm vi phụ trách và các nhiệm vụ chưa hoàn thành. Đối với bộ phận nhân sự, mục tiêu là cập nhật thông tin tổ chức và tiếp nhận nhân viên theo một quy trình có thể theo dõi.

### 2 2 Mục tiêu kiến trúc

Nhóm dự kiến thiết kế bốn service nghiệp vụ độc lập, giao tiếp qua API và sử dụng dữ liệu do từng service quản lý. API Gateway đóng vai trò điểm vào cho giao diện. Hệ thống cần có hướng xử lý khi một service không sẵn sàng, tránh để yêu cầu chờ vô thời hạn và hỗ trợ xác định lại kết quả của quy trình nhiều bước.

### 2 3 Giới hạn phạm vi

| Nghiệp vụ | Phạm vi ưu tiên |
| --- | --- |
| Nhân sự và cơ cấu tổ chức | Hồ sơ nhân viên, phòng ban, chức vụ, trạng thái làm việc và người quản lý |
| Nghỉ phép | Tạo đơn, xem lịch sử, xem danh sách chờ, duyệt, từ chối và hủy đơn |
| Dự án và công việc | Dự án, thành viên, vai trò, giao việc, tiến độ, kết quả và đánh giá |
| Thông báo nội bộ | Gửi tin, người nhận, hộp thư, trạng thái đọc và lịch sử gửi |

Đăng nhập, phân quyền và tra cứu hỗ trợ các nghiệp vụ. Thông báo nội bộ là nghiệp vụ độc lập, gồm gửi tin theo đối tượng, quản lý hộp thư và theo dõi đã đọc. Phạm vi chính không bao gồm tính lương, bảo hiểm, tuyển dụng, chấm công bằng thiết bị hoặc gọi video.

Đối với nghỉ phép, phiên bản đề xuất tập trung vào quá trình phê duyệt. Những chính sách tính phép năm, nghỉ nửa ngày, ngày lễ và quy đổi sang lương cần được xác định trong giai đoạn mở rộng. Cách giới hạn này giúp nhóm tập trung vào mô hình nghiệp vụ, kiến trúc và sự phối hợp giữa các service.

<!-- trang -->

### 2 4 Các nhóm người sử dụng

Hệ thống dự kiến phục vụ bốn nhóm người dùng. Quản trị viên quản lý tài khoản và quyền hệ thống. Bộ phận nhân sự quản lý hồ sơ và cơ cấu tổ chức. Người quản lý xử lý các yêu cầu hoặc dự án thuộc trách nhiệm được giao. Nhân viên sử dụng những chức năng phục vụ công việc và thông tin cá nhân.

Vai trò quản lý được xem xét theo từng ngữ cảnh. Người quản lý phòng ban có trách nhiệm đối với nhân viên trực thuộc và các đơn được phân công duyệt; người quản lý dự án có quyền đối với thành viên và nhiệm vụ trong dự án. Một người có thể đảm nhận cả hai trách nhiệm nhưng các quyền không tự động thay thế cho nhau.

### 2 5 Phạm vi quyền dự kiến

| Nhóm người dùng | Trách nhiệm chính | Phạm vi thông tin |
| --- | --- | --- |
| Quản trị viên | Quản lý tài khoản, quyền và cấu hình cần thiết | Theo quyền quản trị được quy định |
| Bộ phận nhân sự | Quản lý hồ sơ, phòng ban, chức vụ và tiếp nhận nhân viên | Thông tin nhân sự trong phạm vi được cấp |
| Quản lý phòng ban | Theo dõi nhân viên và xử lý đơn nghỉ được phân công | Phòng ban phụ trách và các đơn có thẩm quyền |
| Quản lý dự án | Quản lý thành viên, phân công và duyệt kết quả | Các dự án được giao quản lý |
| Nhân viên | Xem hồ sơ, gửi đơn, theo dõi và thực hiện nhiệm vụ | Thông tin cá nhân và tài nguyên công việc được phép |

Quyền truy cập cần được áp dụng theo tài nguyên cụ thể. Chẳng hạn, đăng nhập thành công không đồng nghĩa có quyền sửa hồ sơ của mọi người; thành viên một dự án không mặc nhiên được quản lý dự án khác. Giao diện hiển thị chức năng theo quyền để hỗ trợ thao tác, còn service nghiệp vụ chịu trách nhiệm quyết định quyền thực hiện.

### 2 6 Dữ liệu và trách nhiệm của người dùng

Người nhập thông tin chịu trách nhiệm cung cấp dữ liệu phù hợp với quy trình mô phỏng. Hệ thống kiểm tra các trường bắt buộc, định dạng, giá trị trùng và điều kiện tham chiếu. Những thao tác như thay đổi phòng ban, phê duyệt đơn, gỡ thành viên hoặc đóng nhiệm vụ cần lưu người thực hiện và thời điểm để hỗ trợ tra cứu.

Người có quyền có thể gửi thông báo theo phạm vi công ty, phòng ban hoặc dự án. Mỗi người nhận chỉ được xem và đánh dấu đã đọc trong hộp thư của mình. Các vai trò trên được dùng để xây dựng ca sử dụng và dữ liệu minh họa.

<!-- trang -->

## 3 Nghiệp vụ và chức năng hướng tới

### 3 1 Quản lý nhân sự và cơ cấu tổ chức

Nghiệp vụ này quản lý thông tin nền về con người và đơn vị làm việc. Hồ sơ nhân viên dự kiến gồm mã nhân viên, họ tên, thông tin liên hệ, ngày vào làm, phòng ban, chức vụ và trạng thái làm việc. Phòng ban có mã, tên và người quản lý; chức vụ thể hiện vị trí trong tổ chức theo phạm vi mô phỏng.

Bộ phận nhân sự hoặc người được cấp quyền thực hiện tiếp nhận và cập nhật hồ sơ. Nhân viên được tra cứu và điều chỉnh một số thông tin cá nhân theo chính sách. Việc đổi phòng ban, chức vụ hoặc trạng thái làm việc thuộc quyền quản trị nghiệp vụ, không được coi là chỉnh sửa thông tin cá nhân thông thường.

| Nhóm chức năng | Nội dung dự kiến |
| --- | --- |
| Hồ sơ nhân viên | Tạo, xem, cập nhật, tìm kiếm và lọc theo thông tin tổ chức |
| Phòng ban | Quản lý mã, tên, mô tả và người phụ trách |
| Chức vụ | Quản lý danh mục và liên kết với hồ sơ |
| Trạng thái làm việc | Ghi nhận nhân viên đang hoạt động hoặc đã ngừng làm việc |
| Tiếp nhận nhân viên | Theo dõi quá trình tạo hồ sơ và phân dự án ban đầu |

Các quy tắc trọng tâm gồm mã nhân viên phải duy nhất, thông tin phòng ban và chức vụ phải hợp lệ, và chỉ người có quyền mới được thay đổi dữ liệu tổ chức. Nếu phòng ban còn nhân viên, hệ thống yêu cầu xử lý việc điều chuyển trước khi kết thúc sử dụng phòng ban đó.

Đầu ra của nghiệp vụ là danh sách nhân viên, hồ sơ chi tiết, danh mục cơ cấu tổ chức và trạng thái tiếp nhận. Những thông tin cần thiết như định danh nhân viên, trạng thái hoạt động và người quản lý được cung cấp cho các service khác qua API có phạm vi rõ ràng.

Service Nhân sự là nguồn quản lý chính đối với hồ sơ. Các service khác có thể lưu định danh hoặc thông tin hiển thị tối thiểu để phục vụ chức năng của mình, nhưng không tự ý thay đổi hồ sơ gốc. Cách xác định trách nhiệm này giúp dữ liệu tổ chức được quản lý thống nhất khi hệ thống phát triển thêm nghiệp vụ.

<!-- trang -->

### 3 2 Quản lý nghỉ phép

Nghiệp vụ nghỉ phép hỗ trợ nhân viên gửi yêu cầu nghỉ và người quản lý xử lý theo trách nhiệm. Một đơn dự kiến có người nộp, loại nghỉ, ngày bắt đầu, ngày kết thúc, lý do, người duyệt, trạng thái và thông tin quyết định. Người nộp có thể theo dõi tiến trình của đơn mà không phải trao đổi qua nhiều kênh riêng.

Khi tạo đơn, hệ thống xác định người nộp từ phiên đăng nhập, kiểm tra khoảng ngày và xác định người duyệt theo cơ cấu tổ chức. Đơn hợp lệ được ghi nhận ở trạng thái chờ xét duyệt. Hệ thống dự kiến gửi thông báo cho người có trách nhiệm và lưu đơn để tra cứu ngay cả khi người duyệt chưa trực tuyến.

| Trạng thái | Ý nghĩa và thao tác liên quan |
| --- | --- |
| Chờ xét duyệt | Đơn đã gửi; người có thẩm quyền có thể quyết định |
| Đã duyệt | Yêu cầu nghỉ đã được chấp thuận |
| Từ chối | Yêu cầu không được chấp thuận; lưu nhận xét nếu có |
| Đã hủy | Người nộp hủy đơn khi còn đủ điều kiện |

Người duyệt chỉ được chấp thuận hoặc từ chối đơn thuộc phạm vi thẩm quyền. Người nộp chỉ được hủy đơn của mình khi đơn đang chờ. Sau khi đơn kết thúc, hệ thống giữ lịch sử quyết định; việc chỉnh sửa hoặc thu hồi quyết định, nếu cần, phải được quy định thành một thao tác riêng.

Các màn hình dự kiến gồm tạo đơn, danh sách đơn của tôi, danh sách chờ duyệt và chi tiết đơn. Bộ lọc theo thời gian, trạng thái và người nộp giúp người quản lý tra cứu. Danh sách đang chờ cần được phân biệt với lịch sử, tránh để người dùng hiểu nhầm những đơn đã có quyết định là công việc chưa xử lý.

Đầu ra của nghiệp vụ là hồ sơ đơn và lịch sử xử lý có thể theo dõi. Service Nghỉ phép quản lý dữ liệu này, đồng thời sử dụng thông tin nhân viên và trách nhiệm người duyệt từ service Nhân sự. Việc tính hạn mức phép năm và ảnh hưởng đến lương được xác định là hướng mở rộng sau khi quy trình phê duyệt cơ bản hoàn chỉnh.

<!-- trang -->

### 3 3 Quản lý dự án và công việc

Nghiệp vụ này hỗ trợ tổ chức nhân viên thành các nhóm thực hiện dự án. Mỗi dự án có tên, mô tả, thời gian dự kiến, trạng thái và người quản lý. Một nhân viên có thể tham gia nhiều dự án; trong mỗi dự án, nhân viên có vai trò và phạm vi trách nhiệm cụ thể.

Người quản lý dự án tổ chức danh sách thành viên, phân vai trò và giao nhiệm vụ. Một nhiệm vụ dự kiến gồm tiêu đề, nội dung, người giao, người nhận, ngày bắt đầu, hạn hoàn thành, mức ưu tiên và trạng thái. Người thực hiện cập nhật tiến độ, nộp kết quả; người quản lý xem xét và xác nhận đóng nhiệm vụ.

| Nhóm chức năng | Nội dung dự kiến |
| --- | --- |
| Dự án | Tạo, cập nhật, tra cứu và theo dõi trạng thái |
| Thành viên | Thêm, gỡ và phân vai trò trong dự án |
| Nhiệm vụ | Giao việc cho thành viên, xác định thời hạn và mức ưu tiên |
| Tiến độ | Theo dõi nhiệm vụ chưa nhận, đang làm và chờ đánh giá |
| Kết quả | Nộp báo cáo công việc, nhận xét và duyệt đóng |

Trước khi thêm một người vào dự án, hệ thống cần xác nhận nhân viên hợp lệ và đủ điều kiện. Một nhân viên không được có hai tư cách thành viên đang hoạt động trong cùng dự án. Khi giao việc, người nhận phải thuộc danh sách thành viên phù hợp. Những quy tắc này liên kết quản lý công việc với thông tin nhân sự.

Quy trình nhiệm vụ dự kiến đi từ chưa nhận sang đang làm, tiếp theo là chờ đánh giá và đã đóng. Nếu cần bổ sung kết quả, người quản lý có thể yêu cầu làm lại kèm nhận xét. Các thao tác phải tuân theo quyền của người thực hiện và điều kiện chuyển trạng thái, bảo đảm tiến độ được phản ánh có ý nghĩa.

Đầu ra là danh sách dự án, danh sách thành viên, bảng nhiệm vụ và kết quả đánh giá. Service Dự án và công việc quản lý những dữ liệu này. Đối với dự án riêng tư, thông tin chỉ được cung cấp cho những người có quan hệ hoặc quyền được quy định. Các báo cáo tổng hợp có thể được mở rộng sau khi những thao tác cốt lõi được hoàn thiện.

<!-- trang -->

### 3 4 Quản lý thông báo nội bộ

Nghiệp vụ Thông báo quản lý thông tin gửi tới nhân viên và hộp thư của từng người. HR có thể gửi thông báo chung, người quản lý gửi tin trong phạm vi phụ trách, còn hệ thống tạo tin khi có đơn nghỉ, quyết định duyệt hoặc phân công dự án. Thông báo được lưu để người nhận xem lại khi đăng nhập.

Mỗi thông báo có tiêu đề, nội dung, người gửi, loại đối tượng và thời điểm gửi. Danh sách người nhận được xác định tại thời điểm phát hành. Trạng thái đã đọc được quản lý riêng cho từng người, nên một người đọc tin không làm thay đổi hộp thư của những người còn lại.

| Nhóm chức năng | Nội dung dự kiến |
| --- | --- |
| Gửi tin nội bộ | Gửi tới cá nhân, phòng ban, dự án hoặc toàn công ty theo quyền |
| Hộp thư cá nhân | Xem danh sách, chi tiết và lọc thông báo |
| Trạng thái đã đọc | Đếm tin chưa đọc, đánh dấu một tin hoặc toàn bộ hộp thư |
| Lịch sử gửi | Tra cứu các tin đã phát hành và đối tượng nhận |
| Tiếp nhận sự kiện | Nhận sự kiện nghiệp vụ và tránh tạo thông báo trùng |

Chỉ người có quyền được gửi tới phạm vi tương ứng; người nhận chỉ xem và cập nhật trạng thái đọc của mình. Thông báo lặp cùng mã sự kiện không được tạo thêm bản ghi. Service Thông báo sở hữu nội dung, người nhận, trạng thái đọc và lịch sử gửi trong database riêng, không trực tiếp sửa dữ liệu của service khác.

Các API dự kiến gồm lấy hộp thư, xem chi tiết, đếm chưa đọc, đánh dấu đã đọc, gửi tin và xem lịch sử gửi. RabbitMQ phục vụ nhận sự kiện từ các nghiệp vụ; gửi email hoặc hiển thị tức thời là kênh bổ sung. Hộp thư lưu bền và các thao tác của người dùng là chức năng cốt lõi của service này.

<!-- trang -->

### 3 5 Các quy tắc nghiệp vụ trọng tâm

Các quy tắc sau xác định điều kiện và trách nhiệm của bốn nghiệp vụ, làm cơ sở thiết kế chức năng, API và tình huống minh họa.

| Mã | Quy tắc | Nghiệp vụ phụ trách |
| --- | --- | --- |
| QT01 | Mã nhân viên đang sử dụng phải duy nhất | Nhân sự |
| QT02 | Hồ sơ phải tham chiếu phòng ban và chức vụ hợp lệ | Nhân sự |
| QT03 | Không kết thúc sử dụng phòng ban khi còn nhân viên chưa được xử lý điều chuyển | Nhân sự |
| QT04 | Chỉ chủ hồ sơ hoặc người có thẩm quyền được sửa các trường tương ứng | Nhân sự |
| QT05 | Ngày kết thúc nghỉ không được trước ngày bắt đầu | Nghỉ phép |
| QT06 | Chỉ người được phân công hoặc có quyền rõ ràng được duyệt đơn | Nghỉ phép |
| QT07 | Người nộp chỉ được hủy đơn của mình khi đang chờ xét duyệt | Nghỉ phép |
| QT08 | Một đơn đã kết thúc không được xử lý lại bằng thao tác duyệt thông thường | Nghỉ phép |
| QT09 | Nhân viên phải đủ điều kiện để được thêm vào dự án | Dự án phối hợp Nhân sự |
| QT10 | Một nhân viên không có hai tư cách thành viên đang hoạt động trong cùng dự án | Dự án |
| QT11 | Người nhận nhiệm vụ phải là thành viên phù hợp của dự án | Công việc |
| QT12 | Nhiệm vụ chỉ được đóng sau bước nộp và đánh giá kết quả theo quy trình | Công việc |
| QT13 | Chỉ người nhận được xem và đánh dấu đã đọc trong hộp thư của mình | Thông báo |
| QT14 | Chỉ người có thẩm quyền được gửi tin đến phạm vi tương ứng | Thông báo |

Service nghiệp vụ kiểm tra danh tính, quyền, trạng thái và phạm vi tài nguyên. Giao diện hướng dẫn thao tác; quyết định cuối cùng thuộc service có trách nhiệm.

Các trường hợp điều chuyển, nghỉ việc và bàn giao được thống nhất khi thiết kế chi tiết.

<!-- trang -->

## 4 Kiến trúc hệ thống dự kiến

### 4 1 Mô hình tổng thể

Hệ thống được đề xuất theo kiến trúc microservices gồm bốn service nghiệp vụ, một API Gateway và giao diện web. Mỗi service có dữ liệu riêng và cung cấp API để thực hiện trách nhiệm của mình. Các thành phần được đóng gói thành container để thuận tiện triển khai trong môi trường học phần.

![Sơ đồ kiến trúc dự kiến](KiemTraBonService/SoDoKienTrucBonService.png)

Hình 1 Kiến trúc tổng thể của hệ thống được đề xuất

Người dùng thao tác trên Angular; Gateway định tuyến tới Nhân sự, Nghỉ phép, Dự án và công việc hoặc Thông báo. Mỗi service quản lý database riêng. Các sự kiện từ ba nghiệp vụ đầu được chuyển qua RabbitMQ tới Thông báo để lưu nội dung và người nhận. API Thông báo phục vụ hộp thư và gửi tin nội bộ.

### 4 2 Vai trò của API Gateway

Gateway là điểm vào duy nhất cho yêu cầu nghiệp vụ từ giao diện, giúp frontend không cần biết địa chỉ triển khai của từng service. Gateway dự kiến thực hiện định tuyến và áp dụng chính sách chung, chẳng hạn kiểm tra JWT. Những quyết định như ai được duyệt đơn, ai đủ điều kiện tham gia dự án và nhiệm vụ có được đóng hay không vẫn do service nghiệp vụ thực hiện.

<!-- trang -->

### 4 3 Phân rã thành bốn service nghiệp vụ

| Service | Trách nhiệm chính | Dữ liệu sở hữu |
| --- | --- | --- |
| Nhân sự | Quản lý hồ sơ, cơ cấu tổ chức, trạng thái nhân viên và thông tin người quản lý | Nhân viên, phòng ban, chức vụ; tài khoản trong phạm vi ban đầu |
| Nghỉ phép | Tiếp nhận đơn, kiểm soát trạng thái và ghi nhận quyết định | Đơn nghỉ, thông tin người nộp và người duyệt, lịch sử xử lý |
| Dự án và công việc | Quản lý dự án, thành viên, nhiệm vụ và kết quả | Dự án, tư cách thành viên, công việc, lịch sử và đánh giá |
| Thông báo | Gửi tin, nhận sự kiện và quản lý hộp thư | Nội dung, người nhận, trạng thái đọc, lịch sử và mã sự kiện |

### 4 4 Cơ sở lựa chọn ranh giới

Nhân sự quản lý hồ sơ và tổ chức; Nghỉ phép quản lý quy trình từ nộp đơn đến quyết định; Dự án và công việc quản lý thành viên, nhiệm vụ và kết quả. Thông báo quản lý việc gửi tin nội bộ, người nhận, hộp thư, trạng thái đã đọc và lịch sử gửi, với dữ liệu và API riêng.

Dự án và nhiệm vụ được giữ chung vì việc giao nhiệm vụ gắn chặt với dự án và thành viên. Thông báo được tách vì phục vụ nhiều nghiệp vụ, có quyền gửi và quy tắc người nhận riêng. Người dùng có thể gửi tin nội bộ và xem lại hộp thư ngay cả khi không trực tuyến tại thời điểm phát sinh thông báo.

### 4 5 Trách nhiệm xác thực và quyền

Đăng nhập và tài khoản được bố trí trong service Nhân sự ở phạm vi ban đầu. Bốn service nghiệp vụ vẫn có trách nhiệm riêng. JWT nhận diện người dùng; service đích kiểm tra quyền với tài nguyên, gồm quyền gửi thông báo và quyền xem hộp thư.

Gateway không được tính vào số service nghiệp vụ. Database, hàng đợi và các công cụ hỗ trợ triển khai cũng không thay thế một service nghiệp vụ. Việc chia service phải được giải thích bằng trách nhiệm và dữ liệu, thay vì chỉ dựa trên số container hoặc số chương trình chạy cùng lúc.

<!-- trang -->

### 4 6 Quyền sở hữu dữ liệu

Mỗi service dự kiến sở hữu database của mình và chỉ thay đổi dữ liệu thuộc trách nhiệm của mình. Service khác muốn sử dụng thông tin phải đi qua API hoặc cơ chế trao đổi được công bố. Nguyên tắc này giúp hạn chế phụ thuộc vào cấu trúc bảng của nhau và tạo điều kiện phát triển, triển khai độc lập. [2]

| Nhóm dữ liệu | Service quản lý | Cách nghiệp vụ khác sử dụng |
| --- | --- | --- |
| Hồ sơ nhân viên | Nhân sự | Tra cứu định danh và thông tin cần thiết qua API |
| Phòng ban và chức vụ | Nhân sự | Dùng thông tin tổ chức hoặc trách nhiệm người quản lý |
| Đơn nghỉ và quyết định | Nghỉ phép | Tra cứu theo API có quyền phù hợp |
| Dự án | Dự án và công việc | Tham chiếu khi thực hiện phân công ban đầu |
| Tư cách thành viên | Dự án và công việc | Tra cứu kết quả phân nhân viên vào dự án |
| Nhiệm vụ và đánh giá | Dự án và công việc | Tổng hợp thông tin theo hợp đồng cho phép |
| Thông báo và trạng thái đọc | Thông báo | Hộp thư, lịch sử và sự kiện theo quyền |

### 4 7 Liên kết dữ liệu giữa các service

Dự án lưu định danh người tham gia; Nghỉ phép lưu người nộp, người duyệt và quyết định. Thông báo lưu người gửi, người nhận và trạng thái đã đọc theo từng người. Service này tra cứu đối tượng từ Nhân sự hoặc Dự án, không tự thay đổi hồ sơ hay tư cách thành viên.

Để giảm tài nguyên khi chạy minh họa, nhóm có thể sử dụng một tiến trình SQL Server chứa bốn database riêng. Mỗi service vẫn có chuỗi kết nối và quyền truy cập tương ứng. Mô hình này phục vụ sự tách biệt trách nhiệm dữ liệu trong phạm vi học phần; việc phân bố database lên các máy độc lập có thể được nghiên cứu khi mở rộng.

Thiết kế dữ liệu chi tiết sẽ được hoàn thiện sau khi thống nhất nghiệp vụ. Ở giai đoạn tổng quan, yêu cầu quan trọng là xác định rõ dữ liệu nào thuộc service nào, định danh nào được trao đổi và service nào có thẩm quyền xác nhận thông tin khi một quy trình đi qua nhiều thành phần.

<!-- trang -->

## 5 Giao tiếp và các luồng phối hợp

### 5 1 Giao tiếp đồng bộ

Các service dự kiến giao tiếp bằng API REST khi một thao tác cần nhận kết quả kiểm tra ngay. Ví dụ, service Nghỉ phép cần biết người nộp và người duyệt; service Dự án cần xác nhận một nhân viên đủ điều kiện tham gia. Mỗi API trao đổi những trường cần thiết và có hợp đồng thống nhất về dữ liệu, quyền truy cập và kết quả lỗi.

Địa chỉ của các service được lấy từ cấu hình môi trường để có thể thay đổi khi triển khai. Mỗi lời gọi có thời gian chờ giới hạn và quy tắc thử lại phù hợp. Lỗi nhập liệu hoặc vi phạm nghiệp vụ được phân biệt với tình huống service phụ thuộc không sẵn sàng.

### 5 2 Giao tiếp bất đồng bộ

Các service Nhân sự, Nghỉ phép và Dự án công việc dự kiến phát sự kiện qua RabbitMQ. Service Thông báo tiếp nhận sự kiện đơn mới, quyết định nghỉ hoặc phân công dự án, rồi lưu tin và danh sách người nhận. Người dùng truy cập hộp thư qua API của service Thông báo, kể cả khi đã bỏ lỡ thông báo tức thời.

Thông điệp được lưu để gửi lại khi cần. Service Thông báo nhận lại cùng sự kiện phải tránh tạo tin trùng; thông điệp lỗi nhiều lần được giữ ở hàng đợi lỗi. Luồng gửi tin nội bộ trực tiếp có kiểm tra quyền và lịch sử riêng. Gửi thông báo chậm không làm hủy nghiệp vụ chính đã hoàn tất.

### 5 3 Các nhóm API nghiệp vụ

| Service | Những thao tác API dự kiến |
| --- | --- |
| Nhân sự | Lấy danh sách nhân viên; xem hồ sơ; tạo nhân viên; cập nhật hồ sơ; quản lý phòng ban và chức vụ |
| Nghỉ phép | Tạo đơn; xem đơn của mình; xem đơn chờ duyệt; xem chi tiết; ghi quyết định; hủy đơn |
| Dự án và công việc | Tạo và xem dự án; quản lý thành viên; giao việc; xem nhiệm vụ; cập nhật tiến độ; duyệt kết quả |
| Thông báo | Lấy hộp thư; xem chi tiết; đếm chưa đọc; đánh dấu đã đọc; gửi tin; xem lịch sử |

Mỗi service dự kiến có ít nhất bốn endpoint nghiệp vụ và tệp OpenAPI riêng theo yêu cầu học phần. GET /health được bổ sung để kiểm tra tình trạng service. Các route, mẫu dữ liệu và mã lỗi chi tiết sẽ được hoàn thiện sau khi nhóm chốt danh sách ca sử dụng, bảo đảm API phục vụ những chức năng đã xác định trong phạm vi.

<!-- trang -->

### 5 4 Luồng tiếp nhận nhân viên và phân dự án

Nhóm đề xuất một luồng nhiều bước đi qua service Nhân sự và service Dự án. Người có quyền nhập thông tin nhân viên và dự án ban đầu. Hệ thống tạo hồ sơ tạm, thực hiện phân dự án rồi xác nhận hoàn tất tiếp nhận. Tài khoản và hồ sơ chỉ được đưa vào sử dụng theo điều kiện hoàn tất đã thống nhất.

![Luồng tiếp nhận nhân viên](SoDoTiepNhan.png)

Hình 2 Luồng phối hợp giữa Nhân sự và Dự án

Trong luồng này, service Nhân sự dự kiến giữ thông tin tiến trình và điều phối các bước. Gateway chỉ chuyển yêu cầu vào service, không quyết định việc phân dự án hay hoàn tác. Mỗi tiến trình có mã yêu cầu để tra cứu và nhận diện những lần gửi lại.

| Tình huống | Hướng xử lý dự kiến |
| --- | --- |
| Các bước đều thành công | Hoàn tất tiếp nhận và xác nhận tư cách thành viên |
| Có lỗi nghiệp vụ xác định | Thông báo lý do và hủy phần tiếp nhận tạm theo quy trình |
| Chưa biết kết quả vì timeout | Giữ PENDING, kiểm tra lại kết quả theo mã yêu cầu |
| Cần hoàn tác sau một bước đã thành công | Bù trừ theo thứ tự ngược và theo dõi đến khi có kết quả |

Sau khi tiếp nhận hoàn tất, sự kiện được chuyển tới Thông báo để ghi vào hộp thư người liên quan. Lỗi gửi thông báo được xử lý lại riêng, không hủy hồ sơ đã hoàn tất. Nhóm sẽ xác định quyền nội bộ và cơ chế đối soát ở bước thiết kế chi tiết.

<!-- trang -->

### 5 5 Định hướng bảo đảm độ tin cậy

Khi chia thành các service độc lập, một thao tác có thể phụ thuộc vào kết nối mạng và tình trạng của thành phần khác. Vì vậy, thiết kế cần làm rõ thời gian chờ, trường hợp được thử lại, cách báo lỗi và trạng thái được giữ nếu chưa có kết quả cuối cùng. Những cơ chế này là một phần của hướng kiến trúc, cần được kiểm chứng khi triển khai.

| Cơ chế | Mục đích trong hệ thống |
| --- | --- |
| Timeout | Giới hạn thời gian chờ một lời gọi liên service |
| Retry có kiểm soát | Thực hiện lại khi có lỗi tạm thời và thao tác đủ điều kiện |
| Mã yêu cầu duy nhất | Nhận diện lần gửi lại và hạn chế tạo dữ liệu trùng |
| PENDING và đối soát | Theo dõi thao tác chưa xác định được kết quả |
| Bù trừ | Hoàn tác các bước đã hoàn tất theo quy tắc nghiệp vụ |
| Nhật ký có mã tương quan | Theo dõi một yêu cầu qua các bước và service |

Việc thử lại cần thận trọng với thao tác tạo hoặc thay đổi dữ liệu. Khi chờ phản hồi quá lâu, phía nhận có thể đã xử lý xong dù phía gọi chưa biết kết quả. Hệ thống dự kiến dùng mã yêu cầu để tra cứu hoặc trả lại kết quả đã có, thay vì luôn tạo một thao tác mới. [3]

### 5 6 Tình trạng service và phản hồi cho người dùng

Mỗi service có endpoint kiểm tra sức khỏe và cấu hình địa chỉ rõ ràng. Khi service không sẵn sàng hoặc hết thời gian chờ, phản hồi cần thể hiện đây là vấn đề vận hành để người dùng biết cách tiếp tục. Khi dữ liệu không hợp lệ, hệ thống chỉ rõ trường hoặc quy tắc cần điều chỉnh; khi không đủ quyền, hệ thống từ chối thao tác.

Thông tin nhật ký cần giúp nhóm tìm lại chuỗi xử lý khi minh họa lỗi. Giao diện nên trình bày trạng thái như đang xử lý, đã hoàn tất hoặc cần kiểm tra lại bằng ngôn ngữ dễ hiểu. Không hiển thị một thao tác đã hoàn tất nếu hệ thống vẫn đang chờ xác nhận một bước quan trọng trong quy trình.

<!-- trang -->

## 6 Công nghệ và phương án triển khai

### 6 1 Công nghệ dự kiến

| Thành phần | Lựa chọn dự kiến | Mục đích sử dụng |
| --- | --- | --- |
| Giao diện | Angular | Xây dựng các màn hình và thao tác của người dùng |
| Service nghiệp vụ | ASP.NET Core Web API | Cung cấp API REST và xử lý nghiệp vụ |
| Database | SQL Server | Lưu dữ liệu riêng của từng service |
| Xác thực | JWT | Nhận diện người dùng và hỗ trợ áp dụng quyền |
| Hàng đợi | RabbitMQ | Trao đổi sự kiện thông báo khi triển khai luồng phụ |
| Triển khai | Docker và Docker Compose | Đóng gói và khởi chạy các thành phần |
| Tài liệu và kiểm thử API | OpenAPI và Postman | Mô tả API và xây dựng kịch bản thử nghiệm |

Những công nghệ này được lựa chọn để phù hợp với mô hình web API và phạm vi nhóm. Việc sử dụng cùng một nền tảng cho các service giúp giảm số công nghệ phải học đồng thời. Sự độc lập của service được thể hiện ở trách nhiệm, dữ liệu và cách triển khai, không đòi hỏi mỗi service phải dùng một ngôn ngữ khác nhau.

### 6 2 Mô hình chạy hệ thống

Nhóm dự kiến đóng gói Gateway, bốn service nghiệp vụ và giao diện thành các container tương ứng. SQL Server và RabbitMQ được cấu hình trong môi trường triển khai. Docker Compose mô tả cách các thành phần kết nối và cho phép khởi chạy hệ thống bằng một lệnh phục vụ thử nghiệm và trình bày.

Cấu hình xác định cổng, địa chỉ nội bộ, kết nối dữ liệu và thông số vận hành. Dữ liệu minh họa gồm tài khoản theo vai trò, cơ cấu tổ chức, nhân viên, dự án, nhiệm vụ, đơn nghỉ và thông báo với trạng thái đã đọc khác nhau.

### 6 3 Định hướng giao diện

Giao diện gồm hồ sơ và tổ chức, nghỉ phép, dự án công việc, hộp thư và màn hình gửi thông báo. Tìm kiếm, bộ lọc và phân trang được sử dụng nhất quán. Người dùng theo dõi công việc, đọc tin và xem kết quả mà không cần biết cách chia service phía sau.

<!-- trang -->

## 7 Kế hoạch thực hiện dự kiến

### 7 1 Các giai đoạn chính

| Giai đoạn | Công việc trọng tâm | Kết quả dự kiến |
| --- | --- | --- |
| 1 Phân tích | Chốt người dùng, phạm vi và quy tắc nghiệp vụ | Báo cáo tổng quan, danh sách chức năng và sơ đồ kiến trúc |
| 2 Thiết kế | Xác định dữ liệu từng service, ca sử dụng và API | Thiết kế dữ liệu, hợp đồng API và luồng phối hợp |
| 3 Xây dựng | Thực hiện bốn service, Gateway và giao diện | Các chức năng cốt lõi có thể sử dụng |
| 4 Tích hợp | Kết nối service, triển khai luồng nhiều bước và container | Hệ thống chạy chung với dữ liệu minh họa |
| 5 Hoàn thiện | Thử nghiệp vụ, minh họa lỗi, hoàn thiện tài liệu | Báo cáo cuối, collection API và nội dung bảo vệ |

### 7 2 Phân công cho nhóm 4 người

Bốn thành viên lần lượt phụ trách Nhân sự, Nghỉ phép, Dự án và công việc, Thông báo. Mỗi người chịu trách nhiệm về nghiệp vụ, API, dữ liệu và màn hình tương ứng; đồng thời phối hợp thống nhất định danh, quyền và hợp đồng trao đổi.

| Phần việc | Trách nhiệm dự kiến |
| --- | --- |
| Nhân sự | Hồ sơ, tổ chức, tài khoản và phần tiếp nhận nhân viên |
| Nghỉ phép | Đơn nghỉ, quyết định, lịch sử và giao diện tương ứng |
| Dự án và công việc | Dự án, thành viên, nhiệm vụ và phần phân dự án |
| Thông báo | Gửi tin, hộp thư, người nhận, trạng thái đọc và sự kiện; phối hợp RabbitMQ và Compose |

Thành viên 1 phối hợp xác thực; thành viên 2 tổng hợp kịch bản API; thành viên 3 phối hợp Gateway; thành viên 4 phối hợp RabbitMQ và Docker Compose. Tích hợp, luồng chung và nội dung trình bày được rà soát cùng nhau, không giao toàn bộ phần dùng chung cho một người.

Kế hoạch cụ thể về thời gian sẽ bám theo lịch học phần. Ở mốc giới thiệu đề tài, nhóm ưu tiên thống nhất phạm vi và hướng kiến trúc; các chi tiết triển khai được bổ sung sau khi nghiệp vụ được chấp thuận.

<!-- trang -->

## 8 Kết quả hướng tới và kết luận

### 8 1 Kết quả dự kiến

Nhóm hướng tới bốn service có dữ liệu riêng: Nhân sự, Nghỉ phép, Dự án và công việc, Thông báo; Gateway là điểm truy cập. Người dùng quản lý hồ sơ, xử lý nghỉ phép, tổ chức dự án, thực hiện nhiệm vụ và quản lý hộp thư. Luồng tiếp nhận nhân viên minh họa sự phối hợp giữa các service.

Sản phẩm dự kiến gồm ứng dụng chạy được, cấu hình container, tài liệu OpenAPI, bộ request Postman và hướng dẫn sử dụng. Trong quá trình hoàn thiện, nhóm sẽ thử cả thao tác hợp lệ, vi phạm quy tắc và tình huống service phụ thuộc bị tắt hoặc phản hồi chậm theo yêu cầu học phần. Kết quả thực nghiệm sẽ được bổ sung vào báo cáo giai đoạn sau.

### 8 2 Ý nghĩa của đề tài

Về nghiệp vụ, đề tài kết nối hồ sơ, nghỉ phép, công việc và thông tin nội bộ trong một mô hình. Về học tập, nhóm vận dụng phân tích yêu cầu, phân rã bốn service, thiết kế API và dữ liệu, đồng thời tìm hiểu cách phối hợp và xử lý lỗi giữa các thành phần độc lập.

### 8 3 Kết luận lựa chọn

Bốn nghiệp vụ Nhân sự và cơ cấu tổ chức, Nghỉ phép, Dự án và công việc, Thông báo có trách nhiệm và dữ liệu riêng, đồng thời liên hệ qua các tình huống sử dụng. Phương án phù hợp với nhóm 4 thành viên, mỗi người phụ trách một service, cùng tích hợp hệ thống theo mục tiêu học phần.

Nhóm đề xuất triển khai theo hướng ưu tiên quy trình cốt lõi, dữ liệu riêng, Gateway và một luồng phối hợp có cách xử lý lỗi rõ ràng. Thiết kế chi tiết sẽ tiếp tục được hoàn thiện trên cơ sở các nghiệp vụ và kiến trúc tổng quan đã xác định trong báo cáo.

### Tài liệu tham khảo

[1] Tài liệu yêu cầu bài tập lớn của học phần do giảng viên cung cấp.

[2] Microsoft Learn. Data sovereignty per microservice. https://learn.microsoft.com/en-us/dotnet/architecture/microservices/architect-microservice-container-applications/data-sovereignty-per-microservice

[3] Microsoft Learn. Build resilient HTTP apps. https://learn.microsoft.com/en-us/dotnet/core/resilience/http-resilience

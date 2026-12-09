
4 Kiến trúc hệ thống và quyết định thiết kế


4 1 Mô hình tổng thể và đường đi của dữ liệu

Giao diện gọi Gateway; service xử lý nghiệp vụ và database riêng. Redis hỗ trợ đọc danh mục; RabbitMQ chuyển sự kiện sang Thông báo.



Hình 1 Kiến trúc đề xuất với bốn service nghiệp vụ và các thành phần hạ tầng


4 2 Ranh giới service và quyền sở hữu dữ liệu

Nhóm chọn chia theo phạm vi ra quyết định và dữ liệu cần giữ nhất quán trong một giao dịch. Dự án và công việc dùng chung quy tắc thành viên, người nhận và kết quả nên nằm trong một service. Thông báo có hộp thư, người nhận, quyền gửi và trạng thái đọc riêng; tách service này giúp tiếp nhận sự kiện từ nhiều nghiệp vụ mà không đặt việc gửi tin vào giao dịch chính.

Service | Dữ liệu sở hữu và quyết định cục bộ

Nhân sự | Hồ sơ, phòng ban, chức vụ, tài khoản; tính hợp lệ của tổ chức và tiến trình tiếp nhận.

Nghỉ phép | Đơn, người duyệt, quyết định, lịch sử; quyền và điều kiện chuyển trạng thái đơn.

Dự án và công việc | Dự án, thành viên, nhiệm vụ, kết quả; người được nhận việc và được xác nhận hoàn thành.

Thông báo | Nội dung, người nhận, trạng thái đọc, lịch sử gửi và mã sự kiện đã xử lý.

Mỗi service dùng database và tài khoản kết nối riêng. Dự án chỉ lưu định danh nhân viên và thông tin tối thiểu cần thiết; hồ sơ gốc do Nhân sự xác nhận. Nhóm không thiết lập khóa ngoại hoặc truy vấn nối bảng xuyên database service. Việc cần xác minh tức thời đi qua API; thông tin phục vụ hộp thư được trao đổi bằng sự kiện. Đây là cách áp dụng quyền sở hữu dữ liệu trong mô hình microservices. [2]

Đánh đổi của quyết định này là phải xử lý lỗi mạng và chấp nhận một số dữ liệu hiển thị cập nhật chậm. Trong môi trường học phần, một tiến trình SQL Server có thể chứa bốn database để giảm tài nguyên, nhưng nếu tiến trình đó dừng thì cả bốn service vẫn cùng mất kho dữ liệu. Tách database logic chưa tạo ra khả năng chịu lỗi độc lập ở tầng máy chủ.

Gateway chỉ định tuyến và áp chính sách chung. Luồng Nghỉ phép tra cứu Nhân sự, hoặc Nhân sự gọi Dự án, dùng địa chỉ nội bộ từ cấu hình; không vòng qua Gateway công khai. Cách này giảm một chặng trung gian và giữ logic phối hợp tại service có trách nhiệm. Các API nội bộ vẫn phải kiểm danh tính và quyền của service gọi.


4 3 Xác thực và phân quyền theo tài nguyên

Đăng nhập và tài khoản được bố trí trong service Nhân sự ở giai đoạn đầu để nhóm giữ phạm vi bốn service. Sau khi kiểm tra tài khoản và mật khẩu băm, service cấp JWT có thời hạn. Gateway và service đích kiểm chữ ký, bên phát hành, đối tượng nhận và hạn dùng bằng khóa tin cậy; không cần gọi Nhân sự chỉ để xác minh chữ ký trên từng yêu cầu.

JWT xác định người gọi và quyền tổng quát. Service đích tiếp tục kiểm quan hệ với tài nguyên, chẳng hạn người duyệt của đơn hoặc thành viên của dự án. Định danh người nộp, người gửi và người đánh dấu đã đọc được lấy từ phiên xác thực, không lấy một cách tin cậy từ trường người dùng tự nhập. Phân quyền theo tài nguyên cần dữ liệu của chính đối tượng đang được thao tác. [3]

Tài nguyên | Điều kiện quyền cần kiểm tại service

Hồ sơ nhân viên | Chủ hồ sơ chỉ sửa trường cá nhân được phép; thay đổi tổ chức thuộc quyền HR.

Đơn nghỉ | Đúng người nộp khi hủy; đúng người duyệt / ủy quyền hợp lệ khi quyết định; không tự duyệt.

Nhiệm vụ | Người nhận còn là thành viên phù hợp; quyền quản lý thuộc đúng dự án, không lan sang dự án khác.

Hộp thư | Tin có bản ghi người nhận tương ứng với người gọi; trạng thái đã đọc thuộc bản ghi đó.

Các lệnh liên service dùng danh tính dịch vụ với phạm vi quyền hẹp. Ví dụ chỉ Nhân sự được gọi lệnh phân thành viên dành cho tiếp nhận. Đường dẫn có tiền tố nội bộ không tự tạo ra bảo mật; Gateway chỉ công bố các route đã chọn, còn service nhận kiểm thông tin xác thực của bên gọi. Khóa ký riêng không được phân phối cho các service chỉ cần xác minh token.

Đánh đổi là quyền ghi trong JWT có thể cũ trước khi token hết hạn. Nhóm chọn token thời hạn ngắn và đọc nguồn có thẩm quyền ở các quyết định nhạy cảm. Nếu yêu cầu khóa tài khoản có hiệu lực tức thời cho mọi API, cần thêm cơ chế thu hồi phiên / phiên bản bảo mật được lưu bền; không coi Redis là nơi lưu duy nhất của quyết định thu hồi.


4 4 Ràng buộc nghiệp vụ và cập nhật đồng thời

Kiểm tra ở giao diện giúp người dùng nhập đúng, còn ràng buộc cuối cùng nằm tại service và database. Hai yêu cầu có thể cùng vượt qua bước kiểm tra trước khi ghi. Vì vậy, các định danh cần duy nhất được bảo vệ bằng ràng buộc ở SQL; vi phạm được chuyển thành lỗi nghiệp vụ rõ nghĩa thay vì lộ thông báo lỗi database.

Quy tắc | Cơ chế đề xuất và giới hạn

QT01 và QT02 | Mã nhân viên duy nhất; khóa ngoại phòng ban / chức vụ trong DB Nhân sự; kiểm trạng thái còn sử dụng.

QT03 | Khi ngừng phòng ban, kiểm nhân viên và cập nhật trong giao dịch cục bộ có khóa phù hợp; các lệnh gán phòng ban cùng tuân thủ thứ tự khóa.

QT06 đến QT08 | Quyết định đơn kiểm người duyệt, trạng thái chờ và rowversion; ghi quyết định, lịch sử và Outbox trong cùng transaction.

QT10 đến QT12 | Ràng buộc không trùng thành viên hoạt động; giao việc và đóng nhiệm vụ kiểm thành viên, trạng thái, kết quả trong DB Dự án.

QT13 và QT14 | Khóa người nhận theo thông báo; điều kiện cập nhật gắn người gọi; danh sách người nhận được chốt theo quyền gửi.

Với đơn nghỉ hoặc nhiệm vụ, nhóm chọn kiểm soát đồng thời lạc quan bằng rowversion. Khi ghi, phiên bản đang có phải khớp phiên bản đã đọc; nếu người khác đã cập nhật thì từ chối với 409 và yêu cầu tải lại dữ liệu. Ví dụ hai người cùng duyệt một đơn: chỉ quyết định đầu được commit; quyết định sau không tạo thêm lịch sử hoặc sự kiện. rowversion phát hiện xung đột trên bản ghi, không tự thay thế kiểm quyền hay bảo vệ mọi điều kiện liên quan nhiều hàng. [4]

Transaction SQL chỉ bao quanh dữ liệu cục bộ và phải ngắn; không giữ khóa trong lúc chờ API service khác. Điều kiện nhân viên còn hoạt động được tra cứu từ Nhân sự khi thêm thành viên hoặc thực hiện thao tác nhạy cảm. Lời gọi này không tạo giao dịch nguyên tử với Dự án: nhân viên có thể đổi trạng thái ngay sau kiểm tra. Nhóm chấp nhận cửa sổ nhất quán giữa hai service; quy trình ngừng làm việc và bàn giao cần được hoàn thiện nếu yêu cầu thu hồi đồng thời trên toàn hệ thống.


4 5 Redis và quyết định sử dụng bộ nhớ đệm

Nhóm dùng Redis cho danh mục phòng ban và chức vụ được đọc thường xuyên, ít thay đổi và chấp nhận độ trễ ngắn. SQL Server vẫn là nguồn quản lý chính. Cache không lưu bản duy nhất của hồ sơ, tiến trình tiếp nhận hoặc quyết định nghỉ phép. Mục tiêu là giảm truy vấn lặp, không thay đổi quyền sở hữu dữ liệu.

Cơ chế được chọn là cache-aside. Sau khi kiểm quyền, Nhân sự đọc Redis; có bản còn hạn thì trả dữ liệu đó, còn thiếu thì đọc SQL rồi nạp cache với thời hạn sống TTL. Khi danh mục được sửa, service commit SQL trước rồi xóa khóa liên quan. TTL minh họa là 5 phút và được cấu hình lại theo số liệu thử nghiệm. Cách này phù hợp với danh mục, nhưng không bảo đảm mọi lần đọc đều thấy phiên bản mới nhất. [5]

Tình huống | Hành vi thiết kế

Có dữ liệu còn hạn | Trả bản cache sau kiểm quyền; chỉ trả trường nằm trong phạm vi được xem.

Chưa có hoặc hết hạn | Đọc SQL, nạp cache nếu Redis hoạt động, rồi trả kết quả.

Redis không sẵn sàng | Giới hạn thời gian chờ cache; đọc SQL và ghi nhận lỗi; không làm hỏng luồng đọc chỉ vì cache lỗi.

SQL không sẵn sàng | Trả lỗi vận hành phù hợp; không giả lập kết quả thành công hoặc suy đoán dữ liệu nghiệp vụ.

Cập nhật danh mục | Commit SQL rồi xóa khóa. Xóa thất bại cần thử lại; TTL giúp giới hạn bản cache cũ.

Khóa cache phải phản ánh loại dữ liệu, phạm vi quyền và bộ lọc. Nếu danh sách khác nhau giữa phòng ban hoặc người dùng, không dùng chung một khóa. Phiên bản đầu chỉ cache danh mục dùng chung mà mọi người có quyền tra cứu đều được xem; hồ sơ cá nhân và danh sách đơn nghỉ tiếp tục đọc theo quyền tại service.

Đánh đổi là thêm một thành phần vận hành và thêm nhánh dữ liệu cũ. Khi Redis dừng, tải đọc sẽ chuyển về SQL nên cần theo dõi tỉ lệ HIT, thời gian chờ và số truy vấn. Với nhóm bốn người, nhóm triển khai cache cho một loại danh mục trước; chỉ mở rộng sau khi có số liệu cho thấy lợi ích.


4 6 Luồng tra cứu dữ liệu có Redis



Hình 2 Hai nhánh cache HIT và MISS cùng đường trả kết quả qua API Gateway

Redis lỗi thì service đọc SQL; các quyết định quyền, duyệt đơn và tiến trình nhiều bước không sử dụng cache danh mục làm nguồn xác nhận.


5 Logic nghiệp vụ và cơ chế phối hợp


5 1 Hợp đồng API và kết quả xử lý

API được tổ chức theo tài nguyên; service công bố OpenAPI riêng, trong đó nêu dữ liệu bắt buộc, quyền, trạng thái đầu vào và mã lỗi. Bảng sau chọn bốn endpoint đại diện cho mỗi service. Đăng nhập và danh mục tổ chức là API bổ sung của Nhân sự; endpoint sức khỏe được tách khỏi endpoint nghiệp vụ. [1]

Service | API đại diện và quy tắc chính

Nhân sự | GET /api/nhan-vien
GET /api/nhan-vien/{id}
POST /api/nhan-vien
PATCH /api/nhan-vien/{id}
Chỉ xem / sửa theo quyền; mã trùng trả 409.

Nghỉ phép | POST /api/nghi-phep
GET /api/nghi-phep/cua-toi
PATCH /api/nghi-phep/{id}/quyet-dinh
PATCH /api/nghi-phep/{id}/huy
Đúng người và đúng trạng thái; ngày không hợp lệ trả 422.

Dự án và công việc | GET /api/du-an
POST /api/du-an/{id}/thanh-vien
POST /api/du-an/{id}/nhiem-vu
PATCH /api/nhiem-vu/{id}/trang-thai
Không giao việc ngoài phạm vi thành viên; xung đột trả 409.

Thông báo | POST /api/thong-bao
GET /api/thong-bao
GET /api/thong-bao/chua-doc/dem
PATCH /api/thong-bao/{id}/da-doc
Người gửi có quyền; chỉ người nhận thao tác hộp thư của mình.

Tạo tài nguyên thành công trả 201; truy vấn hoặc quyết định thành công trả 200. Lỗi thiếu xác thực là 401, thiếu quyền là 403, tài nguyên không tồn tại là 404. Lỗi trạng thái / phiên bản là 409; dữ liệu vi phạm điều kiện nghiệp vụ được mô tả bằng 422. Lỗi hạ tầng 503/504 có ý nghĩa khác với các lỗi này.

Phản hồi lỗi dùng cấu trúc thống nhất gồm loại lỗi, mô tả ngắn, trường dữ liệu liên quan và mã tương quan. Gateway giữ ý nghĩa lỗi do service trả về, bổ sung lỗi định tuyến / hết thời gian chờ khi cần. Nhật ký nội bộ lưu chi tiết kỹ thuật; phản hồi giao diện không chứa chuỗi kết nối hoặc thông tin SQL.


5 2 Logic tạo và quyết định đơn nghỉ phép

Khi tạo đơn, Nghỉ phép xác định người nộp từ JWT, kiểm khoảng ngày, loại nghỉ và trạng thái nhân viên rồi tra cứu người duyệt hợp lệ từ Nhân sự. Nếu không xác định được người duyệt hoặc người nộp sẽ tự duyệt, hệ thống yêu cầu bố trí người có thẩm quyền khác; không âm thầm chuyển đơn sang trạng thái đã duyệt. Thông tin người duyệt được lưu cùng đơn để xác định trách nhiệm.

Nhóm chọn bốn trạng thái đơn. Mỗi lần chuyển trạng thái là một quyết định có người thực hiện và thời điểm; không cho người gọi sửa trực tiếp trạng thái sang giá trị tùy ý. Khi thay đổi người duyệt cần một thao tác phân công riêng có lịch sử; thông tin quản lý hiện tại từ Nhân sự hỗ trợ kiểm phạm vi nhưng không tự ghi đè người đã được phân công trên đơn.

Từ trạng thái | Thao tác và điều kiện | Kết quả

Chưa có đơn | Người nộp hợp lệ; ngày đúng; có người duyệt | Chờ xét duyệt

Chờ xét duyệt | Người được phân công / ủy quyền hợp lệ chấp thuận | Đã duyệt

Chờ xét duyệt | Người có thẩm quyền từ chối, lưu nhận xét | Từ chối

Chờ xét duyệt | Chính người nộp yêu cầu hủy | Đã hủy

Đã kết thúc | Duyệt / từ chối / hủy theo thao tác thông thường | 409, giữ nguyên đơn

Khi quyết định đơn, service đọc trạng thái và phiên bản, kiểm quyền rồi ghi quyết định, lịch sử và sự kiện Outbox trong cùng transaction. Nếu hủy và duyệt đến đồng thời, chỉ một cập nhật đúng phiên bản và trạng thái chờ được commit. Yêu cầu còn lại nhận 409; hệ thống không tạo hai kết quả cuối cho một đơn.

Sự kiện đơn mới gửi cho người duyệt; sự kiện quyết định gửi cho người nộp. API hoàn tất sau commit của Nghỉ phép, còn tạo tin trong hộp thư diễn ra sau đó. Nếu thông báo bị chậm, đơn đã duyệt vẫn có thể được tra cứu ở API Nghỉ phép. Phép năm, ngày lễ, nghỉ nửa ngày và quy đổi lương giữ nguyên là phần mở rộng, không được suy ra từ trạng thái phê duyệt.


5 3 Logic giao việc và nghiệm thu kết quả

Quản lý chỉ giao nhiệm vụ trong dự án mình phụ trách. Người nhận phải là thành viên phù hợp, hồ sơ nhân viên đủ điều kiện và hạn hoàn thành không trước ngày bắt đầu. Dự án lấy định danh người giao từ phiên xác thực, kiểm quan hệ dự án và thành viên từ database của mình; thông tin trạng thái nhân viên cần thiết được tra cứu từ Nhân sự. Không chấp nhận một DuAnId khác chỉ vì người gọi đã sửa dữ liệu gửi lên.

Trạng thái hiện tại | Người thao tác và điều kiện | Trạng thái tiếp theo

Chưa nhận | Người được giao xác nhận bắt đầu | Đang làm

Đang làm | Người được giao nộp nội dung kết quả | Chờ đánh giá

Chờ đánh giá | Quản lý dự án duyệt đúng phiên bản kết quả | Đã đóng

Chờ đánh giá | Quản lý yêu cầu bổ sung và lưu nhận xét | Đang làm

Đã đóng | Sửa trạng thái theo thao tác thông thường | 409, giữ nguyên

Tiến độ 100 phần trăm không tự động đóng nhiệm vụ; đóng chỉ hợp lệ sau khi có kết quả và người có quyền nghiệm thu. Việc cập nhật nhiệm vụ, lưu lịch sử trạng thái / nhận xét và tạo Outbox được thực hiện trong một transaction của Dự án. rowversion bảo vệ việc quản lý đang đánh giá một bản kết quả trong khi người thực hiện vừa sửa; xung đột yêu cầu tải lại thay vì âm thầm nghiệm thu bản khác.

Khi đổi người nhận hoặc gỡ thành viên, service phải xử lý các nhiệm vụ đang mở. Phiên bản đầu từ chối gỡ người còn nhiệm vụ chưa bàn giao với lỗi 409. Bàn giao và cập nhật người nhận diễn ra trong giao dịch cục bộ; lệnh giao việc và lệnh gỡ thành viên cùng phối hợp khóa bản ghi thành viên để không phát sinh nhiệm vụ mới ngay sau kiểm tra. Đây là điều kiện liên nhiều hàng nên chỉ kiểm rowversion trên nhiệm vụ là chưa đủ.

Sau khi giao việc hoặc nộp kết quả thành công, Outbox phát sự kiện tới Thông báo cho người nhận hoặc quản lý. Người dùng vẫn tra cứu trạng thái chính tại Dự án ngay cả khi tin đến chậm. Đánh đổi của việc giữ dự án, thành viên và nhiệm vụ chung một service là service có nhiều chức năng hơn, nhưng nhóm có thể bảo vệ các quy tắc này bằng giao dịch cục bộ và giảm số bước phối hợp phân tán.


5 4 Luồng quyết định đơn và tạo thông báo



Hình 3 Transaction nghiệp vụ và nhánh sự kiện bất đồng bộ có Outbox và consumer chống trùng

Publisher confirm xác nhận phía broker đã nhận theo cấu hình; ACK xác nhận consumer đã xử lý. Hai cơ chế độc lập và đều không phải trạng thái người dùng đã đọc tin. [7]


5 5 Outbox và cơ chế lưu hộp thư bền

Nếu chỉ lưu quyết định rồi gửi RabbitMQ, service có thể dừng giữa hai bước và bỏ mất sự kiện. Nhóm chọn Transactional Outbox: sự kiện chờ gửi nằm trong database nghiệp vụ và được commit cùng thay đổi. Tác vụ nền đọc các sự kiện chưa gửi, chuyển tới broker rồi cập nhật trạng thái gửi. Cơ chế này giải quyết khoảng trống giữa ghi dữ liệu và phát sự kiện mà không cần transaction chung giữa SQL và RabbitMQ. [6]

Thông điệp có mã sự kiện, loại, định danh đơn / dự án, phiên bản, thời điểm, định danh người nhận và mã tương quan. Chỉ gửi dữ liệu cần cho thông báo; không sao chép toàn bộ hồ sơ hoặc lý do nhạy cảm. Publisher dùng confirm, kiểm thông điệp không được định tuyến và chỉ đánh dấu đã gửi khi điều kiện phát thành công được xác nhận. Queue / exchange bền và thông điệp persistent là cấu hình đi kèm. [11] [12]

Consumer Thông báo ghi nội dung, các bản ghi người nhận và mã đã xử lý trong một transaction cục bộ. Mã sự kiện có ràng buộc duy nhất; bản ghi người nhận cũng không được lặp cho cùng một tin. Nếu nhận lại mã đã xử lý, consumer bỏ qua tạo tin và xác nhận bản đã hoàn tất. ACK chỉ gửi sau commit, vì xác nhận sớm có thể làm mất thông báo khi việc lưu DB thất bại. [7]

Đánh đổi là thông điệp vẫn có thể được gửi lặp, chẳng hạn publisher đã phát nhưng chết trước khi ghi trạng thái Outbox. Nhóm thiết kế theo khả năng giao lại và xử lý có tính lặp an toàn, không tuyên bố xử lý đúng một lần tuyệt đối. Lỗi tạm thời dùng retry có khoảng chờ và giới hạn; quá ngưỡng chuyển hàng đợi lỗi DLQ. Xử lý lại từ DLQ vẫn giữ mã sự kiện để không tạo bản sao. [11]

Gửi tin nội bộ trực tiếp là API của Thông báo. Service kiểm quyền gửi và tra cứu tập người nhận từ Nhân sự / Dự án trước khi lưu; danh sách nhận được chốt tại thời điểm phát hành. Mỗi người có trạng thái đọc và thời điểm đọc riêng. Đánh dấu đã đọc lần nữa giữ nguyên kết quả; một người đọc không thay đổi trạng thái của người khác. Nhánh gửi sự kiện chậm không hủy một nghiệp vụ chính đã commit.

Nếu nhiều sự kiện cùng liên quan một đối tượng, phiên bản giúp phát hiện sự kiện cũ hoặc đến sai thứ tự. Hộp thư vẫn có thể lưu lịch sử, nhưng trạng thái hiển thị hiện tại phải theo quy tắc phiên bản; RabbitMQ không được xem là bảo đảm thứ tự toàn cục khi có nhiều consumer và gửi lại.


5 6 Tiếp nhận nhân viên bằng tiến trình nhiều bước

Tiếp nhận gồm tạo hồ sơ tại Nhân sự và thêm thành viên tại Dự án. Hai database độc lập nên nhóm chọn điều phối kiểu Saga tại Nhân sự: lưu tiến trình bền, thực hiện từng giao dịch cục bộ và có bước bù trừ khi đã xác định phải kết thúc thất bại. Gateway chuyển yêu cầu vào điều phối viên, không nắm tiến trình nghiệp vụ. [8]

Trước hết, Nhân sự kiểm quyền HR và mã yêu cầu chống trùng rồi ghi hồ sơ PENDING cùng tiến trình. Sau đó, service gọi lệnh tiếp nhận nội bộ của Dự án bằng cùng mã yêu cầu. Dự án kiểm danh tính service gọi, dự án hợp lệ và quy tắc thành viên; ghi kết quả cục bộ. Ngoại lệ cho hồ sơ PENDING chỉ áp dụng cho lệnh nội bộ đúng tiến trình, không mở rộng sang API thêm thành viên thông thường.

Khi bước Dự án thành công đã được xác nhận, Nhân sự chuyển hồ sơ ACTIVE, tiến trình COMPLETED và ghi Outbox trong cùng transaction. Thành viên chưa được thực hiện nghiệp vụ khi hồ sơ Nhân sự chưa ACTIVE. Nếu lưu hoàn tất bị lỗi sau khi Dự án đã xử lý, tiến trình được giữ để thử lại / đối soát; không mặc nhiên xóa thành viên vừa được tạo.

Kết quả biết được | Quyết định và dữ liệu giữ lại

Thành công xác nhận | Hoàn tất tiến trình, trả 201; phát sự kiện sau commit.

Lỗi nghiệp vụ xác định | Ghi lý do; nếu cần bù trừ thì hoàn tác thành viên trước, xử lý hồ sơ tạm sau.

Timeout / mất phản hồi | Giữ PENDING, trả 202 nếu còn trong ngân sách phản hồi; cung cấp địa chỉ tra cứu theo mã yêu cầu.

Bù trừ chưa hoàn tất | Lưu bước đang treo; thử lại an toàn; không báo đã hủy xong.

Idempotency-Key được ràng buộc với người gọi, loại thao tác và dấu nhận diện nội dung. Cùng mã và cùng nội dung trả tiến trình / kết quả đã có; cùng mã nhưng nội dung khác bị từ chối. Cả hai service lưu mã và kết quả trong SQL, có ràng buộc duy nhất. Khi mất phản hồi, tác vụ nền tra cứu Dự án theo mã: đã làm thì đi tiếp, chưa nhận thì gửi lại cùng mã, chưa rõ thì tiếp tục theo dõi.

Đánh đổi là có thời gian hồ sơ còn PENDING và cần cơ chế đối soát. Ngưỡng thử lại tự động có thể chuyển tiến trình sang cần xử lý thủ công, nhưng không biến kết quả chưa biết thành thất bại chắc chắn. Nếu Gateway hết thời gian chờ trước phản hồi 202, giao diện vẫn tra cứu mã đã gửi thay vì tạo lần tiếp nhận mới.


5 7 Sơ đồ kết quả và đối soát của luồng tiếp nhận



Hình 4 Phân biệt lỗi xác định với kết quả chưa biết và bù trừ theo thứ tự ngược

Redis không giữ bản duy nhất của tiến trình; việc xác định hoàn tất, thất bại hoặc đang bù trừ dựa vào dữ liệu lưu bền tại service điều phối.


5 8 Timeout retry và Circuit Breaker

Mỗi API liên service có giới hạn thời gian chờ và ngân sách cho toàn yêu cầu. Retry chỉ dùng cho lỗi tạm thời và thao tác đủ điều kiện lặp an toàn; lỗi 4xx không được thử lại như lỗi mạng. Với lệnh tạo / thay đổi dữ liệu, chỉ gửi lại khi có mã yêu cầu và kết quả chống trùng. Nhóm đặt retry tại phía gọi có hiểu ngữ cảnh, tránh Gateway và service cùng nhân số lần gọi. [9]

Tham số khởi điểm | Chính sách để thử nghiệm

Tra cứu REST nội bộ | Timeout mỗi lần 1,5 giây; tối đa một lần thử lại, chờ 250 ms cộng nhiễu ngẫu nhiên; ngân sách toàn lời gọi tối đa 3,5 giây.

Lệnh tiếp nhận | Timeout bước Dự án 2 giây; chưa rõ kết quả thì lưu PENDING và chuyển đối soát, không tạo mã mới.

Ngân sách phía ngoài | Điều phối viên phản hồi trước mốc 5 giây; Gateway chờ tối đa 6 giây; bộ đếm toàn yêu cầu có thể dừng sớm hơn từng lần gọi.

Circuit Breaker | Minh họa mở sau 5 lỗi hạ tầng liên tiếp, ngừng gọi 10 giây rồi cho một lần thăm dò; tham số sẽ điều chỉnh sau đo.

Circuit Breaker đặt tại HTTP client của service gọi. Trạng thái đóng cho phép gọi; mở từ chối nhanh để tránh tiếp tục dồn tải vào phụ thuộc đang lỗi; nửa mở thăm dò khả năng phục hồi. Lỗi nhập liệu và thiếu quyền không tính vào lỗi hạ tầng làm mở mạch. Khi mạch mở, service phản hồi không sẵn sàng hoặc giữ tiến trình PENDING theo ngữ cảnh, không trả dữ liệu nghiệp vụ suy đoán. [10]

Service không kết nối được / mạch mở trả 503; đã gửi yêu cầu nhưng hết thời gian chờ có thể trả 504 hoặc 202 nếu đã ghi nhận tiến trình còn xử lý. Một phản hồi 504 không chứng minh giao dịch bên kia chưa commit. Ngay cả khi yêu cầu HTTP đã kết thúc, tiến trình bền vẫn cần được đối soát theo mã yêu cầu.

Các mốc trên là cấu hình dự kiến, chưa phải số liệu hiệu năng. Retry làm tăng số lần gọi và thời gian chờ; Circuit Breaker có thể từ chối một yêu cầu trong thời gian phụ thuộc vừa phục hồi. Nhóm chấp nhận đánh đổi này để giới hạn tài nguyên chờ và sẽ đo lại trên máy chạy demo.


5 9 Quan sát hệ thống và kịch bản kiểm chứng

Mã tương quan đi từ Gateway qua API nội bộ và sự kiện, giúp ghép các bước của một thao tác. Nhật ký ghi service, thao tác, trạng thái tiến trình, thời gian xử lý, số lần thử và loại lỗi; không ghi mật khẩu, token nguyên vẹn hoặc toàn bộ hồ sơ cá nhân. MaYeuCau chống trùng và CorrelationId truy vết có vai trò khác nhau, không thay thế cho nhau.

Mỗi service có endpoint sức khỏe; kiểm sống của tiến trình được phân biệt với khả năng phục vụ API. Redis lỗi có thể chỉ làm mất tối ưu cache; RabbitMQ lỗi có thể làm tăng Outbox chờ, trong khi API nghỉ phép vẫn ghi được quyết định. Khi database chính không dùng được, service không nên tự báo sẵn sàng thực hiện nghiệp vụ cần ghi dữ liệu.

Kịch bản dự kiến | Điều kiện cần quan sát và tiêu chí đạt

Tắt Dự án khi tiếp nhận | Thời gian phản hồi có giới hạn; có tiến trình PENDING; bật lại thì đối soát, không trùng hồ sơ hoặc thành viên.

Dự án ghi xong nhưng trả chậm | Giao diện chưa báo hoàn tất; tra cứu cùng mã tìm được kết quả đã có; chỉ có một lần phân thành viên.

Tắt RabbitMQ rồi bật lại | Đơn đã quyết định vẫn truy vấn được; Outbox còn chờ; sau phục hồi, người nhận có một thông báo đúng sự kiện.

Hai người quyết định một đơn | Chỉ một kết quả cuối được commit; yêu cầu xung đột nhận 409; lịch sử và Outbox không bị nhân đôi.

Tắt Redis và thử khóa hết hạn | Luồng đọc chuyển sang SQL; không bỏ kiểm quyền; ghi số truy vấn SQL và độ trễ khi có / không có cache.

Với cùng dữ liệu và tải thử, nhóm sẽ ghi thời gian trung vị, p95, số phản hồi theo mã trạng thái, số bản ghi trùng, độ dài Outbox / queue và thời gian phục hồi. Mỗi thử nghiệm lưu điều kiện gây lỗi, cấu hình trước / sau và kết quả quan sát. Đây là kế hoạch kiểm chứng giữa kỳ; các số đo thực nghiệm được bổ sung khi hệ thống đã triển khai. [1]

Ưu tiên kiểm chứng các bất biến: không duyệt trái quyền; mỗi đơn chỉ có một quyết định cuối; một mã tiếp nhận không tạo trùng; mỗi sự kiện không tạo lặp tin cho cùng người nhận. Các kiểm tra này giúp đánh giá thiết kế theo hành vi nhìn thấy được thay vì chỉ liệt kê công nghệ.


Tài liệu tham khảo

[1] Tài liệu yêu cầu bài tập lớn học phần Phát triển phần mềm hướng dịch vụ, tài liệu học phần cung cấp.

[2] Microsoft Learn. Data sovereignty per microservice.

[3] Microsoft Learn. Resource based authorization in ASP.NET Core.

[4] Microsoft Learn. Handling concurrency conflicts in EF Core.

[5] Microsoft Azure Architecture Center. Cache Aside pattern.

[6] AWS Prescriptive Guidance. Transactional outbox pattern.

[7] RabbitMQ Documentation. Consumer acknowledgements and publisher confirms.

[8] Microsoft Azure Architecture Center. Saga distributed transactions pattern.

[9] Microsoft Azure Architecture Center. Retry pattern.

[10] Microsoft Azure Architecture Center. Circuit Breaker pattern.

[11] RabbitMQ Documentation. Reliability guide.

[12] RabbitMQ Documentation. Publishers and message routing.

Các tài liệu trực tuyến được đối chiếu ngày 10 tháng 11 năm 2026.
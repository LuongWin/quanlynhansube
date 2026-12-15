# Tải file và ảnh dùng chung

Thư viện `src/DichVu/TepTin.DungChung` được tham chiếu bởi Nhân sự, Nghỉ phép, Dự án và Thông báo. Không thêm service nghiệp vụ thứ năm hoặc database dùng chung. Các API chia sẻ mã kiểm tra/quét/lưu file; mỗi API sở hữu thư mục và volume riêng.

## Những phần được kế thừa và điều chỉnh

- Giữ giới hạn ảnh 5 MB, tài liệu 25 MB, kiểm tra nội dung đầu file và tên lưu ngẫu nhiên.
- Đối chiếu magic bytes với đúng đuôi ảnh, thay vì chấp nhận một trong các loại ảnh bất kể đuôi.
- Chỉ nhận JPG/JPEG, PNG, WebP, PDF, TXT, CSV, DOCX, XLSX, PPTX. Không mang nguyên danh sách chat cũ gồm Office nhị phân và file nén sang các nghiệp vụ mới. TXT/CSV phải là văn bản UTF-8.
- Office phải có cấu trúc OOXML tương ứng; chặn macro/đối tượng nhúng nhận diện qua tên entry, đường dẫn lạ, quá 2.000 entry hoặc dung lượng bung trên 100 MB. Không giải nén file người dùng lên filesystem.
- File được lưu tạm ngoài `wwwroot`, kiểm tra số byte thực nhận, kiểm tra định dạng rồi quét mã độc. Chỉ sau kết quả xác nhận sạch mới có file và metadata dùng để tải xuống. Lỗi hoặc upload bị hủy sẽ dọn file tạm.
- Mã cũ chỉ gọi Defender trong luồng chat và bỏ qua quét khi không thấy CLI; API ảnh cũ không gọi scanner. Bản mới quét cả ảnh và tài liệu, không coi bộ quét vắng mặt là kết quả an toàn.

Kiểm tra header/OOXML và antivirus không phải giải pháp phát hiện mọi nội dung độc hại hay trình phân tích đầy đủ mọi định dạng.

## API và phân quyền

Tệp cá nhân của mỗi service qua Gateway:

| Service | Đường dẫn |
| --- | --- |
| Nhân sự | `/api/nhan-su/tep-tin` |
| Nghỉ phép | `/api/nghi-phep/tep-tin` |
| Dự án | `/api/du-an/tep-tin` |
| Thông báo | `/api/thong-bao/tep-tin` |

Mỗi đường dẫn hỗ trợ POST multipart với trường `file` (201), GET danh sách (200), GET `/{id}` để tải xuống (200), DELETE `/{id}` (204). Dùng ID tài khoản từ JWT đã xác minh; không nhận ID chủ file do client gửi. Người khác không liệt kê/đọc/xóa được file trong phạm vi cá nhân. Không công khai thư mục tài liệu qua static middleware.

Tệp công việc: `/api/giaoviec/{id}/tep-dinh-kem`, cùng bốn thao tác trên. Mỗi thao tác đều kiểm tra quyền tài nguyên qua service Dự án. Quyền đọc theo chính sách đọc công việc hiện tại, gồm viewer của dự án công khai; chỉ người thực hiện hoặc quản lý dự án được tải thêm. Khi xóa còn phải là chủ file hoặc quản lý. Không ghi khi dự án dừng/kết thúc hoặc công việc đã đóng.

Ảnh hồ sơ giữ API và cấu trúc response FE đang dùng:

- POST `/api/file/upload-anh-dai-dien` và `/api/file/upload-anh-the`.
- `filePath` vẫn thuộc `/uploads/employee-avatars/` hoặc `/uploads/employee-cards/`. Các ảnh này tiếp tục hiển thị công khai theo thiết kế hồ sơ cũ.
- API xóa chỉ nhận tên GUID và các thư mục ảnh hồ sơ đã định nghĩa; không còn xóa một đường dẫn tùy ý trong webroot.

API trả 400 khi tên/nội dung rỗng hoặc upload thiếu dữ liệu; 413 khi quá dung lượng; 415 khi định dạng không được nhận hoặc header không khớp; 422 khi scanner từ chối; 503 khi scanner chưa sẵn sàng; 504 khi quá 20 giây quét. Không retry POST tự động để tránh nhân đôi file.

## Lưu trữ và chạy

File tài liệu và metadata JSON cùng nằm trong `DuLieuTep`, ngoài webroot. Metadata chứa ID, tên gốc, loại MIME do server xác định, kích thước, thời điểm và chủ file. Không thay đổi schema database trong tính năng này. Sao lưu/khôi phục cần giữ cả file `.dat` lẫn `.json`; các file này bị Git bỏ qua.

Docker dùng các volume `tep-nhansu`, `tep-nghiphep`, `tep-duan`, `tep-thongbao`; ảnh hồ sơ dùng tiếp `anh-nhan-su`. ClamAV là hạ tầng quét dùng chung, không lưu dữ liệu nghiệp vụ. Các API chỉ gửi nội dung cần quét qua INSTREAM. API Docker chờ health của ClamAV trước khi chạy.

```powershell
docker compose --env-file .env.bon-service -f docker-compose.yml -f docker-compose.bon-service.yml up -d --build
```

Máy hiện tại dùng SQL Server Windows, nên chạy:

```powershell
./Scripts/ChaySqlWindows.ps1
```

Script khởi động Redis, RabbitMQ, ClamAV và các API. ClamAV nội bộ container tại `clamav:3310`; cổng host chỉ mở loopback `127.0.0.1:13310`. Script API Windows thiết lập đúng địa chỉ này. Không mở cổng scanner ra mạng ngoài.

Cấu hình hỗ trợ `TepTin:ThuMuc`, `TepTin:ClamAv:MayChu`, `TepTin:ClamAv:Cong`. Có thể chọn `TepTin:BoQuet=Defender` khi chạy Windows có Defender CLI; không kiểm chứng provider Defender trong đợt này. Provider mặc định là ClamAV, đã kiểm tra thực tế. Khi chưa cài/chạy scanner, API đọc dữ liệu vẫn hoạt động, upload trả lỗi rõ ràng.

## Giao diện dùng lại

FE có `TepTinService` và component standalone `app-tep-dinh-kem`. Đã gắn component vào modal chi tiết công việc, hỗ trợ chọn file, hiển thị lỗi quét, danh sách, tải xuống có cookie xác thực và xóa. Ảnh đại diện tiếp tục dùng giao diện nhân sự hiện có.

Đã gắn component vào đơn nghỉ phép, modal xét duyệt, hộp thư, lịch sử gửi và bảng thông báo dự án/phòng ban. Sau khi tạo đơn hoặc gửi tin, mở chi tiết để bổ sung tệp; việc thêm tệp không gửi lại đơn hay phát lại thông báo. Giao diện đọc quyền từ backend qua `duongDanQuyen`; mỗi thao tác ghi vẫn kiểm tra lại tại server.

| Nghiệp vụ | Xem/tải xuống | Thêm/xóa |
| --- | --- | --- |
| `/api/don-tu/{id}/tep-dinh-kem` | Người nộp, người duyệt được phân công, ADMIN/DIRECTOR theo phạm vi lịch sử hiện tại | Chỉ người nộp, khi đơn còn chờ xét duyệt |
| `/api/thong-bao/{id}/tep-dinh-kem` | Người gửi hoặc người nhận có hộp thư của đúng thông báo | Chỉ người gửi tin thủ công |

Cả hai route có thêm GET `/quyen`. ID dùng cho thông báo là `thongBaoId`, không phải ID bản ghi hộp thư. Role ADMIN/DIRECTOR/MANAGER không tự mở được tệp thông báo ngoài phạm vi người gửi/người nhận. Tin hệ thống không cho người dùng thêm/xóa tệp. Tài liệu nghỉ phép không được sao chép sang sự kiện thông báo.

Kho kiểm tra lại quyền/trạng thái sau khi scanner xử lý và trước khi công bố file. Repository đọc lại bản ghi bằng `AsNoTracking` để tránh dùng trạng thái đơn cũ trong cùng request. Nếu đơn đã được xử lý trong lúc quét, trả 409 và dọn file tạm.

## Kiểm tra

```powershell
dotnet test KiemThu/TepTin.DungChung/TepTin.DungChung.csproj -c Release
./Scripts/KiemTraTaiLenTep.ps1
```

Bộ NUnit dùng xác thực kiểm thử được kiểm soát để kiểm tra cách ly chủ file; kiểm tra quyền công việc bằng service thật với repository giả, không ghi database. Có phép thử kết nối ClamAV thật nhận file sạch và từ chối mẫu EICAR ghép trong RAM. Những phép thử atomic cleanup mô phỏng scanner từ chối/mất kết nối. Cần ClamAV chạy ở cổng loopback 13310 để chạy đủ bộ.

Script HTTP đăng nhập thật qua Gateway, kiểm tra CRUD file của cả bốn service và upload/hiển thị/xóa ảnh đại diện. Script tự xóa file thử, không cập nhật hồ sơ hoặc tạo dữ liệu nghiệp vụ. Mặc định dùng tài khoản demo của README; có thể truyền `TenDangNhap` và đặt biến môi trường `HRM_KIEM_THU_MAT_KHAU` khi tài khoản demo đã đổi.

Kết quả nền upload: 34/34 kiểm tra NUnit; 32/32 kiểm tra HTTP qua Gateway. Sau khi bổ sung hai nghiệp vụ: 53/53 kiểm tra tự động đạt, gồm cách ly bản ghi, người duyệt chỉ đọc, người nhận chỉ đọc, role quản trị không vượt phạm vi, khóa sau duyệt/từ chối/hủy và trạng thái đổi trong lúc quét. Build BE/FE thành công.

Đợt kiểm tra trực tiếp bổ sung đạt 19/19 phép kiểm tra HTTP qua Gateway với JWT có chữ ký, hai database và ClamAV thật. Token kiểm thử chỉ giữ trong RAM; fixture tạo trực tiếp trong hai database mới bằng GUID riêng để kiểm tra API tệp, không phát sự kiện nghiệp vụ. Bộ thử xóa đúng bản ghi/hộp thư/file fixture trong `finally`; không sửa hồ sơ Nhân sự hoặc dữ liệu có sẵn.

```powershell
dotnet test KiemThu/TepTin.DungChung/TepTin.DungChung.csproj -c Release --filter FullyQualifiedName~KiemTraDinhKemTrucTiep
```

Phép thử trực tiếp là explicit, yêu cầu cấu hình Development local và API đang chạy; không tự chạy cùng bộ unit/integration mặc định. Bằng chứng local: `KiemTraChay/TepTin/DinhKemNghiepVu.trx`, `DinhKemTrucTiep.trx`, `HTTPNghiepVu.json`.

Đã tạm dừng ClamAV thật, gửi file hợp lệ qua Gateway: nhận HTTP 503, số file trước/sau đều bằng 0; sau đó khởi động lại scanner. Bằng chứng: `KiemTraChay/TepTin/MatBoQuet.json`.

Tham chiếu triển khai: [hướng dẫn upload của Microsoft](https://learn.microsoft.com/aspnet/core/mvc/models/file-uploads), [giao thức ClamD](https://docs.clamav.net/manual/Usage/ClamdProtocol.html), [image Docker ClamAV](https://docs.clamav.net/manual/Installing/Docker.html).

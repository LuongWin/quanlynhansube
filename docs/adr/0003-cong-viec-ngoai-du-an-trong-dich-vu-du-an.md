# Lưu Công việc ngoài dự án trong DuAn.Api và cho phép tự hoàn tất việc cá nhân tự tạo

Phân hệ Quản lý công việc hỗ trợ song song **Công việc dự án** (3 tầng chặt `Dự án → Giai đoạn → Công việc`) và **Công việc ngoài dự án** phục vụ 2 menu con cấp trên/cấp dưới. Chúng ta quyết định giữ cả hai loại công việc trong cùng `DuAn.Api` với ràng buộc cặp `(DuAnId IS NULL AND GiaiDoanId IS NULL) OR (DuAnId IS NOT NULL AND GiaiDoanId IS NOT NULL)` và chỉ cho phép **Tự hoàn tất** đối với **Công việc ngoài dự án** do chính người thực hiện tự tạo, thay vì tách thành microservice thứ 5 (`CongViec.Api`) hoặc bắt buộc quản lý duyệt từng đầu việc cá nhân.

## Considered Options

- **Tách `CongViec.Api` thành microservice thứ 5:** Sạch hơn về mặt tách dự án và việc hành chính, nhưng phá vỡ cấu trúc 4 service đã chốt cho nhóm 4 người và nhân đôi hạ tầng đồng bộ thành viên/quyền.
- **Bắt buộc Trưởng phòng duyệt chấm điểm cả việc cá nhân tự tạo ngoài dự án:** Giữ nguyên quy tắc không tự duyệt tuyệt đối nhưng gây tắc nghẽn trải nghiệm cho các đầu việc tự quản lý cá nhân.

## Consequences

- Không phát sinh thêm microservice hay DB mới; giữ nguyên mô hình 3 tầng chặt (không có Backlog mập mờ) cho mọi công việc gắn dự án.
- Mọi truy vấn thống kê tiến độ dự án và giai đoạn chỉ tính các bản ghi có `DuAnId IS NOT NULL`, còn menu **Quản lý & Giao việc** / **Công việc cá nhân** hợp nhất cả hai loại theo đúng phạm vi quyền.

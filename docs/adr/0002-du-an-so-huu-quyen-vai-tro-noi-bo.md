# DuAn.Api sở hữu cấu hình quyền theo vai trò dự án nội bộ

Hệ thống có hai tầng vai trò độc lập: `Vai trò hệ thống` (`ADMIN`, `DIRECTOR`, `MANAGER`, `USER`) ở cấp tổ chức và `Vai trò dự án` (`PM`, `TeamLead`, `Member`, `QA`, `BA`) chỉ có ý nghĩa bên trong một dự án cụ thể. Chúng ta quyết định để `NhanSu.Api` chỉ sở hữu quyền của `Vai trò hệ thống` và cơ cấu phòng ban, còn `DuAn.Api` sở hữu bảng và API cấu hình mẫu quyền cho `Vai trò dự án`.

## Considered Options

- **Gom bảng `QuyenVaiTroDuAn` về `NhanSu.Api`:** Tập trung toàn bộ ma trận cấu hình quyền vào một service duy nhất, nhưng làm rò rỉ khái niệm `VaiTroDuAn` của miền Dự án sang miền Nhân sự và khiến `NhanSu.Api` tiếp tục phình thành God Service.

## Consequences

- Ranh giới Bounded Context sạch: thay đổi hoặc thêm `Vai trò dự án` chỉ nằm trọn trong `DuAn.Api`.
- Màn hình cấu hình phân quyền Dự án trên Frontend sẽ gọi 2 nhóm API qua Gateway (grant vai trò hệ thống tới `NhanSu.Api`, grant mẫu vai trò dự án tới `DuAn.Api`), cả hai đều bảo vệ bằng quyền quản trị phân quyền và `ETag`/`If-Match`.

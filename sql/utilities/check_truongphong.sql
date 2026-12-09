-- Kiểm tra Trưởng phòng của "Phòng Công Nghệ Thông Tin"
SELECT 
    pb.Id as PhongBanId,
    pb.TenPhongBan,
    pb.TruongPhongId,
    nv.Id as NhanVienId_TP,
    nv.MaNhanVien as MaNV_TP,
    nv.HoTen as HoTen_TP
FROM PhongBan pb
LEFT JOIN NhanVien nv ON pb.TruongPhongId = nv.Id
WHERE pb.TenPhongBan LIKE N'%Công Nghệ Thông Tin%';

-- Kiểm tra ID của Bùi Gia Duy
SELECT 
    Id as NhanVienId,
    MaNhanVien,
    HoTen,
    PhongBanId
FROM NhanVien
WHERE HoTen LIKE N'%Bùi Gia Duy%' OR MaNhanVien = 'NV-0001';

-- Nếu chưa set, chạy lệnh này:
-- UPDATE PhongBan 
-- SET TruongPhongId = (SELECT Id FROM NhanVien WHERE MaNhanVien = 'NV-0001' AND DaXoa = 0)
-- WHERE TenPhongBan LIKE N'%Công Nghệ Thông Tin%';

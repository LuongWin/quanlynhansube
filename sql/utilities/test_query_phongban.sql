-- Kiểm tra PhongBan và Trưởng phòng
SELECT 
    pb.Id as PhongBanId,
    pb.TenPhongBan,
    pb.TruongPhongId,
    nv.HoTen as TenTruongPhong,
    nv.MaNhanVien as MaTruongPhong,
    COUNT(nv2.Id) as SoLuongNhanVien
FROM PhongBan pb
LEFT JOIN NhanVien nv ON pb.TruongPhongId = nv.Id
LEFT JOIN NhanVien nv2 ON nv2.PhongBanId = pb.Id AND nv2.DaXoa = 0
WHERE pb.DaXoa = 0
GROUP BY pb.Id, pb.TenPhongBan, pb.TruongPhongId, nv.HoTen, nv.MaNhanVien
ORDER BY pb.TenPhongBan;

-- Kiểm tra NhanVien trong phòng ban
SELECT 
    nv.Id as NhanVienId,
    nv.MaNhanVien,
    nv.HoTen,
    pb.TenPhongBan,
    nv.PhongBanId,
    nv.QuanLyTrucTiepId,
    nv2.HoTen as TenQuanLyTrucTiep
FROM NhanVien nv
LEFT JOIN PhongBan pb ON nv.PhongBanId = pb.Id
LEFT JOIN NhanVien nv2 ON nv.QuanLyTrucTiepId = nv2.Id
WHERE nv.DaXoa = 0
ORDER BY pb.TenPhongBan, nv.HoTen;

-- Kiểm tra Đơn từ
SELECT TOP 10
    dt.Id,
    nv1.HoTen as NguoiGui,
    nv1.MaNhanVien as MaNguoiGui,
    dt.NguoiDuyetId,
    nv2.HoTen as NguoiDuyet,
    nv2.MaNhanVien as MaNguoiDuyet,
    dt.LoaiDon,
    dt.TrangThaiDon,
    dt.NgayTao
FROM DonTu dt
LEFT JOIN NhanVien nv1 ON dt.NhanVienId = nv1.Id
LEFT JOIN NhanVien nv2 ON dt.NguoiDuyetId = nv2.Id
WHERE dt.DaXoa = 0
ORDER BY dt.NgayTao DESC;

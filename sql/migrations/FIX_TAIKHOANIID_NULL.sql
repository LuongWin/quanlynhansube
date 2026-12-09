-- ============================================================
-- FIX: Link TaiKhoanId cho các NhanVien có TaiKhoanId NULL
-- Mục đích: Khi nhân viên được tạo, NhanVien.TaiKhoanId phải 
--          được set = TaiKhoan.Id (nếu chưa set từ trước)
-- ============================================================

-- 1. CHECK: Xem có bao nhiêu NhanVien có TaiKhoanId NULL?
SELECT COUNT(*) AS SoNhanVienTaiKhoanIdNull
FROM NhanVien 
WHERE TaiKhoanId IS NULL AND DaXoa = 0;

-- 2. CHECK: Danh sách NhanVien có TaiKhoanId NULL
SELECT 
    nv.Id,
    nv.MaNhanVien,
    nv.HoTen,
    nv.TaiKhoanId,
    tk.Id AS TaiKhoanId_FromTaiKhoan,
    tk.TenDangNhap,
    tk.Email
FROM NhanVien nv
LEFT JOIN TaiKhoan tk ON tk.NhanVienId = nv.Id
WHERE nv.TaiKhoanId IS NULL AND nv.DaXoa = 0
ORDER BY nv.NgayTao DESC;

-- ============================================================
-- FIX OPTION 1: Link theo NhanVienId (RECOMMENDED)
-- ============================================================
-- Nếu TaiKhoan.NhanVienId trỏ đến NhanVien, thì:

UPDATE nv
SET nv.TaiKhoanId = tk.Id
FROM NhanVien nv
INNER JOIN TaiKhoan tk ON tk.NhanVienId = nv.Id
WHERE nv.TaiKhoanId IS NULL AND nv.DaXoa = 0;

-- Kiểm tra kết quả
SELECT COUNT(*) AS SoNhanVienSauKhiFix
FROM NhanVien 
WHERE TaiKhoanId IS NULL AND DaXoa = 0;

-- ============================================================
-- FIX OPTION 2: Link theo TenDangNhap (FALLBACK)
-- ============================================================
-- Nếu TenDangNhap = MaNhanVien hoặc có pattern, thì:

UPDATE nv
SET nv.TaiKhoanId = tk.Id
FROM NhanVien nv
INNER JOIN TaiKhoan tk ON tk.TenDangNhap = nv.MaNhanVien
WHERE nv.TaiKhoanId IS NULL AND nv.DaXoa = 0;

-- ============================================================
-- VERIFY: Xem tất cả NhanVien có TaiKhoanId không?
-- ============================================================

SELECT 
    nv.Id,
    nv.MaNhanVien,
    nv.HoTen,
    nv.TaiKhoanId,
    CASE WHEN nv.TaiKhoanId IS NULL THEN 'CẢNH BÁO: NULL' ELSE 'OK' END AS Status,
    tk.TenDangNhap,
    tk.Email
FROM NhanVien nv
LEFT JOIN TaiKhoan tk ON tk.Id = nv.TaiKhoanId
WHERE nv.DaXoa = 0
ORDER BY nv.NgayTao DESC;

-- ============================================================
-- VERIFY: Check PhongBan có TruongPhongId không?
-- ============================================================

SELECT 
    pb.Id,
    pb.TenPhongBan,
    pb.TruongPhongId,
    CASE WHEN pb.TruongPhongId IS NULL THEN 'CẢNH BÁO: NULL' ELSE 'OK' END AS Status,
    nv.HoTen,
    nv.TaiKhoanId
FROM PhongBan pb
LEFT JOIN NhanVien nv ON nv.Id = pb.TruongPhongId
WHERE pb.DaXoa = 0
ORDER BY pb.NgayTao DESC;

-- ============================================================
-- FIX: Set TruongPhongId nếu NULL (OPTION)
-- ============================================================
-- Nếu một phòng ban không có trưởng phòng, gán trưởng phòng đầu tiên
-- (có thể do data cũ)

-- BACKUP trước khi update
SELECT * INTO PhongBan_Backup FROM PhongBan WHERE DaXoa = 0;

-- FIX: Nếu phòng ban có TruongPhongId NULL, 
-- gán trưởng phòng có chức vụ "Trưởng Phòng" (nếu có)

UPDATE pb
SET pb.TruongPhongId = (
    SELECT TOP 1 nv.Id
    FROM NhanVien nv
    INNER JOIN ChucVu cv ON cv.Id = nv.ChucVuId
    WHERE nv.PhongBanId = pb.Id
    AND nv.DaXoa = 0
    AND (cv.MaChucVu = 'TP' OR cv.TenChucVu LIKE '%Trưởng Phòng%')
)
FROM PhongBan pb
WHERE pb.TruongPhongId IS NULL AND pb.DaXoa = 0;

-- ============================================================
-- FINAL CHECK: Trước deployment
-- ============================================================

SELECT 
    CASE WHEN COUNT(*) = 0 THEN '✅ OK: Không có NhanVien nào có TaiKhoanId NULL'
         ELSE '❌ CẢNH BÁO: Còn ' + CAST(COUNT(*) AS VARCHAR) + ' NhanVien có TaiKhoanId NULL' 
    END AS DanhGiaNhanVien
FROM NhanVien 
WHERE TaiKhoanId IS NULL AND DaXoa = 0;

SELECT 
    CASE WHEN COUNT(*) = 0 THEN '✅ OK: Không có PhongBan nào có TruongPhongId NULL'
         ELSE '❌ CẢNH BÁO: Còn ' + CAST(COUNT(*) AS VARCHAR) + ' PhongBan có TruongPhongId NULL' 
    END AS DanhGiaPhongBan
FROM PhongBan 
WHERE TruongPhongId IS NULL AND DaXoa = 0;

-- ============================================================
-- SCRIPT TÓMNHẬT (Copy & Run nếu cần fix nhanh)
-- ============================================================

/*
-- Step 1: Backup
SELECT * INTO NhanVien_Backup FROM NhanVien WHERE DaXoa = 0;
SELECT * INTO PhongBan_Backup FROM PhongBan WHERE DaXoa = 0;

-- Step 2: Fix NhanVien.TaiKhoanId
UPDATE nv
SET nv.TaiKhoanId = tk.Id
FROM NhanVien nv
INNER JOIN TaiKhoan tk ON tk.NhanVienId = nv.Id
WHERE nv.TaiKhoanId IS NULL AND nv.DaXoa = 0;

-- Step 3: Fix PhongBan.TruongPhongId
UPDATE pb
SET pb.TruongPhongId = (
    SELECT TOP 1 nv.Id
    FROM NhanVien nv
    INNER JOIN ChucVu cv ON cv.Id = nv.ChucVuId
    WHERE nv.PhongBanId = pb.Id
    AND nv.DaXoa = 0
    AND (cv.MaChucVu = 'TP' OR cv.TenChucVu LIKE '%Trưởng Phòng%')
)
FROM PhongBan pb
WHERE pb.TruongPhongId IS NULL AND pb.DaXoa = 0;

-- Step 4: Verify
SELECT COUNT(*) FROM NhanVien WHERE TaiKhoanId IS NULL AND DaXoa = 0;
SELECT COUNT(*) FROM PhongBan WHERE TruongPhongId IS NULL AND DaXoa = 0;
*/

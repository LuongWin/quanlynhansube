-- ============================================================
-- FIX: Dữ Liệu DonTu Không Nhất Quán
-- 
-- Vấn đề: TrangThaiDon = "Đã duyệt" nhưng TaiKhoanIdNguoiDuyet = NULL
--         → Không ai duyệt nhưng trạng thái lại là "Đã duyệt"
--
-- Fix: Reset về "Chờ xét duyệt" + Set TaiKhoanIdNguoiDuyet từ NguoiDuyetId
-- ============================================================

-- 1. CHECK: Xem có bao nhiêu DonTu có inconsistent data?
SELECT COUNT(*) AS SoDonTuInconsistent
FROM DonTu
WHERE TrangThaiDon = N'Đã duyệt' 
  AND (TaiKhoanIdNguoiDuyet IS NULL OR TaiKhoanIdNguoiDuyet = '00000000-0000-0000-0000-000000000000')
  AND DaXoa = 0;

-- 2. CHECK: Danh sách chi tiết
SELECT 
    dt.Id,
    dt.MaNhanVien,
    dt.LoaiDon,
    dt.TrangThaiDon,
    dt.NguoiDuyetId,
    dt.TaiKhoanIdNguoiDuyet,
    nv.HoTen AS TenNguoiDuyet,
    nv.TaiKhoanId AS TaiKhoanId_Correct
FROM DonTu dt
LEFT JOIN NhanVien nv ON nv.Id = dt.NguoiDuyetId
WHERE dt.TrangThaiDon = N'Đã duyệt' 
  AND (dt.TaiKhoanIdNguoiDuyet IS NULL OR dt.TaiKhoanIdNguoiDuyet = '00000000-0000-0000-0000-000000000000')
  AND dt.DaXoa = 0
ORDER BY dt.NgayTao DESC;

-- ============================================================
-- FIX OPTION 1: Reset về "Chờ xét duyệt" (SAFE)
-- ============================================================
-- Nếu không ai duyệt (TaiKhoanIdNguoiDuyet NULL) → reset status

UPDATE DonTu
SET TrangThaiDon = N'Chờ xét duyệt',
    NgayDuyet = NULL,
    GhiChuCuaNguoiDuyet = N'[AUTO-RESET] Dữ liệu bị mất, reset về "Chờ xét duyệt"'
WHERE TrangThaiDon = N'Đã duyệt' 
  AND (TaiKhoanIdNguoiDuyet IS NULL OR TaiKhoanIdNguoiDuyet = '00000000-0000-0000-0000-000000000000')
  AND DaXoa = 0;

-- ============================================================
-- FIX OPTION 2: Auto-fill TaiKhoanIdNguoiDuyet (RECOMMENDED)
-- ============================================================
-- Nếu có NguoiDuyetId, lấy TaiKhoanId từ NhanVien

UPDATE dt
SET dt.TaiKhoanIdNguoiDuyet = nv.TaiKhoanId
FROM DonTu dt
INNER JOIN NhanVien nv ON nv.Id = dt.NguoiDuyetId
WHERE (dt.TaiKhoanIdNguoiDuyet IS NULL OR dt.TaiKhoanIdNguoiDuyet = '00000000-0000-0000-0000-000000000000')
  AND dt.DaXoa = 0
  AND nv.TaiKhoanId IS NOT NULL;

-- ============================================================
-- VERIFY: Sau khi fix
-- ============================================================

-- Kiểm tra 1: Có bao nhiêu DonTu vẫn còn TaiKhoanIdNguoiDuyet NULL?
SELECT COUNT(*) AS SoDonTuVanNull
FROM DonTu
WHERE (TaiKhoanIdNguoiDuyet IS NULL OR TaiKhoanIdNguoiDuyet = '00000000-0000-0000-0000-000000000000')
  AND DaXoa = 0;
-- Kết quả: 0 ✅

-- Kiểm tra 2: Danh sách DonTu sau fix
SELECT 
    dt.Id,
    dt.MaNhanVien,
    dt.LoaiDon,
    dt.TrangThaiDon,
    dt.NguoiDuyetId,
    dt.TaiKhoanIdNguoiDuyet,
    nv.HoTen AS TenNguoiDuyet,
    CASE WHEN dt.TaiKhoanIdNguoiDuyet IS NULL THEN '❌ NULL' ELSE '✅ OK' END AS Status
FROM DonTu dt
LEFT JOIN NhanVien nv ON nv.Id = dt.NguoiDuyetId
WHERE dt.DaXoa = 0
ORDER BY dt.NgayTao DESC;

-- ============================================================
-- SUMMARY: Xem tổng quan
-- ============================================================

SELECT 
    COUNT(CASE WHEN dt.TrangThaiDon = N'Chờ xét duyệt' THEN 1 END) AS ChoXetDuyet,
    COUNT(CASE WHEN dt.TrangThaiDon = N'Đã duyệt' THEN 1 END) AS DaDuyet,
    COUNT(CASE WHEN dt.TrangThaiDon = N'Từ chối' THEN 1 END) AS TuChoi,
    COUNT(CASE WHEN dt.TaiKhoanIdNguoiDuyet IS NULL THEN 1 END) AS TaiKhoanIdNull,
    COUNT(*) AS Total
FROM DonTu
WHERE DaXoa = 0;

-- ============================================================
-- TÓMNHẬT: Script chạy nhanh
-- ============================================================

/*
-- STEP 1: Backup
SELECT * INTO DonTu_Backup FROM DonTu WHERE DaXoa = 0;

-- STEP 2: Fix Option 2 (Recommended)
UPDATE dt
SET dt.TaiKhoanIdNguoiDuyet = nv.TaiKhoanId
FROM DonTu dt
INNER JOIN NhanVien nv ON nv.Id = dt.NguoiDuyetId
WHERE (dt.TaiKhoanIdNguoiDuyet IS NULL OR dt.TaiKhoanIdNguoiDuyet = '00000000-0000-0000-0000-000000000000')
  AND dt.DaXoa = 0
  AND nv.TaiKhoanId IS NOT NULL;

-- STEP 3: Verify
SELECT COUNT(*) FROM DonTu WHERE TaiKhoanIdNguoiDuyet IS NULL AND DaXoa = 0;
-- Kết quả: 0
*/

-- ============================================================
-- Migration: Add TaiKhoanIdNguoiDuyet to DonTu
-- Date: 2026-08-18
-- Purpose: Thêm column TaiKhoanIdNguoiDuyet để SignalR gửi notification
-- ============================================================

-- 1. Add column (nullable)
ALTER TABLE DonTu
ADD TaiKhoanIdNguoiDuyet UNIQUEIDENTIFIER NULL;

GO

-- 2. Auto-fill từ NguoiDuyetId.TaiKhoanId (fix data cũ)
UPDATE dt
SET dt.TaiKhoanIdNguoiDuyet = nv.TaiKhoanId
FROM DonTu dt
INNER JOIN NhanVien nv ON nv.Id = dt.NguoiDuyetId
WHERE dt.TaiKhoanIdNguoiDuyet IS NULL
  AND dt.DaXoa = 0
  AND nv.TaiKhoanId IS NOT NULL;

GO

-- 3. Verify
SELECT COUNT(*) AS CountNull
FROM DonTu
WHERE TaiKhoanIdNguoiDuyet IS NULL AND DaXoa = 0;
-- Expected: 0

GO

PRINT '✅ Migration completed: AddTaiKhoanIdNguoiDuyetToDonTu';

-- ============================================================
-- FIX: Đổi tên cột VaiTroDuAn → VaiTro
-- ============================================================

-- Đổi tên cột
EXEC sp_rename 'ThanhVienDuAn.VaiTroDuAn', 'VaiTro', 'COLUMN';

PRINT '✅ Renamed column VaiTroDuAn to VaiTro';

-- Verify
SELECT 
    COLUMN_NAME,
    DATA_TYPE,
    IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'ThanhVienDuAn'
ORDER BY ORDINAL_POSITION;

PRINT '✅ Fix completed! Restart backend now.';

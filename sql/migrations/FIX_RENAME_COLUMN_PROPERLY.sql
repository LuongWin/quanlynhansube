-- ============================================================
-- FIX: Đổi tên cột VaiTroDuAn → VaiTro (chỉ định table rõ ràng)
-- ============================================================

-- Cách 1: Dùng ALTER TABLE (tốt hơn sp_rename)
ALTER TABLE ThanhVienDuAn
RENAME COLUMN VaiTroDuAn TO VaiTro;

PRINT '✅ Renamed column VaiTroDuAn to VaiTro using ALTER TABLE';

GO

-- Verify
SELECT 
    COLUMN_NAME,
    DATA_TYPE,
    IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'ThanhVienDuAn'
ORDER BY ORDINAL_POSITION;

PRINT '';
PRINT '✅✅✅ Column renamed successfully!';
PRINT 'Restart backend now to apply changes.';

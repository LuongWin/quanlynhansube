-- ============================================================
-- VERIFY: Kiểm tra bảng ThanhVienDuAn có tồn tại và có cột VaiTro không
-- ============================================================

-- Check 1: Table có tồn tại không?
SELECT 
    'Table Exists Check' AS CheckType,
    CASE 
        WHEN EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'ThanhVienDuAn')
        THEN 'ThanhVienDuAn EXISTS ✅'
        ELSE 'ThanhVienDuAn NOT EXISTS ❌'
    END AS Status;

-- Check 2: Nếu có, liệt kê tất cả columns
IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'ThanhVienDuAn')
BEGIN
    PRINT 'ThanhVienDuAn columns:';
    SELECT 
        COLUMN_NAME,
        DATA_TYPE,
        IS_NULLABLE,
        COLUMN_DEFAULT
    FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_NAME = 'ThanhVienDuAn'
    ORDER BY ORDINAL_POSITION;
END
ELSE
BEGIN
    PRINT '❌ Table ThanhVienDuAn does NOT exist!';
END

-- Check 3: Cột VaiTro có tồn tại không?
SELECT 
    'VaiTro Column Check' AS CheckType,
    CASE 
        WHEN EXISTS (
            SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
            WHERE TABLE_NAME = 'ThanhVienDuAn' AND COLUMN_NAME = 'VaiTro'
        )
        THEN 'VaiTro column EXISTS ✅'
        ELSE 'VaiTro column NOT EXISTS ❌ - CẦN TẠO LẠI BẢNG'
    END AS Status;

-- Check 4: Thử SELECT để test
BEGIN TRY
    IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'ThanhVienDuAn')
    BEGIN
        EXEC('SELECT TOP 1 * FROM ThanhVienDuAn');
        PRINT '✅ Query thành công';
    END
END TRY
BEGIN CATCH
    PRINT '❌ Lỗi khi query ThanhVienDuAn:';
    PRINT ERROR_MESSAGE();
END CATCH

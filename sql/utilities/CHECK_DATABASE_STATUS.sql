-- ============================================================
-- CHECK DATABASE STATUS - Kiểm tra migration đã chạy chưa
-- ============================================================

-- Check 1: DuAn table có LoaiDuAn và NguoiTaoId chưa?
SELECT 
    'DuAn Columns' AS CheckName,
    COLUMN_NAME, 
    DATA_TYPE,
    IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME = 'DuAn' 
  AND COLUMN_NAME IN ('LoaiDuAn', 'NguoiTaoId');

-- Check 2: LoaiDuAn có giá trị NULL không?
SELECT 
    'DuAn NULL Check' AS CheckName,
    COUNT(*) AS Total,
    COUNT(CASE WHEN LoaiDuAn IS NULL THEN 1 END) AS NullCount,
    COUNT(CASE WHEN NguoiTaoId IS NULL THEN 1 END) AS NullNguoiTaoId
FROM DuAn;

-- Check 3: ThanhVienDuAn table tồn tại chưa?
IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'ThanhVienDuAn')
BEGIN
    SELECT 'ThanhVienDuAn EXISTS' AS Status;
    
    SELECT 
        COLUMN_NAME, 
        DATA_TYPE,
        IS_NULLABLE
    FROM INFORMATION_SCHEMA.COLUMNS 
    WHERE TABLE_NAME = 'ThanhVienDuAn';
    
    SELECT COUNT(*) AS RecordCount FROM ThanhVienDuAn;
END
ELSE
BEGIN
    SELECT 'ThanhVienDuAn NOT EXISTS - CẦN CHẠY MIGRATION_STEP2' AS Status;
END

-- Check 4: Sample data
SELECT TOP 3
    Id,
    TenDuAn,
    LoaiDuAn,
    NguoiTaoId
FROM DuAn
WHERE DaXoa = 0;

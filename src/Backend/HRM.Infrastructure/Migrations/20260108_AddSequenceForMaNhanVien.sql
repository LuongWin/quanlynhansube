-- ============================================================
-- Migration: Add Sequence for MaNhanVien Generation
-- Date: 2026-01-08
-- Description: Fix race condition in MaNhanVien auto-generation
-- ============================================================

BEGIN TRANSACTION;

BEGIN TRY
    PRINT '========================================';
    PRINT 'Starting Migration: Add Sequence for MaNhanVien';
    PRINT 'Timestamp: ' + CONVERT(VARCHAR, GETDATE(), 121);
    PRINT '========================================';

    -- Step 1: Tạo Sequence
    IF NOT EXISTS (SELECT * FROM sys.sequences WHERE name = 'MaNhanVienSeq')
    BEGIN
        CREATE SEQUENCE dbo.MaNhanVienSeq
            AS INT
            START WITH 1
            INCREMENT BY 1
            MINVALUE 1
            MAXVALUE 999999
            NO CYCLE;
        
        PRINT '✓ Created sequence: MaNhanVienSeq';
    END
    ELSE
    BEGIN
        PRINT '⚠ Sequence MaNhanVienSeq already exists, skipping creation';
    END

    -- Step 2: Thêm cột SoThuTu
    IF NOT EXISTS (SELECT * FROM sys.columns 
                   WHERE object_id = OBJECT_ID('NhanVien') 
                   AND name = 'SoThuTu')
    BEGIN
        ALTER TABLE dbo.NhanVien
        ADD SoThuTu INT NULL;
        
        PRINT '✓ Added column: SoThuTu';
    END
    ELSE
    BEGIN
        PRINT '⚠ Column SoThuTu already exists, skipping creation';
    END

    -- Step 3: Populate SoThuTu cho dữ liệu cũ
    DECLARE @MaxExistingNumber INT;
    DECLARE @RecordsToUpdate INT;
    
    -- Đếm số records cần update
    SELECT @RecordsToUpdate = COUNT(*)
    FROM dbo.NhanVien
    WHERE SoThuTu IS NULL;
    
    PRINT 'Found ' + CAST(@RecordsToUpdate AS VARCHAR) + ' records without SoThuTu';

    IF @RecordsToUpdate > 0
    BEGIN
        -- Extract số từ MaNhanVien hiện có (format: NV-0001, NV-0002,...)
        SELECT @MaxExistingNumber = ISNULL(MAX(
            TRY_CAST(SUBSTRING(MaNhanVien, 4, LEN(MaNhanVien) - 3) AS INT)
        ), 0)
        FROM dbo.NhanVien
        WHERE MaNhanVien LIKE 'NV-%'
            AND LEN(MaNhanVien) > 3
            AND ISNUMERIC(SUBSTRING(MaNhanVien, 4, LEN(MaNhanVien) - 3)) = 1;

        PRINT 'Max existing MaNhanVien number: ' + CAST(ISNULL(@MaxExistingNumber, 0) AS VARCHAR);

        -- Update sequence start value
        IF @MaxExistingNumber > 0
        BEGIN
            DECLARE @SQL NVARCHAR(500) = 
                'ALTER SEQUENCE dbo.MaNhanVienSeq RESTART WITH ' + 
                CAST(@MaxExistingNumber + 1 AS VARCHAR);
            
            EXEC sp_executesql @SQL;
            PRINT '✓ Sequence restarted at: ' + CAST(@MaxExistingNumber + 1 AS VARCHAR);
        END

        -- Update SoThuTu cho records cũ
        WITH CTE AS (
            SELECT 
                Id,
                TRY_CAST(SUBSTRING(MaNhanVien, 4, LEN(MaNhanVien) - 3) AS INT) AS ExtractedNumber,
                ROW_NUMBER() OVER (ORDER BY NgayTao, Id) AS RowNum
            FROM dbo.NhanVien
            WHERE MaNhanVien LIKE 'NV-%'
                AND LEN(MaNhanVien) > 3
                AND ISNUMERIC(SUBSTRING(MaNhanVien, 4, LEN(MaNhanVien) - 3)) = 1
                AND SoThuTu IS NULL
        )
        UPDATE dbo.NhanVien
        SET SoThuTu = ISNULL(CTE.ExtractedNumber, CTE.RowNum)
        FROM dbo.NhanVien nv
        INNER JOIN CTE ON nv.Id = CTE.Id;

        DECLARE @UpdatedCount INT = @@ROWCOUNT;
        PRINT '✓ Updated SoThuTu for ' + CAST(@UpdatedCount AS VARCHAR) + ' existing records';
    END
    ELSE
    BEGIN
        PRINT '⚠ No records to update, all have SoThuTu';
    END

    -- Step 4: Tạo default constraint cho SoThuTu
    IF NOT EXISTS (SELECT * FROM sys.default_constraints 
                   WHERE parent_object_id = OBJECT_ID('NhanVien') 
                   AND name = 'DF_NhanVien_SoThuTu')
    BEGIN
        ALTER TABLE dbo.NhanVien
        ADD CONSTRAINT DF_NhanVien_SoThuTu 
            DEFAULT (NEXT VALUE FOR dbo.MaNhanVienSeq) FOR SoThuTu;
        
        PRINT '✓ Created default constraint: DF_NhanVien_SoThuTu';
    END
    ELSE
    BEGIN
        PRINT '⚠ Default constraint DF_NhanVien_SoThuTu already exists';
    END

    -- Step 5: Tạo unique index
    IF NOT EXISTS (SELECT * FROM sys.indexes 
                   WHERE object_id = OBJECT_ID('NhanVien') 
                   AND name = 'UX_NhanVien_SoThuTu')
    BEGIN
        CREATE UNIQUE NONCLUSTERED INDEX UX_NhanVien_SoThuTu
        ON dbo.NhanVien(SoThuTu)
        WHERE SoThuTu IS NOT NULL AND DaXoa = 0;
        
        PRINT '✓ Created unique index: UX_NhanVien_SoThuTu';
    END
    ELSE
    BEGIN
        PRINT '⚠ Unique index UX_NhanVien_SoThuTu already exists';
    END

    -- Step 6: Set NOT NULL constraint (sau khi đã populate)
    IF EXISTS (SELECT * FROM sys.columns 
               WHERE object_id = OBJECT_ID('NhanVien') 
               AND name = 'SoThuTu' 
               AND is_nullable = 1)
    BEGIN
        ALTER TABLE dbo.NhanVien
        ALTER COLUMN SoThuTu INT NOT NULL;
        
        PRINT '✓ Set SoThuTu to NOT NULL';
    END
    ELSE
    BEGIN
        PRINT '⚠ SoThuTu already set to NOT NULL';
    END

    COMMIT TRANSACTION;
    
    PRINT '========================================';
    PRINT '✓✓✓ Migration completed successfully! ✓✓✓';
    PRINT 'Timestamp: ' + CONVERT(VARCHAR, GETDATE(), 121);
    PRINT '========================================';

END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    
    DECLARE @ErrorMessage NVARCHAR(4000) = ERROR_MESSAGE();
    DECLARE @ErrorSeverity INT = ERROR_SEVERITY();
    DECLARE @ErrorState INT = ERROR_STATE();
    DECLARE @ErrorLine INT = ERROR_LINE();
    
    PRINT '========================================';
    PRINT '❌ Migration FAILED!';
    PRINT 'Error at line: ' + CAST(@ErrorLine AS VARCHAR);
    PRINT 'Error message: ' + @ErrorMessage;
    PRINT '========================================';
    
    RAISERROR (@ErrorMessage, @ErrorSeverity, @ErrorState);
END CATCH;

GO

-- ============================================================
-- Verification Queries
-- ============================================================
PRINT '';
PRINT '========================================';
PRINT 'Verification Results:';
PRINT '========================================';

-- 1. Check sequence
SELECT 
    'Sequence Status' AS CheckType,
    name AS SequenceName,
    start_value AS StartValue,
    increment AS Increment,
    CAST(current_value AS VARCHAR) AS CurrentValue
FROM sys.sequences
WHERE name = 'MaNhanVienSeq';

-- 2. Check column
SELECT 
    'Column Status' AS CheckType,
    c.name AS ColumnName,
    t.name AS DataType,
    c.max_length AS MaxLength,
    c.is_nullable AS IsNullable
FROM sys.columns c
INNER JOIN sys.types t ON c.user_type_id = t.user_type_id
WHERE c.object_id = OBJECT_ID('NhanVien')
    AND c.name = 'SoThuTu';

-- 3. Check sample records
SELECT TOP 5
    'Sample Records' AS CheckType,
    MaNhanVien, 
    SoThuTu,
    HoTen,
    NgayTao
FROM NhanVien
WHERE DaXoa = 0
ORDER BY SoThuTu DESC;

-- 4. Check for duplicates (should be 0)
SELECT 
    'Duplicate Check' AS CheckType,
    COUNT(*) AS TotalDuplicates
FROM (
    SELECT SoThuTu, COUNT(*) AS DupCount
    FROM NhanVien
    WHERE DaXoa = 0
    GROUP BY SoThuTu
    HAVING COUNT(*) > 1
) AS Duplicates;

-- 5. Check for NULLs (should be 0)
SELECT 
    'NULL Check' AS CheckType,
    COUNT(*) AS NullCount
FROM NhanVien
WHERE SoThuTu IS NULL AND DaXoa = 0;

PRINT '========================================';
PRINT 'Verification Complete';
PRINT '========================================';

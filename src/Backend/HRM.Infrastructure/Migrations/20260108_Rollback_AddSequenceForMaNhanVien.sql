-- ============================================================
-- ROLLBACK Migration: Add Sequence for MaNhanVien Generation
-- Date: 2026-01-08
-- WARNING: Chỉ chạy khi cần rollback migration!
-- ============================================================

BEGIN TRANSACTION;

BEGIN TRY
    PRINT '========================================';
    PRINT 'Starting ROLLBACK: Remove Sequence for MaNhanVien';
    PRINT 'Timestamp: ' + CONVERT(VARCHAR, GETDATE(), 121);
    PRINT '========================================';

    -- Step 1: Drop unique index
    IF EXISTS (SELECT * FROM sys.indexes 
               WHERE object_id = OBJECT_ID('NhanVien') 
               AND name = 'UX_NhanVien_SoThuTu')
    BEGIN
        DROP INDEX UX_NhanVien_SoThuTu ON dbo.NhanVien;
        PRINT '✓ Dropped index: UX_NhanVien_SoThuTu';
    END
    ELSE
    BEGIN
        PRINT '⚠ Index UX_NhanVien_SoThuTu does not exist, skipping';
    END

    -- Step 2: Drop default constraint
    IF EXISTS (SELECT * FROM sys.default_constraints 
               WHERE parent_object_id = OBJECT_ID('NhanVien') 
               AND name = 'DF_NhanVien_SoThuTu')
    BEGIN
        ALTER TABLE dbo.NhanVien
        DROP CONSTRAINT DF_NhanVien_SoThuTu;
        
        PRINT '✓ Dropped constraint: DF_NhanVien_SoThuTu';
    END
    ELSE
    BEGIN
        PRINT '⚠ Constraint DF_NhanVien_SoThuTu does not exist, skipping';
    END

    -- Step 3: Drop column SoThuTu
    IF EXISTS (SELECT * FROM sys.columns 
               WHERE object_id = OBJECT_ID('NhanVien') 
               AND name = 'SoThuTu')
    BEGIN
        ALTER TABLE dbo.NhanVien
        DROP COLUMN SoThuTu;
        
        PRINT '✓ Dropped column: SoThuTu';
    END
    ELSE
    BEGIN
        PRINT '⚠ Column SoThuTu does not exist, skipping';
    END

    -- Step 4: Drop sequence
    IF EXISTS (SELECT * FROM sys.sequences WHERE name = 'MaNhanVienSeq')
    BEGIN
        DROP SEQUENCE dbo.MaNhanVienSeq;
        PRINT '✓ Dropped sequence: MaNhanVienSeq';
    END
    ELSE
    BEGIN
        PRINT '⚠ Sequence MaNhanVienSeq does not exist, skipping';
    END

    COMMIT TRANSACTION;
    
    PRINT '========================================';
    PRINT '✓✓✓ Rollback completed successfully! ✓✓✓';
    PRINT 'Timestamp: ' + CONVERT(VARCHAR, GETDATE(), 121);
    PRINT '========================================';

END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    
    DECLARE @ErrorMessage NVARCHAR(4000) = ERROR_MESSAGE();
    DECLARE @ErrorSeverity INT = ERROR_SEVERITY();
    DECLARE @ErrorState INT = ERROR_STATE();
    
    PRINT '========================================';
    PRINT '❌ Rollback FAILED!';
    PRINT 'Error message: ' + @ErrorMessage;
    PRINT '========================================';
    
    RAISERROR (@ErrorMessage, @ErrorSeverity, @ErrorState);
END CATCH;

GO

-- Verification
PRINT '';
PRINT '========================================';
PRINT 'Verification after Rollback:';
PRINT '========================================';

SELECT 
    CASE 
        WHEN EXISTS (SELECT * FROM sys.sequences WHERE name = 'MaNhanVienSeq')
        THEN '❌ Sequence still exists'
        ELSE '✓ Sequence removed'
    END AS SequenceStatus;

SELECT 
    CASE 
        WHEN EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('NhanVien') AND name = 'SoThuTu')
        THEN '❌ Column SoThuTu still exists'
        ELSE '✓ Column removed'
    END AS ColumnStatus;

PRINT '========================================';
PRINT 'Rollback Verification Complete';
PRINT '========================================';

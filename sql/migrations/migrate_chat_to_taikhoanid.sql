-- Migration: Change ThanhVienCuocTroChuyen to use TaiKhoanId instead of NhanVienId
-- This allows Admin (who doesn't have NhanVien record) to participate in chat

-- Step 1: Drop existing data (clean slate)
DELETE FROM [dbo].[ThanhVienCuocTroChuyen];
DELETE FROM [dbo].[CuocTroChuyen];
GO

-- Step 2: Check if NhanVienId column exists
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[ThanhVienCuocTroChuyen]') AND name = 'NhanVienId')
BEGIN
    -- Step 3: Drop foreign key constraint if exists
    DECLARE @ConstraintName nvarchar(200);
    SELECT @ConstraintName = Name FROM sys.foreign_keys 
    WHERE parent_object_id = OBJECT_ID(N'[dbo].[ThanhVienCuocTroChuyen]') 
    AND referenced_object_id = OBJECT_ID(N'[dbo].[NhanVien]');
    
    IF @ConstraintName IS NOT NULL
    BEGIN
        EXEC('ALTER TABLE [dbo].[ThanhVienCuocTroChuyen] DROP CONSTRAINT ' + @ConstraintName);
        PRINT 'Dropped FK constraint: ' + @ConstraintName;
    END
    
    -- Step 4: Drop NhanVienId column
    ALTER TABLE [dbo].[ThanhVienCuocTroChuyen] DROP COLUMN NhanVienId;
    PRINT 'Dropped NhanVienId column';
END
GO

-- Step 5: Add TaiKhoanId column if not exists
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[ThanhVienCuocTroChuyen]') AND name = 'TaiKhoanId')
BEGIN
    ALTER TABLE [dbo].[ThanhVienCuocTroChuyen] ADD TaiKhoanId UNIQUEIDENTIFIER NOT NULL DEFAULT('00000000-0000-0000-0000-000000000000');
    PRINT 'Added TaiKhoanId column';
    
    -- Step 6: Add foreign key to TaiKhoan table
    ALTER TABLE [dbo].[ThanhVienCuocTroChuyen]
    ADD CONSTRAINT FK_ThanhVienCuocTroChuyen_TaiKhoan 
    FOREIGN KEY (TaiKhoanId) REFERENCES [dbo].[TaiKhoan](Id);
    PRINT 'Added FK constraint to TaiKhoan';
END
GO

PRINT '✅ Migration complete! ThanhVienCuocTroChuyen now uses TaiKhoanId.';
PRINT 'Admin can now participate in chat conversations.';

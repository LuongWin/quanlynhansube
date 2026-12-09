-- ============================================================
-- STEP 2: Create ThanhVienDuAn table
-- Run this after QUICK_FIX_ADD_COLUMNS.sql
-- ============================================================

USE [YourDatabaseName];  -- CHANGE THIS
GO

-- Create ThanhVienDuAn table (if not exists)
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'ThanhVienDuAn')
BEGIN
    PRINT 'Creating ThanhVienDuAn table...';
    
    CREATE TABLE ThanhVienDuAn (
        Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
        DuAnId UNIQUEIDENTIFIER NOT NULL,
        NhanVienId UNIQUEIDENTIFIER NOT NULL,
        VaiTro INT DEFAULT 0,  -- 0: Member, 1: PM
        NgayTao DATETIME2 DEFAULT GETUTCDATE(),
        NguoiTaoId UNIQUEIDENTIFIER,
        NgayCapNhat DATETIME2,
        NguoiCapNhatId UNIQUEIDENTIFIER,
        DaXoa BIT DEFAULT 0,
        
        FOREIGN KEY (DuAnId) REFERENCES DuAn(Id),
        FOREIGN KEY (NhanVienId) REFERENCES NhanVien(Id),
        CONSTRAINT UC_ThanhVienDuAn UNIQUE(DuAnId, NhanVienId)
    );
    
    CREATE INDEX IX_ThanhVienDuAn_DuAnId ON ThanhVienDuAn(DuAnId);
    CREATE INDEX IX_ThanhVienDuAn_NhanVienId ON ThanhVienDuAn(NhanVienId);
    
    PRINT 'ThanhVienDuAn table created successfully!';
END
ELSE
BEGIN
    PRINT 'ThanhVienDuAn table already exists.';
END
GO

-- Verify table exists
SELECT 
    TABLE_NAME,
    COUNT(*) as ColumnCount
FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME = 'ThanhVienDuAn'
GROUP BY TABLE_NAME;

PRINT 'Step 2 completed!';

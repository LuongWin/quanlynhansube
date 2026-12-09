-- ============================================================
-- FIX: Xóa và tạo lại bảng ThanhVienDuAn với đầy đủ columns
-- Chạy file này nếu VERIFY_THANHVIENDUAN.sql cho thấy thiếu cột VaiTro
-- ============================================================

-- Bước 1: Drop table cũ nếu tồn tại (an toàn vì chưa có data)
IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'ThanhVienDuAn')
BEGIN
    PRINT 'Dropping existing ThanhVienDuAn table...';
    DROP TABLE ThanhVienDuAn;
    PRINT '✅ Dropped old table';
END

GO

-- Bước 2: Tạo lại bảng đúng cách với tất cả columns
PRINT 'Creating ThanhVienDuAn table with all columns...';

CREATE TABLE ThanhVienDuAn (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    DuAnId UNIQUEIDENTIFIER NOT NULL,
    NhanVienId UNIQUEIDENTIFIER NOT NULL,
    VaiTro INT NOT NULL DEFAULT 0,  -- 0: Member, 1: PM
    NgayTao DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    NguoiTaoId UNIQUEIDENTIFIER NULL,
    NgayCapNhat DATETIME2 NULL,
    NguoiCapNhatId UNIQUEIDENTIFIER NULL,
    DaXoa BIT NOT NULL DEFAULT 0,
    
    -- Foreign Keys
    CONSTRAINT FK_ThanhVienDuAn_DuAn FOREIGN KEY (DuAnId) REFERENCES DuAn(Id),
    CONSTRAINT FK_ThanhVienDuAn_NhanVien FOREIGN KEY (NhanVienId) REFERENCES NhanVien(Id),
    
    -- Unique Constraint: 1 người chỉ có 1 role trong 1 dự án
    CONSTRAINT UC_ThanhVienDuAn_DuAnId_NhanVienId UNIQUE(DuAnId, NhanVienId)
);

-- Indexes để tăng performance
CREATE INDEX IX_ThanhVienDuAn_DuAnId ON ThanhVienDuAn(DuAnId);
CREATE INDEX IX_ThanhVienDuAn_NhanVienId ON ThanhVienDuAn(NhanVienId);
CREATE INDEX IX_ThanhVienDuAn_VaiTro ON ThanhVienDuAn(VaiTro);

PRINT '✅ Created ThanhVienDuAn table successfully!';

GO

-- Bước 3: Verify
SELECT 
    'Verification' AS Step,
    COUNT(*) AS TotalColumns
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'ThanhVienDuAn';

SELECT 
    COLUMN_NAME,
    DATA_TYPE,
    IS_NULLABLE,
    COLUMN_DEFAULT
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'ThanhVienDuAn'
ORDER BY ORDINAL_POSITION;

-- Bước 4: Thử insert 1 record test (nếu có dữ liệu DuAn)
DECLARE @TestDuAnId UNIQUEIDENTIFIER;
DECLARE @TestNhanVienId UNIQUEIDENTIFIER;

SELECT TOP 1 @TestDuAnId = Id FROM DuAn WHERE DaXoa = 0;
SELECT TOP 1 @TestNhanVienId = Id FROM NhanVien WHERE DaXoa = 0;

IF @TestDuAnId IS NOT NULL AND @TestNhanVienId IS NOT NULL
BEGIN
    -- Chỉ insert nếu chưa tồn tại
    IF NOT EXISTS (
        SELECT 1 FROM ThanhVienDuAn 
        WHERE DuAnId = @TestDuAnId AND NhanVienId = @TestNhanVienId
    )
    BEGIN
        INSERT INTO ThanhVienDuAn (Id, DuAnId, NhanVienId, VaiTro, NgayTao)
        VALUES (NEWID(), @TestDuAnId, @TestNhanVienId, 1, GETUTCDATE());
        
        PRINT '✅ Inserted test record successfully';
        
        SELECT 'Test Record' AS RecordType, * FROM ThanhVienDuAn 
        WHERE DuAnId = @TestDuAnId AND NhanVienId = @TestNhanVienId;
    END
    ELSE
    BEGIN
        PRINT 'Test record already exists';
    END
END
ELSE
BEGIN
    PRINT '⚠️ No DuAn or NhanVien data to test with';
END

PRINT '';
PRINT '✅✅✅ FIX COMPLETED! Restart backend và test lại ✅✅✅';

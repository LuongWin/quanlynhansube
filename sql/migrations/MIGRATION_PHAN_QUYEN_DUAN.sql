-- ============================================================
-- Migration: Phân Quyền trong Dự Án (DuAn)
-- Date: 2026-08-18
-- Purpose: Thêm role management + Private/Public visibility
-- ============================================================

-- 1. Add columns to DuAn table
ALTER TABLE DuAn
ADD 
    NguoiTaoId UNIQUEIDENTIFIER NULL,
    LoaiDuAn INT DEFAULT 0;  -- 0: Private, 1: Public

GO

-- 2. Add Foreign Key for NguoiTaoId
ALTER TABLE DuAn
ADD CONSTRAINT FK_DuAn_NguoiTao
FOREIGN KEY (NguoiTaoId) REFERENCES NhanVien(Id)
ON DELETE SET NULL;

GO

-- 3. Create ThanhVienDuAn table (if not exists)
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'ThanhVienDuAn')
BEGIN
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
    
    PRINT '✅ Created ThanhVienDuAn table';
END
ELSE
BEGIN
    PRINT '⚠️ ThanhVienDuAn table already exists';
END

GO

-- 4. Migrate existing projects: Set creator as PM
-- Tìm creator từ NgayTao hoặc gán default (Trưởng phòng hoặc người quản lý)
-- Assumption: Lấy user đầu tiên có role Manager/Admin (hoặc Trưởng phòng)

-- Option 1: Nếu có user tạo được track (ví dụ: NguoiTaoId đã có)
UPDATE da
SET da.NguoiTaoId = nv.Id
FROM DuAn da
CROSS JOIN NhanVien nv
WHERE da.NguoiTaoId IS NULL
AND ROW_NUMBER() OVER (PARTITION BY da.Id ORDER BY nv.NgayTao DESC) = 1;

GO

-- 5. Auto-populate ThanhVienDuAn: Creator = PM
INSERT INTO ThanhVienDuAn (Id, DuAnId, NhanVienId, VaiTro, NgayTao)
SELECT 
    NEWID(),
    da.Id,
    da.NguoiTaoId,
    1,  -- PM role
    da.NgayTao
FROM DuAn da
WHERE da.NguoiTaoId IS NOT NULL
AND NOT EXISTS (
    SELECT 1 FROM ThanhVienDuAn tvda 
    WHERE tvda.DuAnId = da.Id 
    AND tvda.NhanVienId = da.NguoiTaoId
);

PRINT '✅ Populated ThanhVienDuAn for project creators';

GO

-- 6. Verify
SELECT 
    'DuAn' AS TableName,
    COUNT(*) AS TotalRecords,
    COUNT(CASE WHEN NguoiTaoId IS NOT NULL THEN 1 END) AS WithCreator,
    COUNT(CASE WHEN LoaiDuAn = 'Private' THEN 1 END) AS PrivateProjects,
    COUNT(CASE WHEN LoaiDuAn = 'Public' THEN 1 END) AS PublicProjects
FROM DuAn;

SELECT 
    'ThanhVienDuAn' AS TableName,
    COUNT(*) AS TotalMembers,
    COUNT(CASE WHEN VaiTro = 1 THEN 1 END) AS PMs,
    COUNT(CASE WHEN VaiTro = 0 THEN 1 END) AS Members
FROM ThanhVienDuAn
WHERE DaXoa = 0;

GO

PRINT '✅ Migration completed successfully!';

-- Fix Project Manager Role for GiaoViec Feature
-- Ensure NV-0001 (Bùi Gia Duy) has ProjectManager role (VaiTroDuAn = 1) in the IT project

-- 1. First, check current status
SELECT 
    'BEFORE UPDATE' as Status,
    da.Id as DuAnId,
    da.TenDuAn,
    nv.Id as NhanVienId,
    nv.MaNhanVien,
    nv.HoTen,
    tv.VaiTroDuAn as CurrentVaiTro,
    CASE 
        WHEN tv.VaiTroDuAn = 1 THEN 'ProjectManager ✓'
        WHEN tv.VaiTroDuAn = 2 THEN 'TeamLead'
        WHEN tv.VaiTroDuAn = 3 THEN 'Member'
        WHEN tv.VaiTroDuAn = 4 THEN 'QA'
        ELSE 'Unknown (' + CAST(tv.VaiTroDuAn as NVARCHAR) + ')'
    END as VaiTroText
FROM NhanVien nv
LEFT JOIN ThanhVienDuAn tv ON nv.Id = tv.NhanVienId AND tv.DaXoa = 0
LEFT JOIN DuAn da ON tv.DuAnId = da.Id AND da.DaXoa = 0
WHERE nv.MaNhanVien = 'NV-0001' 
  AND nv.DaXoa = 0
  AND (da.TenDuAn LIKE N'%Công Nghệ Thông Tin%' OR da.Id IS NULL)
ORDER BY da.TenDuAn;

-- 2. Get IDs for update operations
DECLARE @NhanVienId UNIQUEIDENTIFIER = (
    SELECT Id FROM NhanVien 
    WHERE MaNhanVien = 'NV-0001' AND DaXoa = 0
);

DECLARE @DuAnId UNIQUEIDENTIFIER = (
    SELECT Id FROM DuAn 
    WHERE TenDuAn LIKE N'%Công Nghệ Thông Tin%' AND DaXoa = 0
);

-- 3. Check if we have the required records
IF @NhanVienId IS NULL
BEGIN
    PRINT 'ERROR: NV-0001 not found in NhanVien table';
    RETURN;
END

IF @DuAnId IS NULL
BEGIN
    PRINT 'ERROR: Phòng Công Nghệ Thông Tin project not found in DuAn table';
    RETURN;
END

PRINT 'NhanVienId (NV-0001): ' + CAST(@NhanVienId as NVARCHAR(36));
PRINT 'DuAnId (IT Project): ' + CAST(@DuAnId as NVARCHAR(36));

-- 4. Check if ThanhVienDuAn record exists
DECLARE @ThanhVienDuAnExists INT = (
    SELECT COUNT(*) FROM ThanhVienDuAn 
    WHERE NhanVienId = @NhanVienId 
      AND DuAnId = @DuAnId 
      AND DaXoa = 0
);

IF @ThanhVienDuAnExists = 0
BEGIN
    -- 4a. Insert new ThanhVienDuAn record with ProjectManager role
    PRINT 'Creating new ThanhVienDuAn record for NV-0001 as ProjectManager...';
    
    INSERT INTO ThanhVienDuAn (
        Id,
        NhanVienId,
        DuAnId,
        VaiTroDuAn,  -- 1 = ProjectManager
        TyLePhanBo,
        NgayTao,
        NgayCapNhat,
        DaXoa,
        NguoiTaoId
    ) VALUES (
        NEWID(),
        @NhanVienId,
        @DuAnId,
        1,  -- ProjectManager
        100, -- 100% allocation
        GETUTCDATE(),
        GETUTCDATE(),
        0,
        @NhanVienId -- Self-created
    );
    
    PRINT 'ThanhVienDuAn record created successfully.';
END
ELSE
BEGIN
    -- 4b. Update existing record to ProjectManager role
    PRINT 'Updating existing ThanhVienDuAn record to ProjectManager role...';
    
    UPDATE ThanhVienDuAn 
    SET VaiTroDuAn = 1,  -- ProjectManager
        NgayCapNhat = GETUTCDATE()
    WHERE NhanVienId = @NhanVienId 
      AND DuAnId = @DuAnId 
      AND DaXoa = 0;
      
    PRINT 'ThanhVienDuAn record updated successfully.';
END

-- 5. Verify the update worked
SELECT 
    'AFTER UPDATE' as Status,
    da.Id as DuAnId,
    da.TenDuAn,
    nv.Id as NhanVienId,
    nv.MaNhanVien,
    nv.HoTen,
    tv.VaiTroDuAn as UpdatedVaiTro,
    CASE 
        WHEN tv.VaiTroDuAn = 1 THEN 'ProjectManager ✅ CORRECT'
        WHEN tv.VaiTroDuAn = 2 THEN 'TeamLead ❌'
        WHEN tv.VaiTroDuAn = 3 THEN 'Member ❌'
        WHEN tv.VaiTroDuAn = 4 THEN 'QA ❌'
        ELSE 'Unknown (' + CAST(tv.VaiTroDuAn as NVARCHAR) + ') ❌'
    END as VaiTroText,
    tv.TyLePhanBo,
    tv.NgayCapNhat
FROM NhanVien nv
JOIN ThanhVienDuAn tv ON nv.Id = tv.NhanVienId AND tv.DaXoa = 0
JOIN DuAn da ON tv.DuAnId = da.Id AND da.DaXoa = 0
WHERE nv.MaNhanVien = 'NV-0001' 
  AND nv.DaXoa = 0
  AND da.TenDuAn LIKE N'%Công Nghệ Thông Tin%'
ORDER BY da.TenDuAn;

-- 6. Also check if GiaoViec table exists (should exist from migration)
IF EXISTS (SELECT name FROM sys.tables WHERE name = 'GiaoViec')
BEGIN
    PRINT 'GiaoViec table exists ✅';
    
    SELECT 
        COLUMN_NAME, 
        DATA_TYPE, 
        IS_NULLABLE
    FROM INFORMATION_SCHEMA.COLUMNS 
    WHERE TABLE_NAME = 'GiaoViec' 
    ORDER BY ORDINAL_POSITION;
END
ELSE
BEGIN
    PRINT 'ERROR: GiaoViec table does not exist ❌';
    PRINT 'Please run the migration: dotnet ef database update';
END

-- 7. Final validation: Show what the service will see
PRINT '';
PRINT '=== VALIDATION FOR GIAOVIEC SERVICE ===';
PRINT 'The service checks: tvGiaoViec.VaiTroDuAn != VaiTroDuAn.ProjectManager (1)';
PRINT 'Current VaiTroDuAn value for NV-0001:';

SELECT 
    tv.VaiTroDuAn,
    CASE WHEN tv.VaiTroDuAn = 1 THEN 'ALLOWED ✅' ELSE 'BLOCKED ❌' END as ServiceResult
FROM ThanhVienDuAn tv
JOIN NhanVien nv ON tv.NhanVienId = nv.Id AND nv.DaXoa = 0
JOIN DuAn da ON tv.DuAnId = da.Id AND da.DaXoa = 0
WHERE nv.MaNhanVien = 'NV-0001' 
  AND da.TenDuAn LIKE N'%Công Nghệ Thông Tin%'
  AND tv.DaXoa = 0;

PRINT 'Script completed. If VaiTroDuAn = 1, the GiaoViec feature should work.';
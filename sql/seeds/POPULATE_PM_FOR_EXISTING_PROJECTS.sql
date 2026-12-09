-- ============================================================
-- AUTO-POPULATE: Gán PM cho các dự án hiện có
-- Chạy sau khi FIX_THANHVIENDUAN_TABLE.sql thành công
-- ============================================================

-- Logic: 
-- 1. Nếu DuAn có NguoiTaoId -> gán làm PM
-- 2. Nếu không có NguoiTaoId -> gán NhanVien đầu tiên (có role quản lý) làm PM

PRINT 'Populating PM for existing projects...';

-- Bước 1: Gán NguoiTaoId làm PM cho các dự án đã có creator
INSERT INTO ThanhVienDuAn (Id, DuAnId, NhanVienId, VaiTro, NgayTao, NguoiTaoId)
SELECT 
    NEWID() AS Id,
    da.Id AS DuAnId,
    da.NguoiTaoId AS NhanVienId,
    1 AS VaiTro,  -- PM
    da.NgayTao AS NgayTao,
    da.NguoiTaoId AS NguoiTaoId
FROM DuAn da
WHERE da.DaXoa = 0
  AND da.NguoiTaoId IS NOT NULL
  AND NOT EXISTS (
      SELECT 1 FROM ThanhVienDuAn tvda
      WHERE tvda.DuAnId = da.Id 
        AND tvda.NhanVienId = da.NguoiTaoId
  );

DECLARE @InsertedCount INT = @@ROWCOUNT;
PRINT CONCAT('✅ Assigned ', @InsertedCount, ' creators as PM');

-- Bước 2: Cho các dự án không có NguoiTaoId, gán NhanVien đầu tiên làm PM
DECLARE @DefaultNhanVienId UNIQUEIDENTIFIER;

-- Tìm 1 NhanVien làm default PM (ưu tiên Trưởng phòng/Quản lý)
SELECT TOP 1 @DefaultNhanVienId = nv.Id
FROM NhanVien nv
INNER JOIN ChucVu cv ON nv.ChucVuId = cv.Id
WHERE nv.DaXoa = 0 
  AND nv.TrangThaiLamViec = 0  -- Đang làm việc
ORDER BY 
    CASE 
        WHEN cv.TenChucVu LIKE N'%Trưởng%' THEN 1
        WHEN cv.TenChucVu LIKE N'%Quản lý%' THEN 2
        WHEN cv.TenChucVu LIKE N'%Manager%' THEN 3
        ELSE 4
    END,
    nv.NgayTao ASC;

IF @DefaultNhanVienId IS NOT NULL
BEGIN
    INSERT INTO ThanhVienDuAn (Id, DuAnId, NhanVienId, VaiTro, NgayTao)
    SELECT 
        NEWID() AS Id,
        da.Id AS DuAnId,
        @DefaultNhanVienId AS NhanVienId,
        1 AS VaiTro,  -- PM
        GETUTCDATE() AS NgayTao
    FROM DuAn da
    WHERE da.DaXoa = 0
      AND (da.NguoiTaoId IS NULL OR da.NguoiTaoId NOT IN (SELECT Id FROM NhanVien))
      AND NOT EXISTS (
          SELECT 1 FROM ThanhVienDuAn tvda
          WHERE tvda.DuAnId = da.Id
      );
    
    DECLARE @DefaultAssignCount INT = @@ROWCOUNT;
    PRINT CONCAT('✅ Assigned default PM for ', @DefaultAssignCount, ' projects without creator');
END
ELSE
BEGIN
    PRINT '⚠️ No default NhanVien found to assign as PM';
END

GO

-- Bước 3: Verify kết quả
PRINT '';
PRINT '=== VERIFICATION RESULTS ===';

SELECT 
    'Summary' AS ReportType,
    COUNT(DISTINCT da.Id) AS TotalProjects,
    COUNT(DISTINCT tvda.DuAnId) AS ProjectsWithPM,
    COUNT(DISTINCT da.Id) - COUNT(DISTINCT tvda.DuAnId) AS ProjectsWithoutPM
FROM DuAn da
LEFT JOIN ThanhVienDuAn tvda ON da.Id = tvda.DuAnId AND tvda.VaiTro = 1 AND tvda.DaXoa = 0
WHERE da.DaXoa = 0;

-- Liệt kê các dự án và PM của chúng
SELECT 
    da.TenDuAn,
    nv.HoTen AS PM_Name,
    tvda.VaiTro,
    CASE 
        WHEN tvda.VaiTro = 1 THEN 'PM'
        WHEN tvda.VaiTro = 0 THEN 'Member'
        ELSE 'Unknown'
    END AS VaiTroText,
    tvda.NgayTao
FROM DuAn da
LEFT JOIN ThanhVienDuAn tvda ON da.Id = tvda.DuAnId AND tvda.DaXoa = 0
LEFT JOIN NhanVien nv ON tvda.NhanVienId = nv.Id
WHERE da.DaXoa = 0
ORDER BY da.TenDuAn, tvda.VaiTro DESC;

PRINT '';
PRINT '✅✅✅ POPULATION COMPLETED! ✅✅✅';

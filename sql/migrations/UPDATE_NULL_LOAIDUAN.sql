-- ============================================================
-- Update NULL values in LoaiDuAn to default (0 = Private)
-- Fix: "Data is Null" error when reading DuAn
-- ============================================================

USE [YourDatabaseName];  -- CHANGE THIS
GO

-- Update all NULL LoaiDuAn to 0 (Private)
UPDATE DuAn 
SET LoaiDuAn = 0 
WHERE LoaiDuAn IS NULL;

-- Check result
SELECT 
    COUNT(*) as TotalProjects,
    SUM(CASE WHEN LoaiDuAn = 0 THEN 1 ELSE 0 END) as PrivateProjects,
    SUM(CASE WHEN LoaiDuAn = 1 THEN 1 ELSE 0 END) as PublicProjects,
    SUM(CASE WHEN LoaiDuAn IS NULL THEN 1 ELSE 0 END) as NullProjects
FROM DuAn
WHERE DaXoa = 0;

PRINT 'Updated NULL LoaiDuAn values to 0 (Private)';

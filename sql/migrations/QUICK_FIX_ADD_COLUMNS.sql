-- ============================================================
-- QUICK FIX: Add missing columns to DuAn table
-- Run this if you get "Invalid column name 'LoaiDuAn'" error
-- ============================================================

USE [YourDatabaseName];  -- CHANGE THIS TO YOUR DATABASE NAME
GO

-- Check if columns already exist before adding
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'DuAn' AND COLUMN_NAME = 'LoaiDuAn')
BEGIN
    PRINT 'Adding LoaiDuAn column...';
    ALTER TABLE DuAn ADD LoaiDuAn INT DEFAULT 0;  -- 0: Private, 1: Public
    PRINT 'LoaiDuAn column added successfully!';
END
ELSE
BEGIN
    PRINT 'LoaiDuAn column already exists.';
END
GO

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'DuAn' AND COLUMN_NAME = 'NguoiTaoId')
BEGIN
    PRINT 'Adding NguoiTaoId column...';
    ALTER TABLE DuAn ADD NguoiTaoId UNIQUEIDENTIFIER NULL;
    PRINT 'NguoiTaoId column added successfully!';
END
ELSE
BEGIN
    PRINT 'NguoiTaoId column already exists.';
END
GO

-- Verify columns exist
SELECT 
    COLUMN_NAME,
    DATA_TYPE,
    IS_NULLABLE,
    COLUMN_DEFAULT
FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME = 'DuAn' 
AND COLUMN_NAME IN ('NguoiTaoId', 'LoaiDuAn')
ORDER BY ORDINAL_POSITION;

PRINT 'Quick fix completed! Columns should now exist.';

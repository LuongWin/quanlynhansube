-- Clear old conversation data to start fresh
-- Run this in SQL Server Management Studio

DELETE FROM [dbo].[ThanhVienCuocTroChuyen];
DELETE FROM [dbo].[CuocTroChuyen];

PRINT '✅ Deleted all old conversations from SQL';
PRINT 'You can now create new chat conversations with the updated schema (TaiKhoanId-based)';

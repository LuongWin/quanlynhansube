-- Migration: Thêm cột BaoCaoKetQuaNen dạng varbinary(max) để lưu trữ nhị phân nén của Báo cáo task
IF NOT EXISTS (
    SELECT * FROM sys.columns 
    WHERE object_id = OBJECT_ID(N'[dbo].[GiaoViec]') 
    AND name = 'BaoCaoKetQuaNen'
)
BEGIN
    ALTER TABLE [dbo].[GiaoViec]
    ADD [BaoCaoKetQuaNen] VARBINARY(MAX) NULL;
    PRINT 'Đã thêm thành công cột BaoCaoKetQuaNen vào bảng GiaoViec.';
END
ELSE
BEGIN
    PRINT 'Cột BaoCaoKetQuaNen đã tồn tại.';
END
GO

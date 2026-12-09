-- Script to add NhanVien record for existing Admin account
-- This enables Admin to use chat functionality

-- Step 1: Get Admin TaiKhoanId
DECLARE @AdminTaiKhoanId UNIQUEIDENTIFIER;
DECLARE @GDChucVuId UNIQUEIDENTIFIER;
DECLARE @BGDPhongBanId UNIQUEIDENTIFIER;

SELECT @AdminTaiKhoanId = Id FROM TaiKhoan WHERE TenDangNhap = 'admin';
SELECT @GDChucVuId = Id FROM ChucVu WHERE MaChucVu = 'GD';
SELECT @BGDPhongBanId = Id FROM PhongBan WHERE MaPhongBan = 'BGD';

-- Step 2: Check if Admin NhanVien already exists
IF NOT EXISTS (SELECT 1 FROM NhanVien WHERE TaiKhoanId = @AdminTaiKhoanId)
BEGIN
    -- Step 3: Insert NhanVien record for Admin
    INSERT INTO NhanVien (
        Id,
        TaiKhoanId,
        MaNhanVien,
        HoTen,
        NgaySinh,
        GioiTinh,
        SoDienThoai,
        DiaChi,
        PhongBanId,
        ChucVuId,
        NgayVaoLam,
        TrangThaiLamViec,
        NgayTao,
        DaXoa
    )
    VALUES (
        NEWID(),
        @AdminTaiKhoanId,
        'NV0000',
        'Administrator',
        '1990-01-01',
        0, -- Nam
        '0000000000',
        N'Hệ thống',
        @BGDPhongBanId,
        @GDChucVuId,
        GETUTCDATE(),
        0, -- DangLamViec
        GETUTCDATE(),
        0  -- Not deleted
    );
    
    PRINT 'Admin NhanVien record created successfully!';
END
ELSE
BEGIN
    PRINT 'Admin NhanVien record already exists.';
END

-- Step 4: Verify
SELECT 
    tk.TenDangNhap,
    tk.Email,
    nv.MaNhanVien,
    nv.HoTen,
    pb.TenPhongBan,
    cv.TenChucVu
FROM TaiKhoan tk
LEFT JOIN NhanVien nv ON tk.Id = nv.TaiKhoanId
LEFT JOIN PhongBan pb ON nv.PhongBanId = pb.Id
LEFT JOIN ChucVu cv ON nv.ChucVuId = cv.Id
WHERE tk.TenDangNhap = 'admin';

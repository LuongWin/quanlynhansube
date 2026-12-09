-- 🔴 DEBUG: DONTU NOTIFICATION ISSUE
-- Problem: Employee sends request form but manager does NOT receive notification

-- 1. Check PhongBan structure - Does TruongPhongId exist?
SELECT 'Step 1: Check PhongBan Table' as [Debug Step];
SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME = 'PhongBan' 
  AND COLUMN_NAME IN ('Id', 'TenPhongBan', 'TruongPhongId')
ORDER BY ORDINAL_POSITION;

-- 2. Check all departments and their managers
SELECT 'Step 2: Departments & Managers' as [Debug Step];
SELECT 
    pb.Id as PhongBanId,
    pb.TenPhongBan,
    pb.TruongPhongId,
    nv_truong.MaNhanVien as MaTruongPhong,
    nv_truong.HoTen as TenTruongPhong,
    tk_truong.Id as TaiKhoanIdTruongPhong,
    tk_truong.TenDangNhap as TkTruongPhong
FROM PhongBan pb
LEFT JOIN NhanVien nv_truong ON pb.TruongPhongId = nv_truong.Id AND nv_truong.DaXoa = 0
LEFT JOIN TaiKhoan tk_truong ON nv_truong.TaiKhoanId = tk_truong.Id AND tk_truong.DaXoa = 0
WHERE pb.DaXoa = 0
ORDER BY pb.TenPhongBan;

-- 3. Check employees in each department
SELECT 'Step 3: Employees per Department' as [Debug Step];
SELECT 
    pb.TenPhongBan,
    nv.MaNhanVien,
    nv.HoTen,
    nv.QuanLyTrucTiepId,
    nv_ql.HoTen as TenQuanLyTrucTiep,
    tk.Id as TaiKhoanId,
    tk.TenDangNhap
FROM NhanVien nv
JOIN PhongBan pb ON nv.PhongBanId = pb.Id AND pb.DaXoa = 0
LEFT JOIN NhanVien nv_ql ON nv.QuanLyTrucTiepId = nv_ql.Id AND nv_ql.DaXoa = 0
LEFT JOIN TaiKhoan tk ON nv.TaiKhoanId = tk.Id AND tk.DaXoa = 0
WHERE nv.DaXoa = 0
ORDER BY pb.TenPhongBan, nv.MaNhanVien;

-- 4. Check existing DonTu requests
SELECT 'Step 4: Existing DonTu Requests' as [Debug Step];
SELECT 
    dt.Id as DonTuId,
    nv_sender.MaNhanVien as MaNVGui,
    nv_sender.HoTen as TenNVGui,
    pb.TenPhongBan,
    nv_approver.MaNhanVien as MaNVDuyet,
    nv_approver.HoTen as TenNVDuyet,
    tk_approver.Id as TaiKhoanIdNVDuyet,
    tk_approver.TenDangNhap as TkNVDuyet,
    dt.LoaiDon,
    dt.TrangThaiDon,
    dt.NgayTao
FROM DonTu dt
LEFT JOIN NhanVien nv_sender ON dt.NhanVienId = nv_sender.Id
LEFT JOIN PhongBan pb ON nv_sender.PhongBanId = pb.Id
LEFT JOIN NhanVien nv_approver ON dt.NguoiDuyetId = nv_approver.Id
LEFT JOIN TaiKhoan tk_approver ON nv_approver.TaiKhoanId = tk_approver.Id
WHERE dt.DaXoa = 0
ORDER BY dt.NgayTao DESC;

-- 5. Check for NULL TaiKhoanId - THIS IS THE PROBLEM!
SELECT 'Step 5: ❌ PROBLEM - NULL TaiKhoanId' as [Debug Step];
SELECT 
    nv.Id as NhanVienId,
    nv.MaNhanVien,
    nv.HoTen,
    nv.TaiKhoanId as [TaiKhoanId-NULL?],
    CASE WHEN nv.TaiKhoanId IS NULL THEN '❌ NULL' ELSE '✅ HAS VALUE' END as Status
FROM NhanVien nv
WHERE nv.DaXoa = 0 AND nv.TaiKhoanId IS NULL;
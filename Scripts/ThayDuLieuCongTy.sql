-- Bộ dữ liệu minh họa cho Công ty Cổ phần Giải pháp Sao Khuê.
-- Chạy trên bản sao lưu hoặc sau khi đã sao lưu đủ bốn database.
-- Tài khoản admin gốc được giữ nguyên ID, tên đăng nhập và mật khẩu.
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
BEGIN TRY
    BEGIN TRANSACTION;

    -- Xóa dữ liệu nghiệp vụ cũ theo thứ tự khóa ngoại. Giữ bảng quyền và migration.
    DELETE FROM NhanSuMoiThongBao.dbo.Chat_PhieuBinhChon;
    DELETE FROM NhanSuMoiThongBao.dbo.Chat_LuaChonBinhChon;
    DELETE FROM NhanSuMoiThongBao.dbo.Chat_BinhChon;
    DELETE FROM NhanSuMoiThongBao.dbo.Chat_BieuCam;
    DELETE FROM NhanSuMoiThongBao.dbo.Chat_GhimTin;
    DELETE FROM NhanSuMoiThongBao.dbo.Chat_LienKetNhiemVu;
    DELETE FROM NhanSuMoiThongBao.dbo.Chat_TepTin;
    DELETE FROM NhanSuMoiThongBao.dbo.Chat_NhacHen;
    DELETE FROM NhanSuMoiThongBao.dbo.Chat_NhanHoiThoai;
    DELETE FROM NhanSuMoiThongBao.dbo.Chat_Nhan;
    DELETE FROM NhanSuMoiThongBao.dbo.Chat_MauTin;
    DELETE FROM NhanSuMoiThongBao.dbo.Chat_TuyChon;
    DELETE FROM NhanSuMoiThongBao.dbo.Chat_NhatKy;
    DELETE FROM NhanSuMoiThongBao.dbo.Chat_TinNhan;
    DELETE FROM NhanSuMoiThongBao.dbo.Chat_ThanhVien;
    DELETE FROM NhanSuMoiThongBao.dbo.Chat_HoiThoai;
    DELETE FROM NhanSuMoiThongBao.dbo.ThongBaoNguoiNhan;
    DELETE FROM NhanSuMoiThongBao.dbo.PhamViThongBao;
    DELETE FROM NhanSuMoiThongBao.dbo.SuKienDaXuLy;
    DELETE FROM NhanSuMoiThongBao.dbo.ThongBao;
    DELETE FROM NhanSuMoiThongBao.dbo.InboxState;

    DELETE FROM NhanSuMoiNghiPhep.dbo.TienTrinhThongBaoDonTu;
    DELETE FROM NhanSuMoiNghiPhep.dbo.LichSuDonTu;
    DELETE FROM NhanSuMoiNghiPhep.dbo.DonTu;
    DELETE FROM NhanSuMoiNghiPhep.dbo.InboxState;

    DELETE FROM NhanSuMoiDuAn.dbo.TepDinhKem;
    DELETE FROM NhanSuMoiDuAn.dbo.LichSuDuAn;
    DELETE FROM NhanSuMoiDuAn.dbo.GiaoViec;
    DELETE FROM NhanSuMoiDuAn.dbo.GiaiDoanDuAn;
    DELETE FROM NhanSuMoiDuAn.dbo.ThanhVienDuAn;
    DELETE FROM NhanSuMoiDuAn.dbo.DuAn;
    DELETE FROM NhanSuMoiDuAn.dbo.NhatKyQuyenDuAn;
    DELETE FROM NhanSuMoiDuAn.dbo.BangTaiKhoanQuyen;
    DELETE FROM NhanSuMoiDuAn.dbo.InboxState;

    DELETE FROM NhanSuMoiNhanSu.dbo.RefreshToken;
    DELETE FROM NhanSuMoiNhanSu.dbo.NhatKyHoatDong;
    UPDATE NhanSuMoiNhanSu.dbo.PhongBan SET TruongPhongId = NULL;
    UPDATE NhanSuMoiNhanSu.dbo.NhanVien SET QuanLyTrucTiepId = NULL;
    DELETE FROM NhanSuMoiNhanSu.dbo.NhanVien WHERE TaiKhoanId NOT IN
        (SELECT Id FROM NhanSuMoiNhanSu.dbo.TaiKhoan WHERE LaAdminGoc = 1);
    DELETE FROM NhanSuMoiNhanSu.dbo.TaiKhoan_VaiTro WHERE TaiKhoanId NOT IN
        (SELECT Id FROM NhanSuMoiNhanSu.dbo.TaiKhoan WHERE LaAdminGoc = 1);
    DELETE FROM NhanSuMoiNhanSu.dbo.TaiKhoan WHERE LaAdminGoc = 0;
    DELETE FROM NhanSuMoiNhanSu.dbo.PhongBan WHERE MaPhongBan LIKE N'KT[_]%' OR MaPhongBan LIKE N'KT[_]MAN%';
    DELETE FROM NhanSuMoiNhanSu.dbo.ChucVu WHERE MaChucVu LIKE N'KT[_]%';

    DECLARE @adminTaiKhoan uniqueidentifier =
        (SELECT Id FROM NhanSuMoiNhanSu.dbo.TaiKhoan WHERE LaAdminGoc = 1);
    DECLARE @adminNhanVien uniqueidentifier =
        (SELECT Id FROM NhanSuMoiNhanSu.dbo.NhanVien WHERE TaiKhoanId = @adminTaiKhoan);
    IF @adminTaiKhoan IS NULL OR @adminNhanVien IS NULL
        THROW 51000, N'Thiếu tài khoản hoặc hồ sơ admin gốc.', 1;

    UPDATE NhanSuMoiNhanSu.dbo.TaiKhoan
    SET Email = N'quantri@saokhue.example', NgayCapNhat = SYSUTCDATETIME()
    WHERE Id = @adminTaiKhoan;
    UPDATE NhanSuMoiNhanSu.dbo.NhanVien
    SET HoTen = N'Quản trị hệ thống', DiaChi = N'Văn phòng chính, Hà Nội',
        SoDienThoai = N'0903000000', NgayCapNhat = SYSUTCDATETIME()
    WHERE Id = @adminNhanVien;

    UPDATE NhanSuMoiNhanSu.dbo.PhongBan
    SET TenPhongBan = CASE MaPhongBan
        WHEN N'BGD' THEN N'Ban điều hành'
        WHEN N'NS' THEN N'Phòng Nhân sự'
        WHEN N'KT' THEN N'Phòng Tài chính - Kế toán'
        WHEN N'CNTT' THEN N'Phòng Công nghệ'
        WHEN N'KD' THEN N'Phòng Kinh doanh'
        END,
        MoTa = CASE MaPhongBan
        WHEN N'BGD' THEN N'Điều hành chiến lược và hoạt động toàn công ty'
        WHEN N'NS' THEN N'Tuyển dụng, phát triển nhân sự và chính sách lao động'
        WHEN N'KT' THEN N'Kế hoạch tài chính, kế toán và thanh toán'
        WHEN N'CNTT' THEN N'Phát triển sản phẩm và vận hành nền tảng'
        WHEN N'KD' THEN N'Phát triển khách hàng và triển khai hợp đồng'
        END,
        NgayCapNhat = SYSUTCDATETIME()
    WHERE MaPhongBan IN (N'BGD',N'NS',N'KT',N'CNTT',N'KD');

    DECLARE @nhanSu TABLE
    (Id uniqueidentifier, TaiKhoanId uniqueidentifier, Ma nvarchar(20),
     HoTen nvarchar(100), DangNhap nvarchar(50), Phong nvarchar(20),
     Chuc nvarchar(20), VaiTro nvarchar(20), QuanLyMa nvarchar(20),
     GioiTinh int, NgaySinh date, NgayVaoLam date, Luong decimal(18,2));
    INSERT INTO @nhanSu VALUES
    (NEWID(),NEWID(),N'SK001',N'Trần Quốc Bảo',N'tranquocbao',N'BGD',N'GD',N'DIRECTOR',NULL,0,'1982-05-12','2018-04-02',55000000),
    (NEWID(),NEWID(),N'SK002',N'Nguyễn Thu Hà',N'nguyenthuha',N'NS',N'TP',N'MANAGER',N'SK001',1,'1987-09-18','2019-01-07',32000000),
    (NEWID(),NEWID(),N'SK003',N'Phạm Đức Long',N'phamduclong',N'KT',N'TP',N'MANAGER',N'SK001',0,'1985-11-03','2019-06-03',34000000),
    (NEWID(),NEWID(),N'SK004',N'Lê Minh Khôi',N'leminhkhoi',N'CNTT',N'TP',N'MANAGER',N'SK001',0,'1988-03-24','2020-02-10',38000000),
    (NEWID(),NEWID(),N'SK005',N'Võ Ngọc Anh',N'vongocanh',N'KD',N'TP',N'MANAGER',N'SK001',1,'1989-07-15','2020-05-04',35000000),
    (NEWID(),NEWID(),N'SK006',N'Đỗ Thị Lan',N'dothilan',N'NS',N'CV',N'USER',N'SK002',1,'1994-02-08','2021-08-02',18000000),
    (NEWID(),NEWID(),N'SK007',N'Hoàng Mai Phương',N'hoangmaiphuong',N'KT',N'CV',N'USER',N'SK003',1,'1993-12-19','2021-03-15',20000000),
    (NEWID(),NEWID(),N'SK008',N'Nguyễn Gia Huy',N'nguyengiahuy',N'CNTT',N'DEV',N'USER',N'SK004',0,'1995-06-05','2022-01-17',24000000),
    (NEWID(),NEWID(),N'SK009',N'Bùi Thanh Tùng',N'buithanhtung',N'CNTT',N'DEV',N'USER',N'SK004',0,'1996-10-27','2022-09-05',22000000),
    (NEWID(),NEWID(),N'SK010',N'Trịnh Bảo Ngọc',N'trinhbaongoc',N'CNTT',N'CV',N'USER',N'SK004',1,'1997-04-21','2023-02-06',21000000),
    (NEWID(),NEWID(),N'SK011',N'Phan Nhật Minh',N'phannhatminh',N'KD',N'CV',N'USER',N'SK005',0,'1994-08-14','2021-11-08',23000000),
    (NEWID(),NEWID(),N'SK012',N'Ngô Thảo Vy',N'ngothaovy',N'KD',N'CV',N'USER',N'SK005',1,'1998-01-30','2023-07-03',19000000);

    -- Mật khẩu riêng chỉ lưu trong KiemTraChay; ở đây chỉ có BCrypt hash.
    INSERT INTO NhanSuMoiNhanSu.dbo.TaiKhoan
        (Id,TenDangNhap,MatKhauHash,Email,TrangThai,LaDangNhapLanDau,
         SoLanDangNhapSai,ThoiGianKhoa,OtpMaHoa,OtpHetHan,NgayTao,NgayCapNhat,
         NguoiTaoId,DaXoa,LaAdminGoc)
    SELECT TaiKhoanId,DangNhap,
        CASE DangNhap
        WHEN N'tranquocbao' THEN N'$2a$11$QR.Lvi5DwI56tVcycSA74ewWg8TMgKpw/09PAQrg.RPKScpfoQElS'
        WHEN N'nguyenthuha' THEN N'$2a$11$BBsq/313JMNKBi3PHTeFcehaMLZ3sn5cPsnMfzXzNeEPJSB3O40YW'
        WHEN N'phamduclong' THEN N'$2a$11$K3g3BNQmsrm.NURlHUX0GuDyAXolcrm7lCD61PjvCZJPwTRlHwyC6'
        WHEN N'leminhkhoi' THEN N'$2a$11$j5N7XCh0O/N5ajwHJxMbGu775UtM7p4EthMxFwm6DK.Zhg0gBdsC6'
        WHEN N'vongocanh' THEN N'$2a$11$iEsk3y8sE7b5OgOzavOywem7FUi8hpbsM5Dju4jfSXKTDNdcoMGhK'
        WHEN N'dothilan' THEN N'$2a$11$MmXUDEqyZIRc/rs09gNZgOPKh1mcSE.MegST9N4TbG6O2d/.OFGzi'
        WHEN N'hoangmaiphuong' THEN N'$2a$11$zId0x8ynez63sVgP6sVz5.bleIg.MFDP9hxwUlBphnnpBVwQ8Ty42'
        WHEN N'nguyengiahuy' THEN N'$2a$11$vgeZheHoWa8kbaYWpWKyuuou9ii6VxPeKnjs1v0JzLdrIXisSlklq'
        WHEN N'buithanhtung' THEN N'$2a$11$H5TFB8J8lIebZgZD3I5GW.jVxsK7qFbHE3iNMXSrSbvxcLg6gdaxO'
        WHEN N'trinhbaongoc' THEN N'$2a$11$YjjT4zG9reVkz18l0s/DYOkt/6iow4agd55nTs1CBryAt9j7tcxoK'
        WHEN N'phannhatminh' THEN N'$2a$11$7T2j3o0rRP4l9lGvM0IrGeNMR4Fy1Pj3pgfdY9889J5l4vbil9h1q'
        WHEN N'ngothaovy' THEN N'$2a$11$jU3fB2DvrukgtTirE2DHRO9s2KI4gfAWYqrmxvfDS.FdK2b5M.NWW'
        END,
        DangNhap + N'@saokhue.example',1,1,0,NULL,NULL,NULL,
        SYSUTCDATETIME(),NULL,@adminTaiKhoan,0,0
    FROM @nhanSu;
    INSERT INTO NhanSuMoiNhanSu.dbo.NhanVien
        (Id,TaiKhoanId,PhongBanId,ChucVuId,MaNhanVien,HoTen,NgaySinh,GioiTinh,
         SoDienThoai,DiaChi,QueQuan,TrinhDoHocVan,CCCD,DanToc,NgayVaoLam,
         TrangThaiLamViec,LuongCoBan,QuanLyTrucTiepId,NgayTao,NgayCapNhat,NguoiTaoId,DaXoa)
    SELECT n.Id,n.TaiKhoanId,p.Id,c.Id,n.Ma,n.HoTen,n.NgaySinh,n.GioiTinh,
        N'0903' + RIGHT(N'000000' + CAST(ROW_NUMBER() OVER (ORDER BY n.Ma) AS nvarchar(6)),6),
        N'Hà Nội',N'Hà Nội',N'Đại học',NULL,N'Kinh',n.NgayVaoLam,0,n.Luong,
        q.Id,SYSUTCDATETIME(),NULL,@adminTaiKhoan,0
    FROM @nhanSu n
    JOIN NhanSuMoiNhanSu.dbo.PhongBan p ON p.MaPhongBan=n.Phong
    JOIN NhanSuMoiNhanSu.dbo.ChucVu c ON c.MaChucVu=n.Chuc
    LEFT JOIN @nhanSu q ON q.Ma=n.QuanLyMa;
    INSERT INTO NhanSuMoiNhanSu.dbo.TaiKhoan_VaiTro (TaiKhoanId,VaiTroId)
    SELECT n.TaiKhoanId,v.Id FROM @nhanSu n
    JOIN NhanSuMoiNhanSu.dbo.VaiTro v ON v.MaVaiTro=n.VaiTro;
    UPDATE p SET TruongPhongId=n.Id
    FROM NhanSuMoiNhanSu.dbo.PhongBan p JOIN @nhanSu n ON n.Phong=p.MaPhongBan
    WHERE n.Chuc=N'TP';

    -- Quyền truy cập dự án được đồng bộ cùng với tài khoản mới.
    INSERT INTO NhanSuMoiDuAn.dbo.BangTaiKhoanQuyen
        (TaiKhoanId,NhanVienId,HoatDong,LaAdminGoc,LaQuanTriHeThong,
         VaiTroIdsJson,PhongBanId,PhongBanPhuTrachIdsJson,PhienBanDongBo)
    SELECT t.Id,n.Id,1,t.LaAdminGoc,
        CASE WHEN t.LaAdminGoc=1 THEN 1 ELSE 0 END,
        N'[' + STRING_AGG(N'"' + CONVERT(nvarchar(36),tv.VaiTroId) + N'"',N',') + N']',
        n.PhongBanId,
        CASE WHEN EXISTS (SELECT 1 FROM NhanSuMoiNhanSu.dbo.PhongBan p WHERE p.TruongPhongId=n.Id)
            THEN N'["' + CONVERT(nvarchar(36),n.PhongBanId) + N'"]' ELSE N'[]' END,
        DATEDIFF_BIG(MILLISECOND,'2000-01-01',SYSUTCDATETIME())
    FROM NhanSuMoiNhanSu.dbo.TaiKhoan t
    JOIN NhanSuMoiNhanSu.dbo.NhanVien n ON n.TaiKhoanId=t.Id
    JOIN NhanSuMoiNhanSu.dbo.TaiKhoan_VaiTro tv ON tv.TaiKhoanId=t.Id
    GROUP BY t.Id,n.Id,t.LaAdminGoc,n.PhongBanId;

    DECLARE @duAn TABLE
    (Id uniqueidentifier,Ten nvarchar(200),MoTa nvarchar(1000),
     Phong nvarchar(20),QuanLyMa nvarchar(20),NgayBatDau date,NgayKetThuc date,
     TrangThai int,Loai int);
    INSERT INTO @duAn VALUES
    (NEWID(),N'Nền tảng quản lý hợp đồng khách hàng',
     N'Số hóa quy trình tạo, phê duyệt và theo dõi hợp đồng dịch vụ.',N'CNTT',N'SK004','2026-07-01','2027-03-31',2,1),
    (NEWID(),N'Cổng thông tin nhân viên Sao Khuê',
     N'Tập trung hồ sơ nhân sự, đơn từ và truyền thông nội bộ.',N'NS',N'SK002','2026-09-01','2027-02-28',2,1),
    (NEWID(),N'Chuẩn hóa báo cáo tài chính',
     N'Thống nhất chỉ tiêu và quy trình lập báo cáo quản trị.',N'KT',N'SK003','2026-10-01','2027-04-30',2,0);
    INSERT INTO NhanSuMoiDuAn.dbo.DuAn
        (Id,NguoiTaoId,TenNguoiTao,TenDuAn,MoTa,NgayBatDau,NgayKetThucDuKien,
         NgayKetThucThucTe,TrangThaiDuAn,LoaiDuAn,DaXoa,MaYeuCau,DauVanTay,
         NgayTao,NgayCapNhat,PhongBanChuTriId,TenPhongBanChuTri)
    SELECT d.Id,n.Id,n.HoTen,d.Ten,d.MoTa,d.NgayBatDau,d.NgayKetThuc,NULL,
        d.TrangThai,d.Loai,0,NULL,N'',DATEADD(DAY,-20,SYSUTCDATETIME()),
        SYSUTCDATETIME(),p.Id,p.TenPhongBan
    FROM @duAn d JOIN @nhanSu n ON n.Ma=d.QuanLyMa
    JOIN NhanSuMoiNhanSu.dbo.PhongBan p ON p.MaPhongBan=d.Phong;
    INSERT INTO NhanSuMoiDuAn.dbo.ThanhVienDuAn
        (Id,DuAnId,NhanVienId,MaNhanVien,HoTen,TenChucVu,TenPhongBan,VaiTro,DaXoa,NgayThamGia)
    SELECT NEWID(),d.Id,n.Id,n.Ma,n.HoTen,c.TenChucVu,p.TenPhongBan,
        CASE WHEN n.Ma=d.QuanLyMa THEN 1 ELSE 0 END,0,
        DATEADD(DAY,7,CAST(d.NgayBatDau AS datetime2))
    FROM @duAn d JOIN @nhanSu n ON n.Phong=d.Phong OR
        (d.Phong=N'NS' AND n.Ma IN (N'SK008',N'SK010'))
    JOIN NhanSuMoiNhanSu.dbo.PhongBan p ON p.MaPhongBan=n.Phong
    JOIN NhanSuMoiNhanSu.dbo.ChucVu c ON c.MaChucVu=n.Chuc;
    INSERT INTO NhanSuMoiDuAn.dbo.GiaiDoanDuAn
        (Id,DuAnId,TenGiaiDoan,MoTa,ThuTu,NgayBatDau,NgayHanChot,TrangThai,
         LyDoMoLai,DaXoa,NguoiTaoId,NgayTao,NgayCapNhat)
    SELECT NEWID(),d.Id,N'Phân tích và triển khai',
        N'Hoàn thiện yêu cầu, thiết kế và các hạng mục ưu tiên.',1,
        d.NgayBatDau,d.NgayKetThuc,1,NULL,0,n.Id,
        DATEADD(DAY,-20,SYSUTCDATETIME()),SYSUTCDATETIME()
    FROM @duAn d JOIN @nhanSu n ON n.Ma=d.QuanLyMa;
    INSERT INTO NhanSuMoiDuAn.dbo.GiaoViec
        (Id,DuAnId,GiaiDoanId,PhongBanId,TuHoanTat,NguoiGiaoViecId,
         TenNguoiGiaoViec,NguoiNhanViecId,TenNguoiNhanViec,TieuDe,MoTa,
         NgayBatDau,NgayHanChot,NgayHoanThanh,TrangThaiViec,MucDoUuTien,
         DiemDanhGia,NhanXetPM,BaoCaoKetQuaNen,MaYeuCau,DauVanTay,NgayTao,NgayCapNhat)
    SELECT NEWID(),d.Id,g.Id,p.Id,0,q.Id,q.HoTen,n.Id,n.HoTen,
        CASE d.Phong WHEN N'CNTT' THEN N'Thiết kế chức năng hợp đồng'
            WHEN N'NS' THEN N'Rà soát quy trình nhân sự'
            ELSE N'Chuẩn hóa chỉ tiêu báo cáo' END,
        N'Hoàn thiện tài liệu và gửi người phụ trách rà soát.',
        DATEADD(DAY,-10,SYSUTCDATETIME()),DATEADD(DAY,20,SYSUTCDATETIME()),
        NULL,1,1,NULL,NULL,NULL,NULL,N'',SYSUTCDATETIME(),NULL
    FROM @duAn d JOIN @nhanSu q ON q.Ma=d.QuanLyMa
    JOIN @nhanSu n ON n.Phong=d.Phong AND n.Ma<>d.QuanLyMa
    JOIN NhanSuMoiNhanSu.dbo.PhongBan p ON p.MaPhongBan=d.Phong
    JOIN NhanSuMoiDuAn.dbo.GiaiDoanDuAn g ON g.DuAnId=d.Id;

    DECLARE @congViec TABLE
    (Phong nvarchar(20), NguoiNhanMa nvarchar(20), TieuDe nvarchar(200),
     MoTa nvarchar(1000), TrangThai int, UuTien int, HanSauNgay int);
    INSERT INTO @congViec VALUES
    (N'CNTT',N'SK008',N'Thiết kế mô hình dữ liệu hợp đồng',
     N'Định nghĩa thông tin khách hàng, phụ lục và lịch sử phê duyệt.',3,2,-8),
    (N'CNTT',N'SK009',N'Xây dựng luồng phê duyệt hợp đồng',
     N'Triển khai các bước kiểm tra và phê duyệt theo vai trò.',1,2,12),
    (N'CNTT',N'SK010',N'Kiểm thử quyền truy cập hợp đồng',
     N'Rà soát các tình huống xem, sửa và duyệt theo phòng ban.',1,1,18),
    (N'NS',N'SK006',N'Chuẩn hóa mẫu thông tin nhân viên',
     N'Đối chiếu các trường hồ sơ và quy trình cập nhật.',3,1,-5),
    (N'NS',N'SK006',N'Soạn hướng dẫn sử dụng cổng nhân viên',
     N'Viết hướng dẫn tạo đơn và cập nhật hồ sơ cá nhân.',1,1,15),
    (N'KT',N'SK007',N'Đối chiếu danh mục chỉ tiêu tài chính',
     N'Xác nhận nguồn số liệu cho báo cáo quản trị.',3,2,-2),
    (N'KT',N'SK007',N'Thiết kế mẫu báo cáo tháng',
     N'Thống nhất bố cục và cách tính chỉ tiêu.',1,1,21),
    (N'CNTT',N'SK009',N'Xây dựng bộ kiểm thử tích hợp',
     N'Kiểm tra kết nối giữa hồ sơ hợp đồng và thông báo.',0,1,25);
    INSERT INTO NhanSuMoiDuAn.dbo.GiaoViec
        (Id,DuAnId,GiaiDoanId,PhongBanId,TuHoanTat,NguoiGiaoViecId,
         TenNguoiGiaoViec,NguoiNhanViecId,TenNguoiNhanViec,TieuDe,MoTa,
         NgayBatDau,NgayHanChot,NgayHoanThanh,TrangThaiViec,MucDoUuTien,
         DiemDanhGia,NhanXetPM,BaoCaoKetQuaNen,MaYeuCau,DauVanTay,NgayTao,NgayCapNhat)
    SELECT NEWID(),d.Id,g.Id,p.Id,0,q.Id,q.HoTen,n.Id,n.HoTen,
        c.TieuDe,c.MoTa,DATEADD(DAY,-14,SYSUTCDATETIME()),
        DATEADD(DAY,c.HanSauNgay,SYSUTCDATETIME()),
        CASE WHEN c.TrangThai=3 THEN DATEADD(DAY,c.HanSauNgay-1,SYSUTCDATETIME()) ELSE NULL END,
        c.TrangThai,c.UuTien,
        CASE WHEN c.TrangThai=3 THEN 4 ELSE NULL END,
        CASE WHEN c.TrangThai=3 THEN N'Đã nghiệm thu kết quả.' ELSE NULL END,
        NULL,NULL,N'',DATEADD(DAY,-14,SYSUTCDATETIME()),SYSUTCDATETIME()
    FROM @congViec c JOIN @duAn d ON d.Phong=c.Phong
    JOIN @nhanSu q ON q.Ma=d.QuanLyMa
    JOIN @nhanSu n ON n.Ma=c.NguoiNhanMa
    JOIN NhanSuMoiNhanSu.dbo.PhongBan p ON p.MaPhongBan=d.Phong
    JOIN NhanSuMoiDuAn.dbo.GiaiDoanDuAn g ON g.DuAnId=d.Id;

    INSERT INTO NhanSuMoiNghiPhep.dbo.DonTu
        (Id,NhanVienId,NguoiDuyetId,TenNhanVien,MaNhanVien,TenPhongBan,
         TenChucVu,LaQuanLy,TenNguoiDuyet,LoaiDon,TuNgay,DenNgay,LyDo,
         TrangThaiDon,NgayTao,NgayDuyet,GhiChuCuaNguoiDuyet,MaYeuCau,DauVanTay)
    SELECT NEWID(),n.Id,q.Id,n.HoTen,n.Ma,p.TenPhongBan,c.TenChucVu,0,
        q.HoTen,0,DATEADD(DAY,14,SYSUTCDATETIME()),
        DATEADD(DAY,15,SYSUTCDATETIME()),
        N'Nghỉ phép năm theo kế hoạch cá nhân.',1,
        DATEADD(DAY,-5,SYSUTCDATETIME()),
        DATEADD(DAY,-3,SYSUTCDATETIME()),
        N'Đã sắp xếp bàn giao công việc.',NULL,N''
    FROM @nhanSu n JOIN @nhanSu q ON q.Ma=n.QuanLyMa
    JOIN NhanSuMoiNhanSu.dbo.PhongBan p ON p.MaPhongBan=n.Phong
    JOIN NhanSuMoiNhanSu.dbo.ChucVu c ON c.MaChucVu=n.Chuc
    WHERE n.Ma IN (N'SK006',N'SK008',N'SK011');
    INSERT INTO NhanSuMoiNghiPhep.dbo.DonTu
        (Id,NhanVienId,NguoiDuyetId,TenNhanVien,MaNhanVien,TenPhongBan,
         TenChucVu,LaQuanLy,TenNguoiDuyet,LoaiDon,TuNgay,DenNgay,LyDo,
         TrangThaiDon,NgayTao,NgayDuyet,GhiChuCuaNguoiDuyet,MaYeuCau,DauVanTay)
    SELECT NEWID(),n.Id,q.Id,n.HoTen,n.Ma,p.TenPhongBan,c.TenChucVu,0,
        q.HoTen,0,DATEADD(DAY,25,SYSUTCDATETIME()),
        DATEADD(DAY,26,SYSUTCDATETIME()),
        N'Nghỉ phép năm để giải quyết việc gia đình.',0,
        SYSUTCDATETIME(),NULL,NULL,NULL,N''
    FROM @nhanSu n JOIN @nhanSu q ON q.Ma=n.QuanLyMa
    JOIN NhanSuMoiNhanSu.dbo.PhongBan p ON p.MaPhongBan=n.Phong
    JOIN NhanSuMoiNhanSu.dbo.ChucVu c ON c.MaChucVu=n.Chuc
    WHERE n.Ma IN (N'SK009',N'SK012');

    DECLARE @thongBao TABLE (TieuDe nvarchar(200), NoiDung nvarchar(1000), NguoiGuiMa nvarchar(20), NgayTruoc int);
    INSERT INTO @thongBao VALUES
    (N'Lịch họp giao ban tuần',
     N'Các trưởng phòng cập nhật tiến độ và các vấn đề cần phối hợp trước 16:00 thứ Sáu.',N'SK001',2),
    (N'Cập nhật lịch nghỉ đầu năm',
     N'Nhân viên đăng ký kế hoạch nghỉ trên hệ thống để phòng Nhân sự tổng hợp.',N'SK002',4),
    (N'Hoàn tất đối chiếu chứng từ tháng',
     N'Các bộ phận gửi chứng từ phát sinh trước ngày chốt báo cáo nội bộ.',N'SK003',6),
    (N'Tiến độ cổng thông tin nhân viên',
     N'Nhóm triển khai đã hoàn thành rà soát yêu cầu và đang chuẩn bị bản thử nghiệm.',N'SK004',1),
    (N'Cập nhật tài liệu khách hàng',
     N'Phòng Kinh doanh cập nhật hồ sơ khách hàng mới vào kho chung của bộ phận.',N'SK005',3);
    INSERT INTO NhanSuMoiThongBao.dbo.ThongBao
        (Id,TieuDe,NoiDung,NguoiGuiId,TenNguoiGui,LoaiThongBao,DuAnId,
         PhongBanId,TaiNguyenId,Nguon,NgayTao,MaYeuCau,DauVanTay)
    SELECT NEWID(),b.TieuDe,b.NoiDung,
        n.Id,n.HoTen,2,NULL,NULL,NULL,N'ThuCong',
        DATEADD(DAY,-b.NgayTruoc,SYSUTCDATETIME()),NULL,N''
    FROM @thongBao b JOIN @nhanSu n ON n.Ma=b.NguoiGuiMa;
    INSERT INTO NhanSuMoiThongBao.dbo.ThongBaoNguoiNhan
        (Id,ThongBaoId,NhanVienId,DaDoc,NgayDoc)
    SELECT NEWID(),t.Id,n.Id,0,NULL
    FROM NhanSuMoiThongBao.dbo.ThongBao t
    CROSS JOIN NhanSuMoiNhanSu.dbo.NhanVien n
    WHERE n.DaXoa=0;

    IF (SELECT COUNT(*) FROM NhanSuMoiNhanSu.dbo.NhanVien WHERE DaXoa=0) <> 13
        THROW 51001,N'Số nhân viên không đúng sau khi tạo dữ liệu.',1;
    IF (SELECT COUNT(*) FROM NhanSuMoiDuAn.dbo.DuAn WHERE DaXoa=0) <> 3
        THROW 51002,N'Số dự án không đúng sau khi tạo dữ liệu.',1;
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

const fs = require('fs');
const path = require('path');
const { createRequire } = require('module');
const napThuVien = createRequire(path.resolve(__dirname, '../../quanlynhanfe/package.json'));
const signalR = napThuVien('@microsoft/signalr');
const goc = path.resolve(__dirname, '..');
const tep = path.join(goc, 'KiemTraChay/ThongBaoLocal.json');
const mau = JSON.parse(fs.readFileSync(tep, 'utf8').replace(/^\uFEFF/, ''));
const ketQua = [];
const api = 'http://localhost:5214';
/// Ghi kết quả kiểm thử mà không ghi token hoặc thông tin đăng nhập.
function KiemTra(ten, dat) {
    ketQua.push({Ten:ten, Dat:!!dat}); console.log((dat ? 'DAT ' : 'LOI ') + ten);
    if (!dat) throw new Error(ten);
}
/// Gọi API kiểm thử trên Gateway bằng phiên người dùng đã tạo trong bộ Thông báo.
async function GoiApiAsync(duongDan, token, noiDung, phuongThuc = 'POST') {
    const phanHoi = await fetch(api + '/api/' + duongDan, {
        method: phuongThuc, headers: {'Authorization':'Bearer ' + token,'Content-Type':'application/json'},
        body: noiDung === undefined ? undefined : JSON.stringify(noiDung)
    });
    return {ma:phanHoi.status, duLieu:await phanHoi.json().catch(() => null)};
}
/// Chờ tín hiệu thật với thời hạn, không coi kết nối thành công là đã nhận thông báo.
async function DoiDenAsync(dieuKien, miliGiay = 20000) {
    const batDau=Date.now();
    while(!dieuKien() && Date.now()-batDau < miliGiay) await new Promise(xacNhan => setTimeout(xacNhan, 200));
    return dieuKien();
}
/// Tạo kết nối có Bearer; dùng long polling để kiểm chứng HTTP qua Gateway mà không lệ thuộc proxy WebSocket của máy.
function TaoKetNoi(token) {
    return new signalR.HubConnectionBuilder().withUrl(api + '/thongbaohub', {
        accessTokenFactory:() => token, transport:signalR.HttpTransportType.LongPolling
    }).configureLogging(signalR.LogLevel.None).build();
}
/// Kiểm tra nhận đúng nhóm cá nhân, nhận lại sau reconnect và đọc hộp thư sau restart API.
async function ChayAsync() {
    for (const vaiTro of ['NhanVien','QuanLy']) {
        const ten = mau['ten'+vaiTro];
        const r = await GoiApiAsync('xac-thuc/dang-nhap', '', {tenDangNhap:ten,matKhau:mau.matKhauThu});
        KiemTra('Dang nhap de thu SignalR '+vaiTro, r.ma === 200);
        mau['token'+vaiTro] = r.duLieu.accessToken;
    }
    // Tài khoản ngoài phạm vi lấy phiên mới nếu fixture của lượt trước đã hết hạn.
    const rKhac = await GoiApiAsync('xac-thuc/dang-nhap', '', {tenDangNhap:mau.tenQuanLy+'b',matKhau:mau.matKhauThu});
    KiemTra('Dang nhap nguoi ngoai de thu cach ly', rKhac.ma === 200);
    mau.tokenKhac = rKhac.duLieu.accessToken;
    fs.writeFileSync(tep, JSON.stringify(mau,null,2));
    const nhanVien=TaoKetNoi(mau.tokenNhanVien), nguoiKhac=TaoKetNoi(mau.tokenKhac);
    const tinNhan=[], tinKhac=[];
    nhanVien.on('ThongBaoMoi', tin => tinNhan.push(tin.thongBaoId));
    nguoiKhac.on('ThongBaoMoi', tin => tinKhac.push(tin.thongBaoId));
    try {
        await nhanVien.start(); await nguoiKhac.start();
        KiemTra('Hai ket noi SignalR duoc xac thuc', nhanVien.state === 'Connected' && nguoiKhac.state === 'Connected');
        let biChan=false;
        try { await nguoiKhac.invoke('JoinGroup', 'nhan-vien:'+mau.nhanVienId); } catch { biChan=true; }
        KiemTra('Client khong tu vao nhom nguoi khac', biChan);
        const gui = {...mau.noiDungGui, tieuDe:'SignalR ' + Date.now()};
        const r = await GoiApiAsync('thong-bao/gui-tin', mau.tokenQuanLy, gui);
        KiemTra('Gui tin de thu realtime', r.ma === 200);
        KiemTra('Nguoi nhan nhan duoc SignalR sau khi luu', await DoiDenAsync(() => tinNhan.includes(r.duLieu.id)));
        const hopThu = await GoiApiAsync('thong-bao/cua-toi?soLuong=100', mau.tokenNhanVien, undefined, 'GET');
        KiemTra('Tai luc co SignalR hop thu da ton tai', hopThu.ma === 200 && hopThu.duLieu.danhSach.some(t => t.thongBaoId === r.duLieu.id));
        KiemTra('Thoi gian hop thu xuat UTC ro rang', hopThu.duLieu.danhSach.every(t => t.ngayTao.endsWith('Z')));
        const lichSu = await GoiApiAsync('thong-bao/lich-su-gui', mau.tokenQuanLy, undefined, 'GET');
        KiemTra('Thoi gian lich su gui xuat UTC ro rang', lichSu.ma === 200 && lichSu.duLieu.danhSach.every(t => t.thoiGianGui.endsWith('Z')));
        KiemTra('Nguoi ngoai khong nhan tin phong rieng', !tinKhac.includes(r.duLieu.id));
        await nhanVien.stop();
        const ngoaiTuyen = await GoiApiAsync('thong-bao/gui-tin', mau.tokenQuanLy, {...gui,tieuDe:'Ngoai tuyen '+Date.now()});
        KiemTra('Gui tin khi nguoi nhan offline', ngoaiTuyen.ma === 200);
        await nhanVien.start();
        const docLai = await GoiApiAsync('thong-bao/cua-toi?soLuong=100', mau.tokenNhanVien, undefined, 'GET');
        KiemTra('Reconnect doc lai duoc tin luc offline', docLai.duLieu.danhSach.some(t => t.thongBaoId === ngoaiTuyen.duLieu.id));
        const moi = await GoiApiAsync('thong-bao/gui-tin', mau.tokenQuanLy, {...gui,tieuDe:'Sau reconnect '+Date.now()});
        KiemTra('Reconnect tiep tuc nhan realtime', moi.ma === 200 && await DoiDenAsync(() => tinNhan.includes(moi.duLieu.id)));
        const gia = TaoKetNoi(mau.tokenNhanVien+'x');
        let tuChoi=false;
        try { await gia.start(); } catch { tuChoi=true; } finally { await gia.stop(); }
        KiemTra('Hub tu choi token gia', tuChoi);
        const dangXuat = await GoiApiAsync('xac-thuc/dang-xuat', mau.tokenNhanVien, {});
        KiemTra('Dang xuat phien thu SignalR', dangXuat.ma === 200);
        const sauDangXuat = await GoiApiAsync('thong-bao/gui-tin', mau.tokenQuanLy, {...gui,tieuDe:'Sau dang xuat '+Date.now()});
        KiemTra('Gui de kiem tra ket noi cu sau dang xuat', sauDangXuat.ma === 200);
        KiemTra('Ket noi cu bi ngat truoc khi phat tin moi', await DoiDenAsync(() => nhanVien.state === 'Disconnected'));
        KiemTra('Token da thu hoi khong nhan tin tren ket noi cu', !tinNhan.includes(sauDangXuat.duLieu.id));
        const cu = TaoKetNoi(mau.tokenNhanVien);
        tuChoi=false;
        try { await cu.start(); } catch { tuChoi=true; } finally { await cu.stop(); }
        KiemTra('Hub tu choi ket noi moi bang token da thu hoi', tuChoi);
        const moiPhien = await GoiApiAsync('xac-thuc/dang-nhap', '', {tenDangNhap:mau.tenNhanVien,matKhau:mau.matKhauThu});
        KiemTra('Khoi phuc phien nhan vien sau thu', moiPhien.ma === 200);
        mau.tokenNhanVien = moiPhien.duLieu.accessToken;
        fs.writeFileSync(tep, JSON.stringify(mau,null,2));
    } finally { await Promise.allSettled([nhanVien.stop(),nguoiKhac.stop()]); }
}
ChayAsync().catch(loi => { console.error('Kiem tra SignalR that bai: '+loi.message); process.exitCode=1; })
    .finally(() => {
        fs.writeFileSync(path.join(goc,'KiemTraChay/KetQuaSignalRThongBao.json'),JSON.stringify(ketQua,null,2));
        console.log('Tong '+ketQua.length+' kiem tra SignalR.');
    });

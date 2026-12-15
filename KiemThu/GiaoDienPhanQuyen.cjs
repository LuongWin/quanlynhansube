// Chạy với Chrome và playwright-core trên bản build Angular riêng. Chỉ dùng Gateway thử nghiệm.
const { chromium } = require('playwright-core');
const fs = require('node:fs');
const path = require('node:path');
const kiem = require('node:assert/strict');
const { randomUUID } = require('node:crypto');
const thuMuc = path.join(__dirname, '../KiemTraChay/MocDE');
const goc = path.join(thuMuc, process.argv[2] === 'production' ? 'production' : 'development', 'browser');
const trang = 'http://localhost:4200';
const api = 'http://127.0.0.1:15214/api';
const ma = 'gd' + randomUUID().slice(0, 8);
const matKhau = 'Thu@8' + randomUUID().slice(0, 12);
const loi = [];
let soCa = 0;

function dat(ten) {
  console.log('ĐẠT', ++soCa, ten);
}

async function goiAsync(duong, token, noiDung, phienBan) {
  const traLoi = await fetch(api + duong, {
    method: phienBan ? 'PUT' : noiDung ? 'POST' : 'GET',
    headers: { 'Content-Type': 'application/json', ...(token ? {Authorization: 'Bearer ' + token} : {}),
      ...(phienBan ? {'If-Match': phienBan} : {}) },
    body: noiDung ? JSON.stringify(noiDung) : undefined
  });
  kiem.ok(traLoi.ok, duong + ' HTTP ' + traLoi.status);
  const noi = await traLoi.text();
  return { data: noi ? JSON.parse(noi) : null, etag: traLoi.headers.get('etag') };
}

async function moAsync(trinhDuyet) {
  const cuaSo = await trinhDuyet.newContext({ viewport: {width: 1440, height: 1000} });
  const p = await cuaSo.newPage();
  p.setDefaultTimeout(25000);
  p.on('requestfailed', r => {
    if (r.url().includes('/api/')) console.log('Lỗi kết nối', new URL(r.url()).origin, new URL(r.url()).pathname, r.failure()?.errorText);
  });
  p.on('console', m => {
    if (m.text().includes('CORS') || m.text().includes('address space')) console.log(m.text().slice(0,250));
  });
  p.on('pageerror', e => loi.push(e.message.slice(0, 160)));
  p.on('dialog', d => d.accept());
  p.on('response', r => {
    if (r.status() >= 400 && r.url().includes('/api/')) console.log(r.status(), new URL(r.url()).pathname);
  });
  await p.route('**/*', r => [trang, 'http://localhost:15214'].includes(new URL(r.request().url()).origin) ? r.continue() : r.abort());
  return p;
}

async function dangNhapAsync(p, ten = 'admin', mk = 'Admin@123') {
  await p.goto(trang + '/dang-nhap');
  await p.fill('#tenDangNhap',ten);
  await p.fill('#matKhau',mk);
  const cho = p.waitForResponse(r => r.url().endsWith('/phan-quyen/cua-toi'));
  await p.click('button[type=submit]');
  kiem.equal((await cho).status(),200);
  await p.waitForURL('**/nhan-vien');
}

// Phục vụ bản thử qua loopback thật để Chrome kiểm tra CORS như khi chạy Angular.
const mayChu = require('node:http').createServer((yeuCau, traLoi) => {
  const url = new URL(yeuCau.url, trang);
  let ten = path.resolve(goc, '.' + url.pathname);
  if (!ten.startsWith(goc + path.sep) || !fs.existsSync(ten) || !fs.statSync(ten).isFile())
    ten = path.join(goc,'index.html');
  const loai = {'.js':'text/javascript','.css':'text/css','.html':'text/html','.svg':'image/svg+xml','.png':'image/png','.woff2':'font/woff2'};
  traLoi.setHeader('Content-Type',loai[path.extname(ten)] || 'application/octet-stream');
  traLoi.end(ten.endsWith('.js') ? fs.readFileSync(ten,'utf8').replaceAll('localhost:5214','localhost:15214') : fs.readFileSync(ten));
});

async function chayAsync() {
  kiem.ok(fs.existsSync(path.join(goc,'index.html')));
  const taiKhoan = (await goiAsync('/xac-thuc/dang-nhap',null,{tenDangNhap:'admin',matKhau:'Admin@123'})).data;
  const token = taiKhoan.accessToken;
  const dm = (await goiAsync('/phan-quyen/danh-muc',token)).data;
  const vaiTro = ten => dm.vaiTro.find(v=>v.maVaiTro === ten).id;
  const duong = ten => '/phan-quyen/vai-tro/' + vaiTro(ten);
  const cu = await goiAsync(duong('USER'), token);
  const banDau = await goiAsync(duong('ADMIN'),token);
  kiem.equal(banDau.data.quyen.length,6,'Chỉ chạy với quyền ADMIN mặc định trên môi trường thử');
  kiem.equal(cu.data.quyen.length,0,'Chỉ chạy trên bộ quyền USER mặc định của môi trường thử');
  const chucVu = (await goiAsync('/chuc-vu',token)).data.danhSach;
  const phong = (await goiAsync('/phong-ban',token,{maPhongBan:ma,tenPhongBan:'Phòng thử '+ma})).data;
  for (const [ten,cv,vt] of [[ma+'ql','TP','MANAGER'],[ma,'DEV','USER']]) {
    await goiAsync('/tai-khoan/tao-moi',token,{tenDangNhap:ten,matKhau,email:ten+'@example.invalid',
      hoTen:'Kiểm thử '+ten, ngaySinh:'1995-01-02T00:00:00',gioiTinh:0,phongBanId:phong.id,
      chucVuId:chucVu.find(c=>c.maChucVu===cv).id,vaiTroIds:[vaiTro(vt)]});
  }
  const ql = (await goiAsync('/xac-thuc/dang-nhap',null,{tenDangNhap:ma+'ql',matKhau})).data;
  const nhanVien = (await goiAsync('/xac-thuc/dang-nhap',null,{tenDangNhap:ma,matKhau})).data;
  const duLieu = {hoTen:'Hồ sơ thử '+ma,ngaySinh:'1995-01-02T00:00:00',gioiTinh:'Nam',diaChi:'Địa chỉ thử'};
  const capNhatAsync = async (url,quyen,noiDung) => {
    const kq = await fetch(api+url,{method:'PUT',headers:{Authorization:'Bearer '+quyen,'Content-Type':'application/json'},
      body:JSON.stringify(noiDung)});
    if (kq.status !== 200) {
      const loi = await kq.json();
      throw new Error(url+' HTTP '+kq.status+' '+(loi.message || Object.keys(loi.errors || {}).join(',')));
    }
  };
  await capNhatAsync('/nhan-vien/ho-so-cua-toi',nhanVien.accessToken,duLieu);
  const docHoSoAsync = async () => (await goiAsync('/nhan-vien/ho-so-cua-toi',nhanVien.accessToken)).data;
  kiem.equal((await docHoSoAsync()).diaChi,duLieu.diaChi);
  await capNhatAsync('/nhan-vien/'+nhanVien.nhanVienId,token,{...duLieu,hoTen:'Đã sửa '+ma,
    tenDangNhap:ma,email:ma+'@example.invalid',phongBanId:phong.id,chucVuId:chucVu.find(c=>c.maChucVu==='DEV').id,laTruongPhong:false});
  kiem.equal((await docHoSoAsync()).hoTen,'Đã sửa '+ma);
  dat('Tạo tài khoản, tự sửa hồ sơ, Admin gốc sửa nhân viên khác phòng và đọc lại');
  const gan = await fetch(api+'/phong-ban/'+phong.id,{method:'PUT',headers:{Authorization:'Bearer '+token,'Content-Type':'application/json'},
    body:JSON.stringify({tenPhongBan:phong.tenPhongBan,truongPhongId:ql.nhanVienId})});
  kiem.equal(gan.status,200);
  const trinhDuyet = await chromium.launch({channel:'chrome',headless:true, args:['--host-resolver-rules=MAP localhost:4200 127.0.0.1:'+mayChu.address().port+',MAP localhost 127.0.0.1']});
  const p = await moAsync(trinhDuyet);
  let hienTai = p;
  const menu = 'nav a[href="/phong-ban"]';
  const cauHinh = 'nav a[href="/phan-quyen"]';
  const nut = (cuaSo,ten) => cuaSo.getByRole('button',{name:ten,exact:true});
  const o = (cuaSo,ten) => cuaSo.getByRole('checkbox',{name:ten,exact:true});
  const chonAsync = async cuaSo => {
    const doi = cuaSo.waitForResponse(r=>r.url().endsWith(duong('USER')));
    await cuaSo.selectOption('#vaiTro',vaiTro('USER'));
    kiem.equal((await doi).status(),200);
    await o(cuaSo,'Xem phòng ban').waitFor();
  };
  const luuAsync = async (cuaSo,maHttp=200) => {
    const doi = cuaSo.waitForResponse(r=>r.request().method()==='PUT' && r.url().includes('/phan-quyen/vai-tro/'));
    await nut(cuaSo,'Lưu thay đổi').click();
    kiem.equal((await doi).status(),maHttp);
  };
  try {
    await p.goto(trang+'/phong-ban');
    await p.waitForURL('**/dang-nhap');
    dat('Chưa đăng nhập mở URL trực tiếp');
    await dangNhapAsync(p);
    await p.locator(menu).waitFor();
    await p.locator(cauHinh).click();
    await o(p,'Xem phòng ban').waitFor();
    await p.screenshot({path:path.join(thuMuc,'phan-quyen-'+(process.argv[2] || 'development')+'.png')});
    kiem.equal(await p.getByRole('checkbox').count(),6);
    dat('Đăng nhập, menu Admin và ma trận 6 quyền');
    await chonAsync(p);
    kiem.ok(await o(p,'Thêm phòng ban').isDisabled());
    const khac = await moAsync(trinhDuyet);
    await dangNhapAsync(khac);
    await khac.locator(cauHinh).click();
    await o(khac,'Xem phòng ban').waitFor();
    await chonAsync(khac);
    await o(p,'Xem phòng ban').check();
    await luuAsync(p);
    await o(khac,'Xem phòng ban').check();
    await o(khac,'Sửa thông tin').check();
    await luuAsync(khac,412);
    await nut(khac,'Tải lại quyền').click();
    await o(khac,'Xem phòng ban').waitFor();
    kiem.ok(await o(khac,'Xem phòng ban').isChecked());
    kiem.ok(!await o(khac,'Sửa thông tin').isChecked());
    dat('Khóa quyền phụ thuộc và hai Admin xung đột, nạp lại');
    const nv = await moAsync(trinhDuyet);
    hienTai = nv;
    await dangNhapAsync(nv,ma,matKhau);
    await nv.locator(menu).click();
    await nv.locator('h3').first().waitFor();
    kiem.equal(await nv.locator(cauHinh).count(),0);
    kiem.equal(await nv.getByText('Thêm Phòng Ban',{exact:true}).count(),0);
    kiem.equal(await nv.locator('[title="Chỉnh sửa phòng ban"],[title="Xóa phòng ban"]').count(),0);
    const cacYeuCau = [];
    nv.on('request',r=>cacYeuCau.push(new URL(r.url()).pathname));
    await nv.goto(trang+'/phong-ban/'+phong.id);
    await nv.locator('app-chi-tiet-phong-ban h1,app-chi-tiet-phong-ban h2').first().waitFor();
    await nv.reload();
    await nv.locator('app-chi-tiet-phong-ban h1,app-chi-tiet-phong-ban h2').first().waitFor();
    kiem.equal(await nv.getByText('Chỉnh sửa thông tin',{exact:false}).count(),0);
    kiem.equal(await nv.getByText('Danh sách Nhân sự',{exact:false}).count(),0);
    kiem.ok(!cacYeuCau.some(u=>u.includes('ung-vien-truong-phong') || u.includes('/nhan-vien/danh-sach') || u.endsWith('/nhan-vien') && u.includes('/api/')));
    dat('USER chỉ Xem, F5 chi tiết, không tải hồ sơ hoặc ứng viên');
    await nv.goto(trang+'/phan-quyen');
    await nv.waitForURL('**/khong-co-quyen**');
    dat('USER không mở được cấu hình qua URL');
    await o(p,'Sửa thông tin').check();
    await luuAsync(p);
    await nv.goto(trang+'/phong-ban/'+phong.id);
    await nv.getByText('Chỉnh sửa thông tin').click();
    kiem.equal(await nv.locator('#truongPhong').count(),0);
    await nv.locator('[formcontrolname="moTa"]').fill('Sửa mô tả');
    const ghi = nv.waitForResponse(r=>r.request().method()==='PUT' && r.url().endsWith(phong.id));
    await nv.getByRole('button',{name:/Lưu/i}).last().click();
    const traLoi = await ghi;
    kiem.equal(traLoi.status(),200);
    kiem.equal((await traLoi.json()).truongPhongId,ql.nhanVienId);
    dat('Sửa mô tả giữ trưởng phòng, không tải ứng viên');
    await nv.getByText('Chỉnh sửa thông tin').click();
    await nv.locator('[formcontrolname="moTa"]').fill('Không được lưu');
    await o(p,'Sửa thông tin').uncheck();
    await luuAsync(p);
    let soLanGhi = 0;
    nv.on('request', r => { if (r.method()==='PUT') soLanGhi++; });
    const tuChoi = nv.waitForResponse(r=>r.request().method()==='PUT');
    await nv.getByRole('button',{name:/Lưu/i}).last().click();
    kiem.equal((await tuChoi).status(),403);
    await nv.getByText('Chỉnh sửa thông tin').waitFor({state:'detached'});
    kiem.equal(soLanGhi,1);
    dat('403 khi đang sửa, đóng biểu mẫu và không gửi lại thao tác');
    await o(p,'Xem phòng ban').uncheck();
    await luuAsync(p);
    await nv.evaluate(()=>window.dispatchEvent(new Event('focus')));
    await nv.waitForURL('**/khong-co-quyen**');
    kiem.equal(await nv.locator(menu).count(),0);
    await nv.goto(trang+'/phong-ban');
    await nv.waitForURL('**/khong-co-quyen**');
    dat('Thu hồi trên cùng phiên, quay lại cửa sổ và URL trực tiếp');
    await nv.click('[title="Đăng xuất"]');
    await nv.waitForURL('**/dang-nhap');
    await dangNhapAsync(nv,ma+'ql',matKhau);
    await nv.goto(trang+'/phong-ban/'+phong.id);
    await nv.getByText('Danh sách Nhân sự').first().click();
    await nv.locator('tbody tr').first().waitFor();
    const phongKhac = (await goiAsync('/phong-ban/danh-muc',token)).data.find(x=>x.id!==phong.id);
    await nv.goto(trang+'/phong-ban/'+phongKhac.id);
    await nv.locator('app-chi-tiet-phong-ban h1,app-chi-tiet-phong-ban h2').first().waitFor();
    kiem.equal(await nv.getByText('Danh sách Nhân sự').count(),0);
    dat('Đổi tài khoản, quản lý thấy nhân sự đúng phòng');
    hienTai = p;
    await p.locator(menu).click();
    await p.getByText('Thêm Phòng Ban',{exact:true}).click();
    await p.locator('#truongPhong').waitFor();
    await p.fill('[formcontrolname="maPhongBan"]','x'+ma);
    await p.fill('[formcontrolname="tenPhongBan"]','Tạm '+ma);
    await p.getByText('Khởi Tạo Ngay').click();
    const the = p.locator('div[ng-reflect-router-link],div[routerlink],div.group').filter({has:p.getByRole('heading',{name:'Tạm '+ma})}).last();
    await the.hover();
    await the.locator('[title="Chỉnh sửa phòng ban"]').click();
    await p.fill('[formcontrolname="tenPhongBan"]','Đổi '+ma);
    await p.getByText('Lưu Thay Đổi').click();
    const doi = p.locator('div.group').filter({has:p.getByRole('heading',{name:'Đổi '+ma})}).last();
    await doi.hover();
    await doi.locator('[title="Xóa phòng ban"]').click();
    await p.getByText('Xác Nhận Xóa',{exact:true}).click();
    await doi.waitFor({state:'detached'});
    dat('Admin thêm, sửa, xóa và tải ứng viên');
    await p.locator(cauHinh).click();
    await o(p,'Xem phòng ban').waitFor();
    await o(p,'Xem phòng ban').uncheck();
    await luuAsync(p);
    await p.locator(menu).waitFor();
    await p.locator(cauHinh).waitFor();
    await p.goto(trang+'/nhan-vien');
    await p.getByRole('button',{name:/Thêm tài khoản/}).first().click();
    await p.locator('select[formcontrolname="phongBanId"] option[value="'+phong.id+'"]').first().waitFor({state:'attached'});
    await p.goto(trang+'/thong-bao');
    await p.getByText('Chọn khối phòng').click();
    const luaChon = p.locator('select[formcontrolname="doiTuongIds"] option').filter({hasText:phong.tenPhongBan});
    await luaChon.waitFor({state:'attached'});
    await p.locator('select[formcontrolname="doiTuongIds"]').selectOption(await luaChon.elementHandle());
    dat('Admin gốc bỏ ma trận vẫn đủ quyền và mở được hai ô chọn');
    await p.locator(cauHinh).click();
    await o(p,'Xem phòng ban').waitFor();
    for (const ten of ['Xem phòng ban','Thêm phòng ban','Sửa thông tin','Xóa phòng ban','Phân công trưởng phòng','Xem nhân sự'])
      await o(p,ten).check();
    await luuAsync(p);
    await p.locator(menu).waitFor();
    dat('Admin tự khôi phục quyền trên giao diện');
    const taoLoi = maHttp => r => r.fulfill({status:maHttp,
      headers:{'Access-Control-Allow-Origin':trang,'Access-Control-Allow-Credentials':'true'},json:{message:'Lỗi thử nghiệm'}});
    await p.route('**/api/phan-quyen/cua-toi',taoLoi(503),{times:1});
    await p.locator(menu).click();
    await p.waitForURL('**/khong-co-quyen**');
    kiem.equal(await p.locator(menu).count(),0);
    await p.getByRole('link',{name:'Thử lại'}).click();
    await p.waitForURL('**/phong-ban');
    dat('Lỗi đọc quyền đóng trang và có thể thử lại');
    await p.route('**/api/phan-quyen/cua-toi',taoLoi(401),{times:1});
    const lamMoi = p.waitForResponse(r=>r.url().endsWith('/lam-moi-token'));
    await p.reload();
    kiem.equal((await lamMoi).status(),200);
    await p.locator(cauHinh).waitFor();
    dat('Làm mới phiên thật sau một phản hồi 401 mô phỏng');
    await p.route('**/api/phan-quyen/cua-toi',taoLoi(401),{times:1});
    await p.route('**/api/xac-thuc/lam-moi-token',taoLoi(401),{times:1});
    await p.reload();
    await p.waitForURL('**/dang-nhap');
    kiem.equal(await p.locator(cauHinh).count(),0);
    dat('Làm mới thất bại xóa trạng thái và quay lại đăng nhập');
    kiem.deepEqual(loi,[]);
  } catch (e) {
    console.log('Trang khi lỗi',hienTai.url(), 'Lỗi ứng dụng',loi);
    await hienTai.screenshot({path:path.join(thuMuc,'loi.png')});
    throw e;
  } finally {
    try {
      const moi = await goiAsync(duong('USER'),token);
      if (moi.data.quyen.length) await goiAsync(duong('USER'),token,{quyen:cu.data.quyen},moi.etag);
      const qt = await goiAsync(duong('ADMIN'),token);
      if (!qt.data.quyen.length) await goiAsync(duong('ADMIN'),token,{quyen:banDau.data.quyen},qt.etag);
    } finally { await trinhDuyet.close(); }
  }
}

mayChu.listen(0,'127.0.0.1',()=>chayAsync().catch(e=>{ console.error(e.message); process.exitCode=1; }).finally(()=>mayChu.close()));

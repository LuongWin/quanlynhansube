import fs from 'node:fs';
import path from 'node:path';
import { pathToFileURL, fileURLToPath } from 'node:url';
import { createRequire } from 'node:module';
import assert from 'node:assert/strict';

const goc = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../quanlynhanfe');
const nhap = createRequire(path.join(goc, 'package.json'));
const tai = ten => import(pathToFileURL(nhap.resolve(ten)).href);
await tai('@angular/compiler');
const core = await tai('@angular/core');
const rx = await tai('rxjs');
const ts = nhap('typescript');
class PhanQuyenService {}
const ma = fs.readFileSync(path.join(goc,'src/app/store/phan-quyen.store.ts'),'utf8');
const js = ts.transpileModule(ma,{compilerOptions:{
  experimentalDecorators:true,target:ts.ScriptTarget.ES2022,module:ts.ModuleKind.CommonJS
}}).outputText;
const thuVien = {
  '@angular/core':core,rxjs:rx,
  '../core/services/phan-quyen.service':{PhanQuyenService},
  '../models/phan-quyen.model':{PHONG_BAN:'PHONG_BAN',HoatDong:{Xem:1,Them:2,Sua:3,Xoa:4,PhanCongTruongPhong:5,XemNhanSu:6}}
};
const xuat = {};
new Function('exports','require',js)(xuat,ten=>thuVien[ten]);
let soLan = 0;
const danhSach = [];
const gia = {cuaToi(){soLan++;const q=new rx.Subject();danhSach.push(q);return q;}};
const phamVi = core.Injector.create({providers:[{provide:PhanQuyenService,useValue:gia}]});
const quyen = core.runInInjectionContext(phamVi,()=>new xuat.PhanQuyenStore());
const duLieu = id => ({taiKhoanId:id,quyen:[{maChucNang:'PHONG_BAN',hoatDong:1},{maChucNang:'PHONG_BAN',hoatDong:3}],
  trinhDon:[{maChucNang:'PHONG_BAN'}],laQuanTriPhanQuyen:true,phamViNhanSu:{toanBo:false,phongBanIds:[]}});
quyen.doiPhien('a');
const mot = rx.firstValueFrom(quyen.tai());
const hai = rx.firstValueFrom(quyen.tai(true));
assert.equal(soLan,1);
danhSach.at(-1).next(duLieu('a'));
danhSach.at(-1).complete();
assert.deepEqual(await Promise.all([mot,hai]),[true,true]);
assert.equal(quyen.sua(),true);
assert.equal(await rx.firstValueFrom(quyen.tai()),true);
assert.equal(soLan,1);
console.log('ĐẠT gộp yêu cầu đồng thời và đọc lại trong phiên');

const cu = rx.firstValueFrom(quyen.tai(true),{defaultValue:false});
const nguonCu = danhSach.at(-1);
quyen.doiPhien('b');
assert.equal(await cu,false);
assert.equal(quyen.quanTri(),false);
assert.equal(quyen.sua(),false);
const moi = rx.firstValueFrom(quyen.tai());
nguonCu.next(duLieu('a'));
assert.equal(quyen.sua(),false);
danhSach.at(-1).next(duLieu('b'));
danhSach.at(-1).complete();
assert.equal(await moi,true);
console.log('ĐẠT đổi tài khoản hủy yêu cầu cũ và bỏ quyền cũ');

const loi = rx.firstValueFrom(quyen.tai(true));
danhSach.at(-1).error(new Error('SQL tạm dừng'));
assert.equal(await loi,false);
assert.equal(quyen.loi(),true);
assert.equal(quyen.quanTri(),false);
assert.equal(quyen.sua(),false);
const sai = rx.firstValueFrom(quyen.tai(true));
danhSach.at(-1).next(duLieu('a'));
danhSach.at(-1).complete();
assert.equal(await sai,false);
console.log('ĐẠT lỗi nguồn hoặc sai tài khoản không giữ quyền');

quyen.doiPhien();
const truoc = soLan;
assert.equal(await rx.firstValueFrom(quyen.tai()),false);
assert.equal(soLan,truoc);
console.log('ĐẠT đăng xuất không gọi API quyền');

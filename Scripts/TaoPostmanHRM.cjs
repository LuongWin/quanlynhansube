// Chạy bằng node Scripts/TaoPostmanHRM.cjs. Không cần thư viện ngoài.
const fs=require('node:fs'), assert=require('node:assert/strict')
process.chdir(require('node:path').resolve(__dirname,'..'))
const read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,''))
const dir='TaiLieu-Doc/Postman/', ext='.postman_collection.json'
const old=['KiemTraBonService','LuongNghiPhepThongBao','PhanQuyen','TaiLenTep'].map(n=>read(dir+n+ext))
const info={name:'HRM • Microservices | API và kiểm thử',schema:old[0].info.schema,
 description:'Chạy riêng thư mục 05 để kiểm thử nhanh. Điền tenDangNhap và matKhau trong Variables bằng tài khoản thử. Các thư mục 01–04 dùng để chọn từng API. Chỉ bật choPhepGhi trên dữ liệu thử. Thư mục 06 dùng tài khoản nhân viên riêng. Không chia sẻ token hoặc mật khẩu.'}
const vars=Object.fromEntries(old.flatMap(c=>c.variable).reverse().map(x=>[x.key,x.value]))
Object.assign(vars,{tenDangNhap:'admin',matKhau:'',choPhepGhi:'false',matKhauMoi:'',nhanVienToken:'',})
const ref=(k,v='')=>{vars[k]??=v;return '{{'+k+'}}'}
const item=[],auth=old[0].auth,none={type:'noauth'}
function folder(list,name,description=''){
 let f=list.find(f=>f.name===name)
 if(!f)list.push(f={name,description,item:[]})
 return f.item
}
const event=(exec,listen='test')=>({listen,script:{type:'text/javascript',exec:exec.split('\n')}})
const guard=event("if (pm.variables.get('choPhepGhi') !== 'true') { console.warn('Chỉ bật choPhepGhi=true trên dữ liệu thử.'); pm.execution.skipRequest(); }",'prerequest')
const ok="pm.test('HTTP 2xx', () => pm.expect(pm.response.code).to.be.within(200,299));"
const login="pm.collectionVariables.set('accessToken',''); if(pm.response.code===200){const t=pm.response.json().accessToken; pm.test('Có JWT',()=>pm.expect(t).to.be.a('string').and.not.empty); if(t)pm.collectionVariables.set('accessToken',t);}"
const gw=ref('gatewayUrl')
const root=folder(item,'00. API Gateway')
for(const [url,name] of [['/health','Trạng thái Gateway'],['/health/live','Gateway đang hoạt động'],...['nhansu','nghiphep','duan','thongbao'].map((s,i)=>['/health/'+s,'Sẵn sàng • '+['Nhân sự','Nghỉ phép','Dự án','Thông báo'][i]])]){
 root.push({name,request:{method:'GET',url:gw+url,auth:none},event:[event("pm.test('HTTP 200',()=>pm.response.to.have.status(200));")]})
}
const groups={NhanVien:'Nhân viên',ChucVu:'Chức vụ',PhongBan:'Phòng ban',VaiTro:'Vai trò',XacThuc:'Xác thực',TaiKhoan:'Tài khoản',PhanQuyen:'Phân quyền',PhanQuyenDuAn:'Phân quyền dự án',FileUpload:'Ảnh nhân viên',HeThong:'Hệ thống',TepTin:'Tệp cá nhân',TepDonTu:'Tệp đính kèm đơn',TepDuAn:'Tệp dự án',TepCongViec:'Tệp công việc',TepThongBao:'Tệp thông báo',DonTu:'Đơn nghỉ phép',DuAn:'Dự án',GiaiDoan:'Giai đoạn',CongViec:'Công việc',GiaoViec:'Giao việc',PhanQuyenVaiTroDuAn:'Quyền theo vai trò dự án',ThongBao:'Thông báo',Chat:'Hội thoại và tin nhắn',HienDienChat:'Trạng thái trực tuyến',NhiemVuChat:'Nhiệm vụ từ tin nhắn',TepChat:'Tệp trò chuyện',TienIchChat:'Tiện ích trò chuyện'}
const names={
'chuc-vu':'Chức vụ','nhan-vien':'Nhân viên','phong-ban':'Phòng ban','tai-khoan':'Tài khoản','vai-tro':'Vai trò','don-tu':'Đơn nghỉ phép','du-an':'Dự án','cong-viec':'Công việc',giaoviec:'Giao việc','thong-bao':'Thông báo','tep-tin':'Tệp cá nhân','tep-dinh-kem':'Tệp đính kèm',
'dang-nhap':'Đăng nhập','dang-nhap-google':'Đăng nhập Google','lam-moi-token':'Làm mới token','dang-xuat':'Đăng xuất','quen-mat-khau':'Quên mật khẩu','dat-lai-mat-khau':'Đặt lại mật khẩu','doi-mat-khau':'Đổi mật khẩu','reset-mat-khau':'Đặt lại mật khẩu tài khoản','upload-anh-the':'Tải ảnh thẻ','upload-anh-dai-dien':'Tải ảnh đại diện',delete:'Ảnh đã tải','dong-bo-to-chuc':'Đồng bộ tổ chức','thong-tin-server':'Thông tin máy chủ','phan-tich-logic':'Phân tích logic','dong-bo-vai-tro':'Đồng bộ vai trò','danh-sach-tai-khoan':'Danh sách tài khoản','danh-sach':'Danh sách','danh-sach-de-nhan-tin':'Danh bạ nhắn tin','ho-so-cua-toi':'Hồ sơ của tôi','ho-so':'Hồ sơ','anh-the':'Ảnh thẻ','anh-dai-dien':'Ảnh đại diện','tao-moi':'Tạo mới','quan-ly':'Quản lý','xuat-excel':'Xuất Excel','mau-nhap-excel':'Mẫu Excel','nhap-excel':'Nhập Excel','danh-ba':'Danh bạ','dong-bo-quyen':'Đồng bộ quyền','tra-cuu':'Tra cứu','tim-kiem':'Tìm kiếm','nguoi-nop':'Người nộp','nguoi-nhan':'Người nhận','cua-toi':'Của tôi','danh-muc':'Danh mục','ung-vien-truong-phong':'Ứng viên trưởng phòng','cho-duyet':'Chờ duyệt',duyet:'Duyệt đơn',huy:'Hủy đơn','lich-su':'Lịch sử','tien-trinh-thong-bao':'Tiến trình thông báo','thu-lai':'Thử gửi lại thông báo',quyen:'Quyền đính kèm','giao-viec':'Giao việc','chuyen-giai-doan':'Chuyển giai đoạn','ca-nhan':'Công việc cá nhân','tu-hoan-tat':'Tự hoàn tất','trang-thai':'Trạng thái','duyet-dong':'Duyệt và đóng','thanh-vien':'Thành viên','nhan-vien-co-the-them':'Nhân viên có thể thêm','giai-doan':'Giai đoạn','tam-dung':'Tạm dừng',dong:'Đóng','mo-lai':'Mở lại','tao-giao-viec':'Tạo giao việc','danh-sach-cua-toi':'Việc của tôi','danh-sach-du-an':'Việc theo dự án','chi-tiet':'Chi tiết','cap-nhat-trang-thai':'Cập nhật trạng thái','duyet-va-dong-task':'Duyệt và đóng việc','phan-quyen-vai-tro':'Phân quyền vai trò','dong-bo':'Đồng bộ','gui-tin':'Gửi thông báo','lich-su-gui':'Lịch sử gửi','so-luong-chua-doc':'Số chưa đọc','da-doc':'Đánh dấu đã đọc','da-doc-tat-ca':'Đánh dấu đã đọc tất cả',
'cuoc-tro-chuyen':'Hội thoại','phan-trang':'Phân trang','truc-tiep':'Chat trực tiếp',nhom:'Tạo nhóm','roi-nhom':'Rời nhóm','luu-tru':'Lưu trữ','chi-quan-tri-nhan-tin':'Chỉ quản trị được nhắn','tin-nhan':'Tin nhắn','danh-dau-da-doc':'Đánh dấu đã đọc','hien-dien':'Trạng thái hiện diện','nhiem-vu':'Nhiệm vụ',upload:'Tải tệp lên',tep:'Tệp trò chuyện','ngu-canh':'Ngữ cảnh tin nhắn','bieu-cam':'Biểu cảm',ghim:'Ghim tin','tin-ghim':'Tin đã ghim','tuy-chon':'Tùy chọn','chuyen-tiep':'Chuyển tiếp',nhan:'Nhãn','mau-tin':'Mẫu tin','nhac-hen':'Nhắc hẹn','binh-chon':'Bình chọn','bo-phieu':'Bỏ phiếu','lua-chon':'Lựa chọn'}
const example={tenDangNhap:'hrm_{{$randomInt}}',email:'demo{{$randomInt}}@example.invalid',hoTen:'Nguyễn Minh An',ngaySinh:'1998-05-16',ngayVaoLam:'2025-01-02',tenPhongBan:'Phòng thử nghiệm',maPhongBan:'TN01',maChucVu:'CVTN',tenChucVu:'Chuyên viên thử nghiệm',tenDuAn:'Dự án thử nghiệm',tenGiaiDoan:'Khởi động',tieuDe:'Lịch họp nhóm',noiDung:'Họp nhóm lúc 9 giờ',moTa:'Dữ liệu kiểm thử',lyDo:'Nghỉ phép năm',tuNgay:'2027-04-10',denNgay:'2027-04-11',ngayBatDau:'2027-03-01',ngayHanChot:'2027-03-15',ngayKetThucDuKien:'2027-03-31',tenNhom:'Nhóm thử nghiệm',ten:'Mẫu thử',luaChon:['Sáng','Chiều'],soDienThoai:'0901234567',matKhau:'{{matKhauMoi}}',matKhauCu:'{{matKhau}}',matKhauMoi:'{{matKhauMoi}}',xacNhanMatKhau:'{{matKhauMoi}}',idToken:ref('googleIdToken'),otp:ref('otp'),soLuong:10,trang:1}
function sample(j,x,k){
 if(k==='gioiTinh'&&x.type==='string')return 'Nam'
 if(k==='tepIds')return []
 if(k==='cuocTroChuyenId')return ref('hoiThoaiId')
 if(k in example)return example[k]
 if(x.$ref)return sample(j,j.components.schemas[x.$ref.split('/').pop()],k)
 if(x.allOf)return sample(j,x.allOf[0],k)
 if(x.enum)return x.enum[0]
 if(x.properties)return Object.fromEntries(Object.entries(x.properties).map(([n,v])=>[n,sample(j,v,n)]))
 if(x.type==='array')return [sample(j,x.items,k.replace(/Ids$/,'Id'))]
 if(x.format==='uuid')return x.nullable?null:ref(k)
 if(x.format?.startsWith('date'))return x.nullable?null:'2027-04-10T09:00:00Z'
 if(x.type==='boolean')return false
 if(x.type==='string')return x.nullable?null:'Mẫu thử'
 return x.nullable?null:1
}

const ids={'cap-nhat-trang-thai':'congViecId','duyet-va-dong-task':'congViecId','chuc-vu':'chucVuId','nhan-vien':'nhanVienId','phong-ban':'phongBanId','tai-khoan':'taiKhoanId','vai-tro':'vaiTroId','don-tu':'donTuId','du-an':'duAnId','giai-doan':'giaiDoanId','cong-viec':'congViecId',giaoviec:'congViecId','thong-bao':'thongBaoId','tep-tin':'tepId','cuoc-tro-chuyen':'hoiThoaiId','tin-nhan':'tinNhanId',nhan:'nhanId','mau-tin':'mauTinId','nhac-hen':'nhacHenId','binh-chon':'binhChonId'}
const routes=Object.values(read('src/DichVu/Gateway.Api/appsettings.json').ReverseProxy.Routes)
const services=['nhansu','nghiphep','duan','thongbao']
for(const [i,s] of services.entries()){
 const label=['Nhân sự','Nghỉ phép','Dự án','Thông báo'][i],prefix=['nhan-su','nghi-phep','du-an','thong-bao'][i]
 const list=folder(item,'0'+(i+1)+'. '+label,'Gọi qua Gateway. Điền ID thật trong Variables và chỉnh Body trước khi gửi. Các thao tác ghi yêu cầu choPhepGhi=true.')
 const j=read('TaiLieu-Doc/OpenAPI/'+s+'.json')
 let total=0,internal=0
 for(const [p,methods] of Object.entries(j.paths))for(const [m,a] of Object.entries(methods)){
  total++
  const tag=a.tags[0],health=p.startsWith('/health'),privateApi=p.startsWith('/noi-bo/'),direct=privateApi||(health&&p!='/health/ready')
  if(direct)internal++
  let path=tag==='TepTin'?'/api/'+prefix+p.slice(4):health&&!direct?'/health/'+s:p
  if(!direct)assert(routes.some(r=>r.ClusterId.toLowerCase()===s && (path===r.Match.Path||path.startsWith(r.Match.Path.split('{')[0])||path===r.Match.Path.split('/{')[0])),path)
  const parts=p.split('/'),last=parts.filter(x=>x&&!x.startsWith('{')).pop()
  const group=direct?'Nội bộ • Kết nối trực tiếp':health?'Sức khỏe dịch vụ':groups[tag]
  assert(group,tag)
  let dest=folder(list,group,direct?'Chỉ dùng trong môi trường nội bộ được phép. Docker mặc định không công khai cổng này.':'')
  if(privateApi)dest=folder(dest,({chat:'Chat','du-an':'Dự án','nghi-phep':'Nghỉ phép','thong-bao':'Thông báo'})[parts[2]])
  const method=m.toUpperCase(),header=[],params=a.parameters||[]
  const base=direct?ref(s+'Url'):gw
  const endpoint=path.replace(/\{(\w+)\}/g,(_,k)=>ref(k==='id'?ids[parts[parts.indexOf('{id}')-1]]:k==='target'?'taiKhoanDichId':k))
  const query=params.filter(q=>q.in==='query').map(q=>({key:q.name,value:String(q.schema.default??({trang:1,page:1,soLuong:10,pageSize:10,take:10,skip:0,boQua:0,q:'An'}[q.name]??'')),disabled:!q.required,description:q.schema.format||q.schema.type||''}))
  const request={method,header,url:{raw:base+endpoint,host:[base],path:endpoint.slice(1).split('/'),query},description:label+' • '+method+' '+p+'\n'+(direct?'Không qua Gateway. Cấu hình '+s+'Url cho môi trường nội bộ.':'Qua Gateway. Các bộ lọc tùy chọn nằm ở Params.')+(a.summary?'\n'+a.summary:'')}
  let tests=ok
  const anonymous=health||/^\/api\/xac-thuc\/(dang-nhap(-google)?|lam-moi-token|quen-mat-khau|dat-lai-mat-khau)$/.test(p)
  if(anonymous)request.auth=none
  if(privateApi)header.push({key:'X-Khoa-Dich-Vu',value:ref(parts[2]==='du-an'?'khoaDuAn':parts[2]==='nghi-phep'?'khoaNghiPhep':'khoaThongBao')})
  if(/phan-quyen/.test(p)&&p.endsWith('}')&&['put','get'].includes(m)){
   let etag='etag'+tag
   if(m==='put')header.push({key:'If-Match',value:ref(etag)})
   else tests+="\nif(pm.response.code===200)pm.collectionVariables.set('"+etag+"', pm.response.headers.get('ETag')||'');"
  }
  if(tag==='DonTu'&&m==='put')header.push({key:'If-Match',value:ref('phienBanDon'),disabled:true})
  if(p==='/api/don-tu/tao-moi'||(p==='/api/chat/tin-nhan'&&m==='post'))header.push({key:'Idempotency-Key',value:'{{$guid}}'})
  for(const q of params.filter(x=>x.in==='header'))if(!header.some(x=>x.key===q.name))header.push({key:q.name,value:ref(q.name)})
  const content=a.requestBody?.content
  if(content?.['application/json']){
   let body=sample(j,content['application/json'].schema,'danhSachId')
   if(p.endsWith('/dang-nhap'))body={tenDangNhap:'{{tenDangNhap}}',matKhau:'{{matKhau}}',ghiNhoDangNhap:false}
   if(p.endsWith('/reset-mat-khau'))body='{{matKhauMoi}}'
   if(p.endsWith('/duyet'))body.trangThai=1
   request.body={mode:'raw',raw:JSON.stringify(body,null,2),options:{raw:{language:'json'}}}
   header.push({key:'Content-Type',value:'application/json'})
  }else if(content){
   request.body={mode:'formdata',formdata:Object.entries(content['multipart/form-data'].schema.properties).map(([key,v])=>v.format==='binary'?{key,type:'file',src:''}:{key,type:'text',value:ref('hoiThoaiId')})}
   request.description+='\nChọn tệp trên máy ở Body → form-data.'
  }
  const token=/\/(dang-nhap(-google)?|lam-moi-token)$/.test(p)
  if(token)tests+='\n'+login
  if(p.endsWith('/dang-xuat'))tests+="\nif(pm.response.code===200)pm.collectionVariables.set('accessToken','');"
  let name=health?({'/health':'Kiểm tra sức khỏe','/health/live':'Đang hoạt động','/health/ready':'Sẵn sàng qua Gateway'})[p]:names[last]
  assert(name,p)
  if(!health){
   const suffix=p.endsWith('}')&&m==='get'?' • Chi tiết':''
   name=({get:'Xem',put:'Cập nhật',patch:'Sửa',delete:'Xóa',post:'Tạo'}[m])+' • '+name+suffix
   if(m==='post'&&!['chuc-vu','phong-ban','du-an','giai-doan','thanh-vien','ca-nhan','tep-tin','tep-dinh-kem','tin-nhan','nhan','mau-tin','nhac-hen','binh-chon','lua-chon','nhiem-vu'].includes(last))name=names[last]
   if(tag==='TepCongViec')name+=(parts[2]==='giaoviec'?' • Giao việc':' • Công việc')
   if(p==='/api/chat/cuoc-tro-chuyen/{id}/nhan')name='Gắn nhãn hội thoại'
   if(p==='/api/phong-ban/{id}/nhan-vien')name='Nhân viên trong phòng'
  }
  const entry={name,request,event:[event(tests)]}
  if(m!=='get'&&!token)entry.event.unshift(guard)
  dest.push(entry)
 }
 list.sort((a,b)=>{const rank=x=>x.name==='Xác thực'?-1:x.name.startsWith('Nội bộ')?1:0;return rank(a)-rank(b)})
 console.log(label,total,'qua Gateway',total-internal,'trực tiếp',internal)
}

const titles=['05. Kiểm thử nhanh • Thành công và lỗi nghiệp vụ','06. Liên service • Nghỉ phép và Thông báo','07. Kiểm thử phân quyền','08. Kiểm thử tải tệp']
const notes=['Chạy riêng 19 request theo thứ tự với tài khoản admin thử nghiệm. Có kiểm tra 401, 400 và 409.','Điền tenNhanVien và matKhauNhanVien của nhân viên có người duyệt. Bật choPhepGhi. Xóa maYeuCau khi bắt đầu kịch bản mới.','Đăng nhập quản trị ở 01 trước. Bước lưu ma trận cần choPhepGhi và tài khoản có quyền.','Chọn file trước khi chạy. Điền các ID và bật choPhepGhi trên dữ liệu thử. Có thao tác xóa tệp.']
const labels=[
'Gateway|Nhân sự|Nghỉ phép|Dự án|Thông báo|Đăng nhập quản trị|Hồ sơ của tôi|Danh sách phòng ban|Danh sách vai trò|Danh sách dự án|Công việc của tôi|Đơn từ của tôi|Hộp thư của tôi|401 • Chưa đăng nhập|400 • Ngày kết thúc trước ngày bắt đầu|400 • Loại đơn không hợp lệ|400 • Thiếu nội dung thông báo|409 • Trùng tên đăng nhập|Đăng nhập lại',
'Đăng nhập nhân viên|Nộp đơn và lưu ID|Tra cứu PENDING hoặc COMPLETED|Thử lại cùng mã sự kiện|Nộp lại không tạo đơn trùng|401 • Chưa đăng nhập',
'Quyền và phạm vi hiện tại|Danh mục vai trò và thao tác|Đọc ma trận và ETag|Lưu ma trận vừa đọc|Danh mục phòng ban|Ứng viên trưởng phòng|Danh sách quản trị',
'Đăng nhập|Tải lên tệp cá nhân|Danh sách tệp cá nhân|Tải xuống tệp cá nhân|Xóa tệp cá nhân|Tải lên tệp công việc|Danh sách tệp công việc|Tải ảnh đại diện|Đơn nghỉ phép • Quyền|Đơn nghỉ phép • Danh sách|Đơn nghỉ phép • Tải lên|Đơn nghỉ phép • Tải xuống|Đơn nghỉ phép • Xóa|Thông báo • Quyền|Thông báo • Danh sách|Thông báo • Tải lên|Thông báo • Tải xuống|Thông báo • Xóa']
for(const [i,c] of old.entries()){
 const dest=folder(item,titles[i],notes[i])
 assert.equal(c.item.length,labels[i].split('|').length)
 for(let [n,r] of c.item.entries()){
  r.name=String(n+1).padStart(2,'0')+'. '+labels[i].split('|')[n]
  if(i===0&&[5,18].includes(n)){
   r.request.body.raw=JSON.stringify({tenDangNhap:'{{tenDangNhap}}',matKhau:'{{matKhau}}'},null,2)
   r.event[0].script.exec=[r.event[0].script.exec[0],login]
  }
  if(i===0&&n===17){
   const b=JSON.parse(r.request.body.raw)
   b.tenDangNhap='{{tenDangNhap}}';b.matKhau='Thu!{{$randomInt}}Aa2027'
   r.request.body.raw=JSON.stringify(b,null,2)
   r.event.unshift(event("if(!pm.collectionVariables.get('accessToken'))pm.execution.skipRequest();",'prerequest'))
  }
  if(i===1){
   r=JSON.parse(JSON.stringify(r).replaceAll('accessToken','nhanVienToken').replaceAll('json().nhanVienToken','json().accessToken'))
   if(!r.request.auth)r.request.auth={type:'bearer',bearer:[{key:'token',value:'{{nhanVienToken}}',type:'string'}]}
  }
  if(i>0&&r.request.method!=='GET'&&!r.request.url.endsWith('/dang-nhap')){
   const pre=r.event.find(x=>x.listen==='prerequest')
   if(pre)pre.script.exec.unshift(...guard.script.exec)
   else r.event.unshift(guard)
  }
  dest.push(r)
 }
}

const data={info,auth,variable:Object.entries({gatewayUrl:'',tenDangNhap:'',matKhau:'',choPhepGhi:'',...vars}).map(([key,value])=>({key,value,type:'string'})),item}
assert(!Object.hasOwn(vars,'undefined'))
const json=JSON.stringify(data,null,2)
for(const [,key] of json.matchAll(/\{\{([\w-]+)\}\}/g))assert(Object.hasOwn(vars,key),key)
function check(list){
 const seen=new Set()
 for(const r of list){
  assert(!seen.has(r.name),r.name)
  seen.add(r.name)
  if(r.item)check(r.item)
  else for(const e of r.event)new Function('pm',e.script.exec.join('\n'))
 }
}
check(item)
fs.writeFileSync(dir+'HRM-Microservices'+ext,json+'\n')


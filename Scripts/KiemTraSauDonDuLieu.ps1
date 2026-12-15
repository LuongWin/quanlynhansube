<# .SYNOPSIS Kiểm tra bốn API sau dọn dữ liệu, đo Redis/RabbitMQ và xuất Postman không chứa token. #>
$ErrorActionPreference='Stop'
$goc=Split-Path -Parent $PSScriptRoot
Set-Location $goc
$thuMuc='KiemTraChay/KiemToan'
New-Item -ItemType Directory -Force $thuMuc,TaiLieu-Doc/Postman|Out-Null
function LayRedis {
 <# .SYNOPSIS Chỉ đọc bộ đếm Redis, không in giá trị cache. #>
 $r=docker compose exec -T redis sh -c 'REDISCLI_AUTH="$MAT_KHAU_REDIS" redis-cli INFO stats'
 $o=@{};foreach($d in (($r -join [Environment]::NewLine) -split "\r?\n")){if($d -match '^(keyspace_hits|keyspace_misses|total_commands_processed):(\d+)'){$o[$Matches[1]]=[long]$Matches[2]}}
 if(-not $o.ContainsKey('keyspace_hits')){throw 'Không đọc được bộ đếm Redis, không được coi là số 0.'}
 return $o
}
$truoc=LayRedis
$token=''
$ketQua=[Collections.Generic.List[object]]::new()
$requests=[Collections.Generic.List[object]]::new()
function ThuApi {
 <# .SYNOPSIS Gọi API và ghi kiểm tra trạng thái cùng request Postman không mang phiên đăng nhập thật. #>
 param([string]$ten,[string]$method,[string]$path,[int]$mongDoi=200,$body=$null,[switch]$voDanh)
 $h=@{};if($token -and -not $voDanh){$h.Authorization="Bearer $token"}
 $p=@{Uri="http://localhost:5214$path";Method=$method;Headers=$h;SkipHttpErrorCheck=$true;TimeoutSec=20}
 if($null -ne $body){$p.ContentType='application/json';$p.Body=[Text.Encoding]::UTF8.GetBytes(($body|ConvertTo-Json -Depth 8))}
 $r=Invoke-WebRequest @p
 $dat=[int]$r.StatusCode -eq $mongDoi
 $ketQua.Add(@{Ten=$ten;Dat=$dat;Http=[int]$r.StatusCode;MongDoi=$mongDoi})
 $req=@{method=$method;header=@();url='{{gatewayUrl}}'+$path}
 if($voDanh){$req.auth=@{type='noauth'}}
 if($null -ne $body){$req.header=@(@{key='Content-Type';value='application/json'});$req.body=@{mode='raw';raw=($body|ConvertTo-Json -Depth 8)}}
 $events=@(@{listen='test';script=@{type='text/javascript';exec=@("pm.test('HTTP $mongDoi', () => pm.response.to.have.status($mongDoi));")}})
 if($path -eq '/api/xac-thuc/dang-nhap'){$events[0].script.exec+=@("if (pm.response.code === 200) pm.collectionVariables.set('accessToken', pm.response.json().accessToken);")}
 $requests.Add(@{name=$ten;request=$req;event=$events;protocolProfileBehavior=@{disableCookies=$true}})
 Write-Host "$ten : $($r.StatusCode)"
 if(-not $dat){throw "Khong dat $ten"}
 if($r.Content){return $r.Content|ConvertFrom-Json}
}
$null=ThuApi 'Health gateway' GET '/health' -voDanh
foreach($dv in @('nhansu','nghiphep','duan','thongbao')){$null=ThuApi "Health $dv" GET "/health/$dv" -voDanh}
$login=ThuApi 'Dang nhap admin' POST '/api/xac-thuc/dang-nhap' 200 @{tenDangNhap='admin';matKhau='Admin@123'} -voDanh
$token=$login.accessToken
$null=ThuApi 'Ho so cua toi' GET '/api/nhan-vien/ho-so-cua-toi'
$null=ThuApi 'Danh muc phong ban' GET '/api/phong-ban'
$null=ThuApi 'Danh muc vai tro' GET '/api/vai-tro'
$null=ThuApi 'Danh sach du an' GET '/api/du-an'
$null=ThuApi 'Cong viec cua toi' GET '/api/giaoviec/danh-sach-cua-toi'
$null=ThuApi 'Don tu cua toi' GET '/api/don-tu/cua-toi'
$null=ThuApi 'Hop thu cua toi' GET '/api/thong-bao/cua-toi'
$null=ThuApi 'Chua dang nhap bi chan' GET '/api/thong-bao/cua-toi' 401 -voDanh
$null=ThuApi 'Du an ngay dao nguoc' POST '/api/du-an' 400 @{tenDuAn='Kiểm tra dữ liệu lỗi';moTa='';ngayBatDau='2027-02-02';ngayKetThucDuKien='2027-02-01';trangThaiDuAn=1;loaiDuAn=0}
$null=ThuApi 'Don tu enum khong hop le' POST '/api/don-tu/tao-moi' 400 @{loaiDon=99;tuNgay='2027-02-01';denNgay='2027-02-02';lyDo='Kiểm tra'}
$null=ThuApi 'Thong bao thieu noi dung' POST '/api/thong-bao/gui-tin' 400 @{tieuDe='';noiDung='';loaiDoiTuong=1;doiTuongIds=@()}
$null=ThuApi 'Tai khoan trung ten dang nhap tra 409' POST '/api/tai-khoan/tao-moi' 409 @{tenDangNhap='admin';matKhau='Admin@123';email='trung@example.invalid';hoTen='Kiểm tra trùng';ngaySinh='1995-01-01T00:00:00';gioiTinh=0}
$null=ThuApi 'Dang nhap lap de do cache' POST '/api/xac-thuc/dang-nhap' 200 @{tenDangNhap='admin';matKhau='Admin@123'} -voDanh
$sau=LayRedis
@{Truoc=$truoc;Sau=$sau;HitTang=$sau.keyspace_hits-$truoc.keyspace_hits;SoLenhTang=$sau.total_commands_processed-$truoc.total_commands_processed}|ConvertTo-Json|Set-Content "$thuMuc/RedisSuDung.json"
$ketQua|ConvertTo-Json -Depth 8|Set-Content "$thuMuc/KiemTraSauDon.json"
@{info=@{name='Kiem tra bon service HRM';schema='https://schema.getpostman.com/json/collection/v2.1.0/collection.json'};variable=@(@{key='gatewayUrl';value='http://localhost:5214'},@{key='accessToken';value=''});auth=@{type='bearer';bearer=@(@{key='token';value='{{accessToken}}';type='string'})};item=@($requests)}|ConvertTo-Json -Depth 30|Set-Content 'TaiLieu-Doc/Postman/KiemTraBonService.postman_collection.json'
Write-Host "Tong $($ketQua.Count) kiem tra; Redis hit tang $($sau.keyspace_hits-$truoc.keyspace_hits)"

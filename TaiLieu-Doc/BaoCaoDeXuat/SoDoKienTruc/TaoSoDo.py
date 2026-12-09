"""Tạo bộ sơ đồ kiến trúc đề xuất dưới dạng PNG, SVG và draw.io có thể chỉnh sửa."""
from pathlib import Path
from math import atan2, cos, sin, pi
import html
import json
import xml.etree.ElementTree as XML
from PIL import Image, ImageDraw, ImageFont

THU_MUC = Path(__file__).resolve().parent
MAU = {
    "chu": "#162C43", "phu": "#4D6277", "vien": "#9CB1C4", "duong": "#31648D",
    "dichVu": "#EAF2FC", "duLieu": "#EDF6EF", "haTang": "#ECF6F8",
    "suKien": "#7957A4", "hangDoi": "#F2ECF9", "loi": "#AA4141",
    "nenLoi": "#FCF0EE", "canhBao": "#FFF5DC", "trang": "#FFFFFF",
}
PHONG_THUONG = "C:/Windows/Fonts/arial.ttf"
PHONG_DAM = "C:/Windows/Fonts/arialbd.ttf"


def LayPhong(coChu, dam=False):
    """Lấy phông có đủ dấu tiếng Việt theo cỡ chữ."""
    return ImageFont.truetype(PHONG_DAM if dam else PHONG_THUONG, coChu)


class SoDo:
    """Lưu các thành phần để xuất đồng thời ba định dạng sơ đồ."""
    def __init__(self, ten, rong, cao, tieuDe, moTa):
        """Khởi tạo trang vẽ với tiêu đề và mô tả ngắn."""
        self.ten, self.rong, self.cao = ten, rong, cao
        self.cacPhanTu, self.canKiemTra, self.soThuTu = [], [], 1
        self.anh = Image.new("RGB", (rong, cao), MAU["trang"])
        self.ve = ImageDraw.Draw(self.anh)
        self.svg = XML.Element("svg", {"xmlns": "http://www.w3.org/2000/svg", "width": str(rong), "height": str(cao), "viewBox": f"0 0 {rong} {cao}"})
        XML.SubElement(self.svg, "rect", {"width": "100%", "height": "100%", "fill": MAU["trang"]})
        XML.SubElement(self.svg, "title").text = tieuDe
        XML.SubElement(self.svg, "desc").text = moTa
        self.moHinh = XML.Element("mxGraphModel", {"dx": "0", "dy": "0", "grid": "1", "gridSize": "10", "guides": "1", "tooltips": "1", "connect": "1", "arrows": "1", "fold": "1", "page": "1", "pageScale": "1", "pageWidth": str(rong), "pageHeight": str(cao), "math": "0", "shadow": "0"})
        self.goc = XML.SubElement(self.moHinh, "root")
        XML.SubElement(self.goc, "mxCell", {"id": "0"})
        XML.SubElement(self.goc, "mxCell", {"id": "1", "parent": "0"})
        self.VanBan(70, 42, tieuDe, 42, True)
        self.VanBan(70, 104, moTa, 26, mau=MAU["phu"])

    def Ma(self):
        """Sinh định danh duy nhất cho thành phần draw.io."""
        self.soThuTu += 1
        return f"p{self.soThuTu}"

    def ChiaDong(self, noiDung, rongToiDa, coChu=26, dam=False):
        """Ngắt dòng theo độ rộng thực tế của phông chữ."""
        phong = LayPhong(coChu, dam)
        ketQua = []
        for doan in noiDung.split("\n"):
            dong = ""
            for tu in doan.split(" "):
                thu = (dong + " " + tu).strip()
                if dong and phong.getlength(thu) > rongToiDa:
                    ketQua.append(dong)
                    dong = tu
                else:
                    dong = thu
            ketQua.append(dong)
        return ketQua

    def ODrawIo(self, x, y, rong, cao, noiDung, kieu):
        """Thêm một ô có hình học và nội dung chỉnh sửa được."""
        ma = self.Ma()
        o = XML.SubElement(self.goc, "mxCell", {"id": ma, "value": noiDung, "style": kieu, "vertex": "1", "parent": "1"})
        XML.SubElement(o, "mxGeometry", {"x": str(x), "y": str(y), "width": str(rong), "height": str(cao), "as": "geometry"})
        return ma

    def VanBan(self, x, y, noiDung, coChu=26, dam=False, mau=None, can="trai", nen=False, drawio=True):
        """Vẽ văn bản nhiều dòng đồng nhất trên ảnh, SVG và draw.io."""
        mau = mau or MAU["chu"]
        dong = noiDung.split("\n")
        phong = LayPhong(coChu, dam)
        rong = max(phong.getlength(d) for d in dong)
        buoc = round(coChu * 1.3)
        cao = len(dong) * buoc
        trai = x - rong / 2 if can == "giua" else x
        self.canKiemTra.append((trai, y, rong, cao, noiDung[:80]))
        if nen:
            self.ve.rectangle((trai-9, y-3, trai+rong+9, y+cao+3), fill=MAU["trang"])
            XML.SubElement(self.svg, "rect", {"x": str(trai-9), "y": str(y-3), "width": str(rong+18), "height": str(cao+6), "fill": MAU["trang"]})
        vanBan = XML.SubElement(self.svg, "text", {"x": str(x), "y": str(y + coChu), "font-family": "Arial, sans-serif", "font-size": str(coChu), "font-weight": "700" if dam else "400", "fill": mau, "text-anchor": "middle" if can == "giua" else "start"})
        for i, chu in enumerate(dong):
            toaDoX = x - phong.getlength(chu)/2 if can == "giua" else x
            self.ve.text((toaDoX, y+i*buoc), chu, font=phong, fill=mau, stroke_width=0)
            XML.SubElement(vanBan, "tspan", {"x": str(x), "dy": "0" if i == 0 else str(buoc)}).text = chu
        if drawio:
            noiDungHtml = "<br>".join(html.escape(d) for d in dong)
            self.ODrawIo(trai-3, y-2, rong+6, cao+4, noiDungHtml,
                f"text;html=1;strokeColor=none;fillColor={'#FFFFFF' if nen else 'none'};align={'center' if can=='giua' else 'left'};verticalAlign=top;whiteSpace=wrap;rounded=0;fontFamily=Arial;fontSize={coChu};fontStyle={1 if dam else 0};fontColor={mau};spacing=0;")
        return cao

    def Hop(self, x, y, rong, cao, tieuDe, noiDung="", nen=None, vien=None, coTieuDe=30, coChu=26):
        """Vẽ một nút quy trình hoặc thành phần kiến trúc."""
        nen, vien = nen or MAU["dichVu"], vien or MAU["vien"]
        self.ve.rounded_rectangle((x,y,x+rong,y+cao), radius=13, fill=nen, outline=vien, width=2)
        XML.SubElement(self.svg, "rect", {"x": str(x), "y": str(y), "width": str(rong), "height": str(cao), "rx": "13", "fill": nen, "stroke": vien, "stroke-width": "2"})
        cacTieuDe = self.ChiaDong(tieuDe, rong-36, coTieuDe, True)
        cacDong = self.ChiaDong(noiDung, rong-36, coChu) if noiDung else []
        caoChu = len(cacTieuDe)*round(coTieuDe*1.3) + (12 if cacDong else 0) + len(cacDong)*round(coChu*1.3)
        if caoChu > cao-12:
            raise ValueError(f"Nội dung tràn nút {tieuDe}: {caoChu} / {cao}")
        batDau = y+(cao-caoChu)/2
        self.VanBan(x+rong/2, batDau, "\n".join(cacTieuDe), coTieuDe, True, can="giua", drawio=False)
        if cacDong:
            self.VanBan(x+rong/2, batDau+len(cacTieuDe)*round(coTieuDe*1.3)+12, "\n".join(cacDong), coChu, can="giua", drawio=False)
        giaTri = f'<b style="font-size:{coTieuDe}px">' + "<br>".join(html.escape(d) for d in cacTieuDe) + "</b>"
        if cacDong:
            giaTri += f'<br><br><span style="font-size:{coChu}px">' + "<br>".join(html.escape(d) for d in cacDong) + "</span>"
        self.canKiemTra.append((x,y,rong,cao,tieuDe))
        return self.ODrawIo(x,y,rong,cao,giaTri,f"rounded=1;whiteSpace=wrap;html=1;arcSize=8;fillColor={nen};strokeColor={vien};strokeWidth=2;fontColor={MAU['chu']};fontFamily=Arial;fontSize={coChu};align=center;verticalAlign=middle;spacing=12;")

    def Duong(self, cacDiem, mau=None, netDut=False, muiTen=True, nhan="", xNhan=None, yNhan=None, coChu=25, rongNhan=None):
        """Vẽ đường nối có các điểm rẽ được định vị rõ ràng."""
        mau = mau or MAU["duong"]
        doDaiNet, khoang = 12, 8
        for (x1,y1),(x2,y2) in zip(cacDiem,cacDiem[1:]):
            if netDut:
                chieuDai=((x2-x1)**2+(y2-y1)**2)**0.5
                if chieuDai:
                    buoc=0
                    while buoc<chieuDai:
                        cuoi=min(buoc+doDaiNet,chieuDai)
                        self.ve.line((x1+(x2-x1)*buoc/chieuDai,y1+(y2-y1)*buoc/chieuDai,x1+(x2-x1)*cuoi/chieuDai,y1+(y2-y1)*cuoi/chieuDai),fill=mau,width=3)
                        buoc+=doDaiNet+khoang
            else:
                self.ve.line((x1,y1,x2,y2),fill=mau,width=3)
        thuocTinh={"points":" ".join(f"{x},{y}" for x,y in cacDiem),"fill":"none","stroke":mau,"stroke-width":"3","stroke-linejoin":"round"}
        if netDut: thuocTinh["stroke-dasharray"]="12 8"
        XML.SubElement(self.svg,"polyline",thuocTinh)
        if muiTen:
            x,y=cacDiem[-1]; truocX,truocY=cacDiem[-2]
            goc=atan2(y-truocY,x-truocX)
            dinh=[(x,y),(x-17*cos(goc-pi/7),y-17*sin(goc-pi/7)),(x-17*cos(goc+pi/7),y-17*sin(goc+pi/7))]
            self.ve.polygon(dinh,fill=mau)
            XML.SubElement(self.svg,"polygon",{"points":" ".join(f"{a},{b}" for a,b in dinh),"fill":mau})
        o=XML.SubElement(self.goc,"mxCell",{"id":self.Ma(),"style":f"edgeStyle=none;html=1;rounded=0;strokeColor={mau};strokeWidth=3;endArrow={'block' if muiTen else 'none'};endFill=1;dashed={1 if netDut else 0};","edge":"1","parent":"1"})
        hinhHoc=XML.SubElement(o,"mxGeometry",{"relative":"1","as":"geometry"})
        XML.SubElement(hinhHoc,"mxPoint",{"x":str(cacDiem[0][0]),"y":str(cacDiem[0][1]),"as":"sourcePoint"})
        XML.SubElement(hinhHoc,"mxPoint",{"x":str(cacDiem[-1][0]),"y":str(cacDiem[-1][1]),"as":"targetPoint"})
        if len(cacDiem)>2:
            diem=XML.SubElement(hinhHoc,"Array",{"as":"points"})
            for x,y in cacDiem[1:-1]: XML.SubElement(diem,"mxPoint",{"x":str(x),"y":str(y)})
        if nhan:
            rongNhan = rongNhan or max(250,abs(cacDiem[-1][0]-cacDiem[0][0])-45)
            noiDung="\n".join(self.ChiaDong(nhan,rongNhan,coChu))
            cao=len(noiDung.split("\n"))*round(coChu*1.3)
            self.VanBan(xNhan if xNhan is not None else (cacDiem[0][0]+cacDiem[-1][0])/2,
                yNhan if yNhan is not None else cacDiem[0][1]-cao-15,noiDung,coChu,mau=MAU["chu"],can="giua",nen=True)

    def Khung(self,x,y,rong,cao,nhan,nen=None):
        """Vẽ vùng nhóm và ghi nhãn nhánh xử lý."""
        self.ve.rectangle((x,y,x+rong,y+cao),fill=nen,outline=MAU["vien"],width=2)
        XML.SubElement(self.svg,"rect",{"x":str(x),"y":str(y),"width":str(rong),"height":str(cao),"fill":nen or "none","stroke":MAU["vien"],"stroke-width":"2"})
        self.ODrawIo(x,y,rong,cao,"",f"rounded=0;html=1;fillColor={nen or 'none'};strokeColor={MAU['vien']};strokeWidth=2;")
        self.VanBan(x+18,y+10,nhan,25,True,nen=True)

    def CotTrinhTu(self,cacCot,batDau=165,ketThuc=None):
        """Tạo tiêu đề các tác nhân và đường thời gian dọc."""
        for x,tieuDe,noiDung,rong in cacCot:
            self.Duong([(x,batDau+110),(x,ketThuc or self.cao-270)],mau="#BECAD5",netDut=True,muiTen=False)
            self.Hop(x-rong/2,batDau,rong,110,tieuDe,noiDung,coTieuDe=27,coChu=23)

    def Xuat(self):
        """Kiểm tra giới hạn rồi xuất ảnh và nguồn véc tơ."""
        for x,y,rong,cao,nhan in self.canKiemTra:
            if min(x,y)<0 or x+rong>self.rong or y+cao>self.cao:
                raise ValueError(f"Vượt trang: {self.ten}: {nhan}: {(x,y,rong,cao)}")
        self.anh.save(THU_MUC/f"{self.ten}.png",optimize=True)
        XML.indent(self.svg)
        XML.ElementTree(self.svg).write(THU_MUC/f"{self.ten}.svg",encoding="utf-8",xml_declaration=True)
        return {"ten":self.ten,"rong":self.rong,"cao":self.cao,"soThanhPhan":self.soThuTu}


def TaoTongThe():
    """Vẽ bốn service, các kho riêng, Redis và luồng sự kiện."""
    s=SoDo("01-KienTrucTongThe",2600,1710,"01  KIẾN TRÚC TỔNG THỂ HỆ THỐNG HRM","Phương án đề xuất cho nhóm 4 người • 4 service nghiệp vụ • API Gateway riêng • Các API minh họa")
    s.Hop(80,200,330,135,"Người dùng","HR • Quản lý\nNhân viên",nen=MAU["trang"])
    s.Hop(520,200,440,135,"Giao diện Angular","Hồ sơ • Đơn nghỉ • Dự án\nHộp thư thông báo")
    s.Hop(1090,180,760,175,"API Gateway","Định tuyến • Kiểm tra JWT • CorrelationId\nGiới hạn thời gian chờ • Chuẩn hóa lỗi",nen=MAU["haTang"])
    s.Hop(2010,185,510,165,"Vận hành dùng chung","Docker Compose • Mạng nội bộ\nNhật ký theo CorrelationId • /health",nen=MAU["trang"],coTieuDe=29,coChu=25)
    s.Duong([(410,267),(520,267)])
    s.Duong([(960,267),(1090,267)],nhan="HTTPS / REST",xNhan=1025,yNhan=365,coChu=24,rongNhan=300)
    s.Duong([(1470,355),(1470,450),(330,450)],muiTen=False)
    s.Duong([(1470,450),(2250,450)],muiTen=False)
    for x in [330,970,1610,2250]: s.Duong([(x,450),(x,540)])
    cacDichVu=[
        (80,"Nhân sự và tổ chức","/api/xac-thuc • /api/nhan-vien\n/api/phong-ban • /api/chuc-vu\nHồ sơ • Tài khoản • Tiếp nhận","Database Nhân sự","Nhân viên • Tổ chức • Tài khoản\nTiến trình tiếp nhận • Outbox"),
        (720,"Nghỉ phép","/api/nghi-phep\nĐơn • Người duyệt • Quyết định\nKiểm tra quyền và trạng thái","Database Nghỉ phép","Đơn nghỉ • Lịch sử quyết định\nPhiên bản dữ liệu • Outbox"),
        (1360,"Dự án và công việc","/api/du-an • /api/nhiem-vu\nThành viên • Giao việc • Tiến độ\nKết quả và đánh giá","Database Dự án","Dự án • Thành viên • Nhiệm vụ\nMã yêu cầu • Kết quả • Outbox"),
        (2000,"Thông báo nội bộ","/api/thong-bao\nGửi tin • Hộp thư • Đã đọc\nNhận sự kiện và chống trùng","Database Thông báo","Nội dung • Người nhận • Đã đọc\nLịch sử • Mã sự kiện đã xử lý"),
    ]
    for x,ten,nd,db,duLieu in cacDichVu:
        s.Hop(x,540,500,220,ten,nd,coTieuDe=30,coChu=25)
        s.Duong([(x+250,760),(x+250,885)],nhan="SQL / EF Core",xNhan=x+250,yNhan=798,coChu=24)
        s.Hop(x,885,500,160,db,duLieu,nen=MAU["duLieu"],coTieuDe=29,coChu=25)
    s.Hop(80,1240,820,200,"Redis • Bộ nhớ đệm dùng chung","Cache-aside: danh mục phòng ban / chức vụ\nKhóa có tiền tố nhan-su: • TTL • Xóa cache sau cập nhật\nRedis lỗi → service đọc SQL Server",nen=MAU["haTang"],coChu=26)
    s.Duong([(80,650),(35,650),(35,1340),(80,1340)],netDut=True,nhan="GET / SET / DEL",xNhan=335,yNhan=1150,coChu=26,rongNhan=500)
    s.Hop(1230,1240,810,200,"RabbitMQ • Trao đổi sự kiện","Exchange theo chủ đề → Hàng đợi Thông báo\nOutbox → Publish confirm → Consumer → ACK\nGửi lại có giới hạn • Hàng đợi lỗi DLQ",nen=MAU["hangDoi"],coChu=26)
    for dau,kenh in [(580,630),(1220,1270),(1860,1910)]:
        s.Duong([(dau,700),(kenh,700),(kenh,1145)],mau=MAU["suKien"],netDut=True,muiTen=False)
    s.Duong([(630,1145),(1910,1145)],mau=MAU["suKien"],netDut=True,muiTen=False)
    s.Duong([(1635,1145),(1635,1240)],mau=MAU["suKien"],netDut=True)
    s.VanBan(1500,1093,"Sự kiện từ 3 service • Có Outbox trong từng database",24,can="giua",nen=True)
    s.Duong([(2040,1340),(2550,1340),(2550,650),(2500,650)],mau=MAU["suKien"],netDut=True)
    s.VanBan(2285,1210,"Consumer của Thông báo\nLưu DB xong mới ACK",25,can="giua",nen=True)
    s.VanBan(80,1503,"REST nội bộ: Nghỉ phép → Nhân sự để xác định người duyệt; Nhân sự ↔ Dự án để tiếp nhận và kiểm tra thành viên.",27)
    s.VanBan(80,1556,"Các service kiểm tra quyền với tài nguyên; chỉ service sở hữu được ghi database tương ứng. SQL Server có thể chứa 4 database riêng.",26)
    s.Duong([(80,1640),(175,1640)],muiTen=True)
    s.VanBan(195,1623,"Yêu cầu / dữ liệu đồng bộ",25)
    s.Duong([(800,1640),(895,1640)],netDut=True,mau=MAU["suKien"])
    s.VanBan(915,1623,"Sự kiện bất đồng bộ",25)
    s.VanBan(1650,1623,"Gateway không thực hiện quyết định nghiệp vụ",25,mau=MAU["phu"])
    return s


def TaoDocCache():
    """Vẽ luồng cache-aside, quyền trước cache và đường dự phòng."""
    s=SoDo("02-LuongTraCuuRedis",2560,1900,"02  LUỒNG TRA CỨU DANH MỤC QUA GATEWAY VÀ REDIS","Ví dụ GET /api/phong-ban • JWT đã được cấp sau đăng nhập • Cache-aside • API và TTL là thiết kế minh họa")
    s.CotTrinhTu([(240,"Angular","Người dùng có JWT",350),(720,"API Gateway","Định tuyến + JWT",350),(1200,"Service Nhân sự","Quyền và nghiệp vụ",370),(1760,"Redis","Bản sao có thời hạn",350),(2280,"DB Nhân sự","Nguồn dữ liệu gốc",350)],ketThuc=1650)
    s.Duong([(240,395),(720,395)],nhan="1  GET /api/phong-ban + Bearer JWT",coChu=25)
    s.Duong([(720,520),(1200,520)],nhan="2  Kiểm JWT; chuyển route kèm CorrelationId",coChu=25)
    s.Hop(980,560,440,100,"3  Kiểm JWT và quyền","Trước khi sử dụng cache",nen=MAU["canhBao"],coTieuDe=27,coChu=24)
    s.Duong([(1200,755),(1760,755)],nhan="4  GET nhan-su:phong-ban:danh-sach",coChu=25)
    s.Khung(1040,810,900,190,"NHÁNH A • HIT: có dữ liệu và khóa còn hạn")
    s.Duong([(1760,945),(1200,945)],netDut=True,nhan="5A  Trả danh mục từ cache",coChu=25)
    s.Khung(1040,1045,1430,435,"NHÁNH B • MISS: chưa có khóa hoặc đã hết hạn")
    s.Duong([(1760,1160),(1200,1160)],netDut=True,nhan="5B  Không có dữ liệu cache",coChu=25)
    s.Duong([(1200,1260),(2280,1260)],nhan="6B  SELECT danh mục đã được phép truy cập",coChu=25)
    s.Duong([(2280,1350),(1200,1350)],netDut=True,nhan="7B  Trả dữ liệu hiện tại từ SQL Server",coChu=25)
    s.Duong([(1200,1440),(1760,1440)],nhan="8B  SET khóa + TTL minh họa 5 phút",coChu=25)
    s.Duong([(1200,1560),(720,1560)],netDut=True,nhan="9  Dữ liệu từ nhánh A hoặc nhánh B",coChu=25)
    s.Duong([(720,1660),(240,1660)],netDut=True,nhan="10  HTTP 200 → Hiển thị danh mục",coChu=25)
    s.VanBan(80,1730,"Redis không sẵn sàng: bỏ qua cache, đọc SQL và trả dữ liệu; ghi log lỗi cache. Không trả thành công nếu SQL cũng thất bại.",26)
    s.VanBan(80,1780,"Khi sửa danh mục: lưu SQL thành công → DEL khóa liên quan. TTL giới hạn dữ liệu cũ; cache chỉ phù hợp với dữ liệu chấp nhận trễ.",25)
    s.VanBan(80,1830,"Không dùng cache danh mục này để quyết định quyền duyệt, trạng thái hồ sơ hoặc kết quả giao dịch; các kiểm tra đó đọc nguồn có thẩm quyền.",25)
    return s


def TaoNghiPhep():
    """Vẽ quyết định nghỉ phép, Outbox, RabbitMQ và hộp thư bền."""
    s=SoDo("03-LuongNghiPhepThongBao",3000,2440,"03  DUYỆT ĐƠN NGHỈ PHÉP VÀ TẠO THÔNG BÁO","Quản lý quyết định đơn CHỜ DUYỆT • Giao dịch cục bộ + Outbox • Thông báo xử lý bất đồng bộ")
    cot=[(180,"Angular","Quản lý duyệt",300),(620,"API Gateway","Điểm vào API",310),(1060,"Nghỉ phép","API + Tác vụ Outbox",340),(1500,"Nhân sự","Thông tin thẩm quyền",330),(1940,"DB Nghỉ phép","Đơn + Lịch sử + Outbox",350),(2380,"RabbitMQ","Exchange + Queue",330),(2820,"Thông báo","Consumer + DB riêng",330)]
    s.CotTrinhTu(cot,ketThuc=2070)
    s.Duong([(180,410),(620,410)],nhan="1  PATCH /api/nghi-phep/{id}/quyet-dinh",coChu=25)
    s.Duong([(620,540),(1060,540)],nhan="2  Kiểm JWT → chuyển yêu cầu",coChu=25)
    s.Duong([(1060,670),(1940,670)],nhan="3  Đọc đơn, người duyệt, trạng thái và phiên bản",coChu=25)
    s.Duong([(1060,800),(1500,800)],nhan="4  Tra cứu thẩm quyền qua API nội bộ",coChu=25)
    s.Duong([(1500,930),(1060,930)],netDut=True,nhan="5  Trả thông tin quản lý hiện tại",coChu=25)
    s.Duong([(1060,1060),(1940,1060)],nhan="6  Kiểm quyền + CHỜ DUYỆT + phiên bản; một transaction: cập nhật đơn + lịch sử + Outbox",coChu=25)
    s.Duong([(1940,1190),(1060,1190)],netDut=True,nhan="7  COMMIT thành công • Bảo vệ cập nhật đồng thời",coChu=25)
    s.Duong([(1060,1320),(620,1320)],netDut=True,nhan="8  HTTP 200 • Quyết định đã lưu",coChu=25)
    s.Duong([(620,1450),(180,1450)],netDut=True,nhan="9  Hiển thị kết quả • Không chờ Thông báo",coChu=25)
    s.VanBan(1060,1510,"SAU COMMIT • Tác vụ nền đọc Outbox chưa gửi trong DB Nghỉ phép",26,True,nen=True)
    s.Duong([(1060,1640),(2380,1640)],mau=MAU["suKien"],netDut=True,nhan="10  Publish sự kiện QuyetDinhNghiPhep • MaSuKien + MaDon + người nhận + CorrelationId",coChu=25)
    s.Duong([(2380,1760),(1060,1760)],mau=MAU["suKien"],netDut=True,nhan="11  Publisher confirm → mới đánh dấu Outbox đã gửi trong DB",coChu=25)
    s.Duong([(2380,1880),(2820,1880)],mau=MAU["suKien"],netDut=True,nhan="12  Queue giao sự kiện",coChu=25)
    s.Hop(2600,1940,360,145,"13  Transaction DB","Tin + Người nhận +\nMaSuKien đã xử lý",nen=MAU["duLieu"],coTieuDe=27,coChu=25)
    s.Duong([(2820,2180),(2380,2180)],mau=MAU["suKien"],netDut=True,nhan="14  ACK sau COMMIT",coChu=25)
    s.VanBan(70,2245,"Trùng MaSuKien: không tạo thêm tin; ACK bản đã xử lý. Lỗi tạm thời: thử lại có giới hạn / backoff; quá ngưỡng đưa DLQ để xử lý.",26)
    s.VanBan(70,2300,"RabbitMQ lỗi: Outbox còn chưa gửi để tác vụ nền gửi lại. Consumer lưu DB lỗi: chưa ACK. Publish confirm không có nghĩa người dùng đã đọc tin.",26)
    s.VanBan(70,2355,"Đọc tin: Angular → Gateway → API Thông báo → DB Thông báo. PATCH /api/thong-bao/{id}/da-doc chỉ cập nhật người nhận hiện tại.",26)
    return s


def TaoTiepNhan():
    """Vẽ quy trình nhiều bước với kết quả thành công, lỗi xác định và chưa rõ."""
    s=SoDo("04-LuongTiepNhanDuAn",2700,2070,"04  TIẾP NHẬN NHÂN VIÊN VÀ PHÂN VÀO DỰ ÁN","Service Nhân sự điều phối • Idempotency-Key / MaYeuCau dùng lại xuyên suốt • Không dùng transaction SQL chung giữa hai service")
    s.Hop(70,195,590,165,"1  Angular → API Gateway","POST /api/tiep-nhan\nThông tin nhân viên + DuAnId\nIdempotency-Key + Bearer JWT",nen=MAU["haTang"],coChu=26)
    s.Hop(830,195,770,165,"2  Service Nhân sự","Kiểm quyền HR và dữ liệu đầu vào\nMaYeuCau đã có → trả kết quả / tiến trình cũ\nKhóa duy nhất chống tạo trùng",coChu=26)
    s.Hop(1780,195,800,165,"3  Giao dịch DB Nhân sự","Lưu hồ sơ tạm PENDING + tiến trình bền\nTài khoản / hồ sơ chưa được hoạt động\nGhi trạng thái bước và MaYeuCau",nen=MAU["duLieu"],coChu=26)
    s.Duong([(660,277),(830,277)])
    s.Duong([(1600,277),(1780,277)])
    s.Hop(830,490,1110,195,"4  Nhân sự → Service Dự án qua API nội bộ","POST /internal/du-an/{id}/thanh-vien • Cùng MaYeuCau\nXác thực service gọi; chỉ chấp nhận hồ sơ PENDING thuộc đúng tiến trình\nKiểm dự án, quy tắc thành viên; lưu DB Dự án + kết quả theo MaYeuCau",coChu=27)
    s.Duong([(2180,360),(2180,445),(1385,445),(1385,490)])
    s.VanBan(1385,735,"5  Phân loại kết quả bước Dự án",32,True,can="giua")
    s.Duong([(1385,685),(1385,720)],muiTen=False)
    s.Duong([(1385,785),(1385,835),(450,835),(450,910)],mau=MAU["loi"])
    s.Duong([(1385,785),(1385,910)])
    s.Duong([(1385,835),(2265,835),(2265,910)],mau=MAU["suKien"],netDut=True)
    s.VanBan(450,852,"LỖI NGHIỆP VỤ ĐÃ XÁC ĐỊNH",24,True,mau=MAU["loi"],can="giua",nen=True)
    s.VanBan(1385,852,"THÀNH CÔNG ĐÃ XÁC NHẬN",24,True,can="giua",nen=True)
    s.VanBan(2265,852,"TIMEOUT / CHƯA BIẾT KẾT QUẢ",24,True,mau=MAU["suKien"],can="giua",nen=True)
    s.Hop(70,910,760,205,"6A  Kết thúc thất bại có lý do","Nếu chưa có thành viên: ghi FAILED / hủy hồ sơ tạm\nNếu cần bù trừ: gỡ thành viên trước, xử lý hồ sơ sau\nLưu tiến trình bù trừ để thử lại nếu chưa hoàn tất",nen=MAU["nenLoi"],coChu=26)
    s.Hop(990,910,790,205,"6B  Hoàn tất tại DB Nhân sự","Transaction: hồ sơ ACTIVE + tiến trình COMPLETED\nLưu sự kiện TiepNhanHoanTat vào Outbox\nThành viên chỉ thao tác khi hồ sơ đã ACTIVE",nen=MAU["duLieu"],coChu=26)
    s.Hop(1885,910,760,205,"6C  Giữ PENDING để đối soát","Không suy ra thất bại khi hết thời gian chờ\nLưu trạng thái chưa rõ; tác vụ nền tra cứu lại\nKhông tạo mã yêu cầu mới cho cùng lần tiếp nhận",nen=MAU["hangDoi"],coChu=26)
    s.Hop(70,1260,760,180,"7A  Gateway → Angular","Trả lỗi nghiệp vụ 4xx phù hợp + CorrelationId\nNếu bù trừ chưa xong: hiển thị đang xử lý\nKhông tuyên bố đã hủy khi vẫn còn bước treo",nen=MAU["trang"],coChu=26)
    s.Hop(990,1260,790,180,"7B  Gateway → Angular","HTTP 201 • Hoàn tất tiếp nhận\nTác vụ Outbox gửi RabbitMQ → Thông báo\nThông báo lưu hộp thư riêng; lỗi gửi sẽ thử lại",nen=MAU["trang"],coChu=26)
    s.Hop(1885,1260,760,180,"7C  Gateway → Angular","HTTP 202 + URL /api/tiep-nhan/{maYeuCau}\nAngular theo dõi qua Gateway\nNhân sự kiểm quyền và trả trạng thái tiến trình",nen=MAU["trang"],coChu=26)
    for x in [450,1385,2265]: s.Duong([(x,1115),(x,1260)])
    s.Hop(1885,1560,760,210,"8  Tác vụ nền Nhân sự đối soát","GET /internal/yeu-cau/{maYeuCau} tại Dự án\nĐã thành công → tiếp tục bước 6B\nChưa nhận → gửi lại cùng mã, không tạo trùng\nLỗi cuối cùng → bước 6A; chưa rõ → tiếp tục chờ",nen=MAU["hangDoi"],coChu=26)
    s.Duong([(2265,1440),(2265,1560)],netDut=True,mau=MAU["suKien"])
    s.VanBan(70,1550,"NGUYÊN TẮC XỬ LÝ",29,True)
    s.VanBan(70,1615,"• Trạng thái tiến trình và kết quả chống trùng được lưu bền trong SQL.",27)
    s.VanBan(70,1670,"• Redis không giữ kết quả duy nhất của quy trình hoặc quyết định bù trừ.",27)
    s.VanBan(70,1725,"• Tất cả API nội bộ có timeout, xác thực service và CorrelationId.",27)
    s.VanBan(70,1780,"• Retry chỉ khi thao tác an toàn / có cùng MaYeuCau và khóa duy nhất.",27)
    s.VanBan(70,1885,"Lỗi lúc lưu COMPLETED sau khi Dự án đã xử lý: giữ tiến trình để thử lại / đối soát; chỉ bù trừ khi đã xác định phải kết thúc thất bại.",27)
    s.VanBan(70,1940,"Các thao tác nghiệp vụ thông thường kiểm trạng thái nhân viên từ Nhân sự; ngoại lệ PENDING chỉ dành cho API tiếp nhận nội bộ đúng tiến trình.",27)
    s.VanBan(70,1995,"Mũi tên xanh: gọi đồng bộ / kết quả đã biết. Nét đứt tím: xử lý nền hoặc kết quả cần theo dõi tiếp.",26,mau=MAU["phu"])
    return s


def TaoTatCa():
    """Xuất đủ bốn sơ đồ và một tập tin draw.io nhiều trang."""
    cacSoDo=[TaoTongThe(),TaoDocCache(),TaoNghiPhep(),TaoTiepNhan()]
    tepDrawIo=XML.Element("mxfile",{"host":"app.diagrams.net","type":"device","version":"24.7.17"})
    ketQua=[]
    for i,s in enumerate(cacSoDo,1):
        ketQua.append(s.Xuat())
        trang=XML.SubElement(tepDrawIo,"diagram",{"id":f"trang{i}","name":s.ten})
        trang.append(s.moHinh)
    XML.indent(tepDrawIo)
    XML.ElementTree(tepDrawIo).write(THU_MUC/"KienTrucVaLuongNghiepVu.drawio",encoding="utf-8",xml_declaration=True)
    (THU_MUC/"KetQuaKiemTra.json").write_text(json.dumps(ketQua,ensure_ascii=False,indent=2),encoding="utf-8")
    print(json.dumps(ketQua,ensure_ascii=False))


if __name__=="__main__":
    TaoTatCa()

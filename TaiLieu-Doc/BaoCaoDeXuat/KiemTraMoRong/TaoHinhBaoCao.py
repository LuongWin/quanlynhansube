"""Điều chỉnh bốn sơ đồ đã đề xuất để đọc rõ trên trang ngang của báo cáo."""
from pathlib import Path
import sys

THU_MUC=Path(__file__).resolve().parent
sys.path.insert(0,str(THU_MUC.parent/"SoDoKienTruc"))
import TaoSoDo as BoSoDo
from TaoSoDo import SoDo,MAU
BoSoDo.THU_MUC=THU_MUC


def TaoTongThe():
    """Vẽ kiến trúc bốn service và hai thành phần hạ tầng chung."""
    s=SoDo("Hinh01TongThe",1800,1050,"KIẾN TRÚC TỔNG THỂ HỆ THỐNG HRM","4 service nghiệp vụ • API Gateway • Redis • RabbitMQ • Database riêng")
    s.Hop(50,175,390,105,"Angular","Giao diện cho người dùng",coTieuDe=30,coChu=26)
    s.Hop(650,155,650,145,"API Gateway","JWT • Định tuyến • CorrelationId\nGiới hạn thời gian chờ",nen=MAU["haTang"],coChu=26)
    s.Hop(1430,175,320,105,"Vận hành","Compose • Log • /health",nen=MAU["trang"],coTieuDe=28,coChu=25)
    s.Duong([(440,225),(650,225)],nhan="HTTPS",xNhan=545,yNhan=175,coChu=25,rongNhan=180)
    s.Duong([(975,300),(975,345),(245,345)],muiTen=False)
    s.Duong([(975,345),(1550,345)],muiTen=False)
    for x in [245,680,1115,1550]: s.Duong([(x,345),(x,395)])
    for x,ten,nd,db,duLieu in [
        (50,"Nhân sự và tổ chức","Hồ sơ • Tài khoản • JWT\nTiếp nhận • Cơ cấu tổ chức","DB Nhân sự","Hồ sơ • Tài khoản\nTiến trình • Outbox"),
        (485,"Nghỉ phép","Đơn • Người duyệt\nQuyết định • Lịch sử","DB Nghỉ phép","Đơn • Quyết định\nLịch sử • Outbox"),
        (920,"Dự án và công việc","Thành viên • Giao việc\nTiến độ • Kết quả","DB Dự án","Dự án • Thành viên\nNhiệm vụ • Outbox"),
        (1355,"Thông báo nội bộ","Gửi tin • Hộp thư\nNgười nhận • Đã đọc","DB Thông báo","Tin • Người nhận\nMã sự kiện đã xử lý"),
    ]:
        s.Hop(x,395,390,165,ten,nd,coTieuDe=28,coChu=26)
        s.Duong([(x+195,560),(x+195,655)],nhan="SQL",xNhan=x+195,yNhan=586,coChu=25)
        s.Hop(x,655,390,130,db,duLieu,nen=MAU["duLieu"],coTieuDe=28,coChu=25)
    s.Hop(50,885,580,130,"Redis","Cache danh mục Nhân sự • Có TTL\nGET / SET / DEL do service thực hiện",nen=MAU["haTang"],coTieuDe=29,coChu=25)
    s.Duong([(50,480),(20,480),(20,950),(50,950)],netDut=True)
    s.Hop(800,885,945,130,"RabbitMQ","Outbox → Exchange / Queue → Consumer Thông báo\nXác nhận gửi • Chống trùng • Thử lại • DLQ",nen=MAU["hangDoi"],coTieuDe=29,coChu=26)
    for a,b in [(440,460),(875,895),(1310,1330)]:
        s.Duong([(a,515),(b,515),(b,835)],netDut=True,mau=MAU["suKien"],muiTen=False)
    s.Duong([(460,835),(1330,835)],netDut=True,mau=MAU["suKien"],muiTen=False)
    s.Duong([(1270,835),(1270,885)],netDut=True,mau=MAU["suKien"])
    s.Duong([(1745,950),(1780,950),(1780,480),(1745,480)],netDut=True,mau=MAU["suKien"])
    s.Xuat()


def TaoCache():
    """Vẽ luồng cache với hai nhánh và đường trả về qua Gateway."""
    s=SoDo("Hinh02Redis",1800,1050,"TRA CỨU DANH MỤC QUA REDIS","Ví dụ danh mục phòng ban • Kiểm quyền trước cache • SQL là nguồn dữ liệu chính")
    s.Hop(50,185,430,135,"1  Angular → Gateway","GET /api/phong-ban\nBearer JWT + CorrelationId",nen=MAU["haTang"],coChu=27)
    s.Hop(690,185,465,135,"2  Service Nhân sự","Kiểm JWT và quyền tra cứu\nĐọc khóa danh mục trong Redis",coChu=26)
    s.Duong([(480,250),(690,250)])
    s.Hop(1300,185,450,135,"3  Redis","GET khóa nhan-su:phong-ban\nCó dữ liệu còn hạn?",nen=MAU["haTang"],coChu=26)
    s.Duong([(1155,250),(1300,250)])
    s.Hop(50,515,620,145,"4A  HIT","Trả dữ liệu cache cho service\nKhông truy vấn SQL ở nhánh này",nen=MAU["duLieu"],coChu=27)
    s.Hop(1110,515,640,145,"4B  MISS hoặc Redis lỗi","Service đọc danh mục từ SQL\nSQL lỗi → trả lỗi phù hợp",nen=MAU["duLieu"],coChu=27)
    s.Duong([(1525,320),(1525,410),(360,410),(360,515)],nhan="Có dữ liệu",xNhan=850,yNhan=365,coChu=27,rongNhan=350)
    s.Duong([(1525,320),(1525,515)],nhan="Không có / lỗi cache",xNhan=1550,yNhan=440,coChu=26,rongNhan=380)
    s.Hop(1110,825,640,175,"5B  Nạp lại cache","Nếu Redis hoạt động: SET dữ liệu + TTL\nTTL minh họa 5 phút, có thể cấu hình\nSau đó trả dữ liệu cho service",nen=MAU["haTang"],coChu=26)
    s.Duong([(1430,660),(1430,825)])
    s.Hop(50,825,620,175,"6  Nhân sự → Gateway → Angular","HTTP 200 khi truy vấn thành công\nNguồn trả về: cache hoặc SQL\nChỉ trả trường dữ liệu được phép",coTieuDe=28,coChu=26)
    s.Duong([(360,660),(360,825)])
    s.Duong([(1110,900),(670,900)],nhan="Dữ liệu sau MISS",xNhan=890,yNhan=845,coChu=26,rongNhan=370)
    s.Xuat()


def TaoNghiPhep():
    """Vẽ hai nhánh xử lý đồng bộ và tạo thông báo sau commit."""
    s=SoDo("Hinh03NghiPhepThongBao",1800,1050,"DUYỆT NGHỈ PHÉP VÀ TẠO THÔNG BÁO","Bên trái là luồng API • Bên phải là xử lý sự kiện sau khi giao dịch nghiệp vụ đã commit")
    s.Hop(50,185,730,140,"1  Angular → Gateway → Nghỉ phép","Quản lý gửi quyết định cho đơn\nGateway kiểm JWT và chuyển yêu cầu",nen=MAU["haTang"],coChu=28)
    s.Hop(50,400,730,140,"2  Kiểm quyền và trạng thái","Tra cứu thẩm quyền từ Nhân sự\nĐơn phải còn chờ duyệt; kiểm phiên bản",coChu=28)
    s.Hop(50,615,730,180,"3  Transaction DB Nghỉ phép","Cập nhật đơn + Lịch sử + Outbox\nCùng commit hoặc cùng rollback\nKiểm soát hai người xử lý đồng thời",nen=MAU["duLieu"],coChu=27)
    s.Hop(50,875,730,125,"4  Trả kết quả qua Gateway","Quyết định đã lưu • Không chờ gửi thông báo",coTieuDe=29,coChu=27)
    for a,b in [(325,400),(540,615),(795,875)]: s.Duong([(415,a),(415,b)])
    s.Hop(1010,185,740,140,"5  Tác vụ nền gửi Outbox","Đọc sự kiện chưa gửi • MaSuKien duy nhất\nGửi RabbitMQ; xác nhận rồi đánh dấu đã gửi",nen=MAU["hangDoi"],coChu=27)
    s.Duong([(780,690),(900,690),(900,255),(1010,255)],netDut=True,mau=MAU["suKien"])
    s.VanBan(900,135,"Sau COMMIT",26,True,can="giua",nen=True)
    s.Hop(1010,400,740,140,"6  RabbitMQ","Exchange → Queue Thông báo\nThông điệp bền • Publisher confirm",nen=MAU["hangDoi"],coChu=28)
    s.Hop(1010,615,740,180,"7  Consumer và DB Thông báo","Transaction: Tin + Người nhận + Mã đã xử lý\nSự kiện lặp không tạo thêm tin\nLưu DB thành công mới gửi ACK",nen=MAU["duLieu"],coChu=27)
    s.Hop(1010,875,740,125,"8  Hộp thư cá nhân","Angular → Gateway → Thông báo → DB riêng",coTieuDe=29,coChu=27)
    for a,b in [(325,400),(540,615)]: s.Duong([(1380,a),(1380,b)],netDut=True,mau=MAU["suKien"])
    s.Duong([(1380,875),(1380,795)])
    s.Xuat()


def TaoTiepNhan():
    """Vẽ các nhánh kết quả của quy trình Nhân sự và Dự án."""
    s=SoDo("Hinh04TiepNhan",1800,1050,"TIẾP NHẬN NHÂN VIÊN VÀ PHÂN DỰ ÁN","Nhân sự điều phối • Tiến trình lưu bền • Mã yêu cầu được giữ nguyên khi gửi lại")
    s.Hop(50,180,460,140,"1  Angular → Gateway","POST tiếp nhận + DuAnId\nJWT + Idempotency-Key",nen=MAU["haTang"],coTieuDe=28,coChu=27)
    s.Hop(670,180,500,140,"2  Nhân sự và DB riêng","Kiểm quyền • Lưu PENDING\nTiến trình theo MaYeuCau",nen=MAU["duLieu"],coTieuDe=28,coChu=27)
    s.Hop(1320,180,430,140,"3  API nội bộ Dự án","Kiểm dự án và thành viên\nLưu kết quả theo cùng mã",coTieuDe=28,coChu=26)
    s.Duong([(510,250),(670,250)])
    s.Duong([(1170,250),(1320,250)])
    s.Duong([(1535,320),(1535,385),(915,385)],muiTen=False)
    s.Duong([(915,385),(280,385),(280,470)],mau=MAU["loi"])
    s.Duong([(915,385),(915,470)])
    s.Duong([(1535,385),(1535,470)],mau=MAU["suKien"],netDut=True)
    s.Hop(50,470,520,205,"4A  Lỗi xác định","Kết thúc FAILED có lý do\nNếu cần bù trừ: gỡ thành viên trước,\nxử lý hồ sơ tạm sau\nLưu tiến trình bù trừ nếu còn treo",nen=MAU["nenLoi"],coTieuDe=29,coChu=26)
    s.Hop(655,470,530,205,"4B  Thành công","DB Nhân sự: ACTIVE + COMPLETED\nLưu Outbox trong cùng transaction\nTrả 201 qua Gateway\nGửi Thông báo sau commit",nen=MAU["duLieu"],coTieuDe=29,coChu=26)
    s.Hop(1265,470,485,205,"4C  Timeout / chưa rõ","Giữ PENDING\nTrả 202 + địa chỉ tra cứu\nChưa kết luận phía Dự án thất bại\nKhông tạo MaYeuCau mới",nen=MAU["hangDoi"],coTieuDe=29,coChu=26)
    s.Hop(50,825,1135,175,"Điều kiện được sử dụng hồ sơ và thành viên","Hồ sơ phải ACTIVE; ngoại lệ PENDING chỉ dành cho tiếp nhận nội bộ.\nNếu lưu COMPLETED lỗi sau bước Dự án: giữ tiến trình để đối soát.\nKhông hủy hồ sơ đã hoàn tất chỉ vì Thông báo chậm.",nen=MAU["trang"],coTieuDe=28,coChu=26)
    s.Hop(1265,805,485,200,"5  Nhân sự đối soát","Tra cứu Dự án theo MaYeuCau\nĐã xong → tiếp tục 4B\nChưa nhận → gửi lại cùng mã\nLỗi cuối → 4A; chưa rõ → chờ",nen=MAU["hangDoi"],coTieuDe=28,coChu=26)
    s.Duong([(1505,675),(1505,805)],netDut=True,mau=MAU["suKien"])
    s.Xuat()


if __name__=="__main__":
    TaoTongThe()
    TaoCache()
    TaoNghiPhep()
    TaoTiepNhan()
    print("Đã tạo 4 hình dành cho trang ngang của báo cáo")

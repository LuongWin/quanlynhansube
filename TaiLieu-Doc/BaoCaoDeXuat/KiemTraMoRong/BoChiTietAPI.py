"""Loại bỏ thiết kế API khỏi báo cáo, giữ kiến trúc và logic nghiệp vụ."""
from pathlib import Path
from copy import deepcopy
import shutil,re
from docx import Document
from docx.oxml.ns import qn

THU_MUC=Path(__file__).resolve().parent
TEP=THU_MUC.parent/'BaoCaoTongQuanDuAn_4Service.docx'
BAN_GOC=THU_MUC/'TruocKhiBoChiTietAPI.docx'
if not BAN_GOC.exists():shutil.copy2(TEP,BAN_GOC)


def ThayChu(p,chu):
    """Thay chữ và giữ định dạng của đoạn hiện có."""
    pr=deepcopy(p.runs[0]._r.rPr) if p.runs and p.runs[0]._r.rPr is not None else None
    p.clear();r=p.add_run(chu)
    if pr is not None:r._r.insert(0,pr)


def TaoLaiHinh():
    """Đổi chi tiết giao thức trong hình thành mô tả yêu cầu nghiệp vụ."""
    chu=(THU_MUC/'TaoHinhBaoCao.py').read_text(encoding='utf-8')
    for cu,moi in {
        'Compose • Log • /health':'Log • Giám sát',
        'GET / SET / DEL do service thực hiện':'Service quản lý việc đọc và xóa cache',
        'GET /api/phong-ban':'Yêu cầu xem phòng ban',
        'Bearer JWT + CorrelationId':'Thông tin xác thực',
        'GET khóa nhan-su:phong-ban':'Đọc bản cache danh mục',
        'Nếu Redis hoạt động: SET dữ liệu + TTL':'Nếu Redis hoạt động: lưu bản cache có hạn',
        'HTTP 200 khi truy vấn thành công':'Trả danh mục khi tra cứu thành công',
        'Bên trái là luồng API':'Bên trái là luồng nghiệp vụ',
        'POST tiếp nhận + DuAnId':'Gửi hồ sơ và dự án',
        'JWT + Idempotency-Key':'Xác thực + Mã yêu cầu',
        '3  API nội bộ Dự án':'3  Service Dự án',
        'Trả 201 qua Gateway':'Báo hoàn tất qua Gateway',
        'Trả 202 + địa chỉ tra cứu':'Báo đang xử lý và nơi tra cứu',
    }.items():chu=chu.replace(cu,moi)
    exec(compile(chu,str(THU_MUC/'HinhChiKienTruc.py'),'exec'),{'__file__':str(THU_MUC/'HinhChiKienTruc.py'),'__name__':'__main__'})


def SuaBaoCao():
    """Xóa mục API và chuyển mã giao thức thành hành vi nghiệp vụ."""
    TaoLaiHinh()
    d=Document(BAN_GOC)
    dau=next(p._p for p in d.paragraphs if p.style.name=='Heading 2' and p.text.startswith('5 1 '))
    cuoi=next(p._p for p in d.paragraphs if p.style.name=='Heading 2' and p.text.startswith('5 2 '))
    while dau is not cuoi:
        tiep=dau.getnext();dau.getparent().remove(dau);dau=tiep
    for p in d.paragraphs:
        if p.style.name=='Heading 2' and re.match(r'^5 [2-9] ',p.text):
            so=int(p.text.split()[1]);ThayChu(p,re.sub(r'^5 \d+ ',f'5 {so-1} ',p.text))
            if so==2:p.paragraph_format.page_break_before=False
    # Bỏ dòng công cụ kiểm thử hợp đồng API khỏi bảng công nghệ.
    for bang in d.tables:
        for hang in list(bang.rows):
            if hang.cells[0].text.strip()=='Tài liệu và kiểm thử API':bang._tbl.remove(hang._tr)
    thay={
        'từ chối với 409':'từ chối do xung đột',
        'Yêu cầu còn lại nhận 409':'Yêu cầu còn lại bị từ chối do trạng thái đã thay đổi',
        '409, giữ nguyên đơn':'Từ chối, giữ nguyên đơn',
        '409, giữ nguyên':'Từ chối, giữ nguyên',
        'với lỗi 409':'và yêu cầu bàn giao trước',
        'yêu cầu xung đột nhận 409':'yêu cầu xung đột bị từ chối',
        'Hoàn tất tiến trình, trả 201;':'Hoàn tất tiến trình, báo thành công;',
        'Giữ PENDING, trả 202 nếu còn trong ngân sách phản hồi;':'Giữ PENDING và thông báo đang xử lý;',
        'trước phản hồi 202':'trước khi nhận thông báo đang xử lý',
        'lỗi 4xx không được thử lại như lỗi mạng':'lỗi nghiệp vụ không được thử lại như lỗi mạng',
        'Idempotency-Key':'Mã yêu cầu chống trùng',
        'HTTP client':'thành phần gọi dịch vụ',
        'Tra cứu REST nội bộ':'Tra cứu nội bộ',
        'endpoint sức khỏe':'điểm kiểm tra sức khỏe',
        'kiểm thử API':'kiểm chứng nghiệp vụ',
        'hợp đồng API':'luồng phối hợp',
        'API REST':'giao tiếp đồng bộ',
        'API nội bộ':'giao tiếp nội bộ',
        'API service khác':'phản hồi của service khác',
        'API thêm thành viên thông thường':'chức năng thêm thành viên thông thường',
        'API Nghỉ phép':'chức năng tra cứu Nghỉ phép',
        'API hoàn tất':'Yêu cầu nghiệp vụ hoàn tất',
        'Gửi tin nội bộ trực tiếp là API của Thông báo.':'Gửi tin nội bộ trực tiếp là chức năng của Thông báo.',
        'qua API có phạm vi rõ ràng':'qua giao tiếp có phạm vi rõ ràng',
        'qua API;':'qua giao tiếp đồng bộ;',
        'qua API hoặc':'qua giao tiếp đồng bộ hoặc',
        'qua API và':'qua các lời gọi đồng bộ và',
        'Mỗi API liên service':'Mỗi lời gọi liên service',
        'phục vụ API':'phục vụ nghiệp vụ',
        'API nghỉ phép':'chức năng nghỉ phép',
        'mọi API':'mọi thao tác',
        'yêu cầu HTTP':'yêu cầu đồng bộ',
        'có trách nhiệm, API và dữ liệu riêng':'có trách nhiệm và dữ liệu riêng',
        'về nghiệp vụ, API, dữ liệu':'về nghiệp vụ, dữ liệu',
        'thiết kế API và dữ liệu':'thiết kế luồng phối hợp và dữ liệu',
        'API và dữ liệu':'luồng phối hợp và dữ liệu',
        'chức năng, API và tình huống':'chức năng và tình huống',
        'các API Dự án':'giao tiếp với Dự án',
        'Đề tài tạo điều kiện nghiên cứu giao tiếp đồng bộ':'Đề tài tạo điều kiện nghiên cứu giao tiếp đồng bộ',
        'tài liệu OpenAPI, bộ request Postman và hướng dẫn sử dụng':'tài liệu kiến trúc, mô tả luồng nghiệp vụ và hướng dẫn sử dụng',
        'collection API và nội dung bảo vệ':'kết quả kiểm chứng và nội dung bảo vệ',
        'Tài liệu API và nội dung bảo vệ':'Mô tả nghiệp vụ và nội dung bảo vệ',
    }
    cacDoan=list(d.paragraphs)+[p for b in d.tables for h in b.rows for o in h.cells for p in o.paragraphs]
    for p in cacDoan:
        if p.style.name.lower().startswith('toc'):continue
        chu=p.text
        if chu.startswith('Các API dự kiến gồm lấy hộp thư'):
            chu='Thông báo hỗ trợ xem hộp thư, chi tiết, đếm chưa đọc, đánh dấu đã đọc, gửi tin và xem lịch sử. RabbitMQ phục vụ nhận sự kiện từ các nghiệp vụ; email hoặc hiển thị tức thời là kênh bổ sung. Hộp thư lưu bền và các thao tác của người dùng là chức năng cốt lõi của service này.'
        if chu.startswith('Service không kết nối được / mạch mở trả'):
            chu='Khi service phụ thuộc không sẵn sàng hoặc mạch đang mở, hệ thống báo chưa thể phục vụ. Khi hết thời gian chờ nhưng đã ghi tiến trình, hệ thống giữ trạng thái đang xử lý và cho phép tra cứu. Mất phản hồi không chứng minh giao dịch bên kia chưa hoàn tất; tiến trình bền vẫn cần được đối soát theo mã yêu cầu.'
        for cu,moi in thay.items():chu=chu.replace(cu,moi)
        if chu!=p.text:ThayChu(p,chu)
    for h,ten in zip(d.inline_shapes,['Hinh01TongThe','Hinh02Redis','Hinh03NghiPhepThongBao','Hinh04TiepNhan']):
        rid,_=d.part.get_or_add_image(str(THU_MUC/(ten+'.png')))
        h._inline.graphic.graphicData.pic.blipFill.blip.set(qn('r:embed'),rid)
    d.save(THU_MUC.parent/'BaoCaoTongQuanDuAn_KienTrucNghiepVu.docx')
    con=[p.text for p in cacDoan if not p.style.name.lower().startswith('toc') and re.search(r'API|HTTP|OpenAPI|Postman|\b(?:201|202|409|422|503|504)\b',p.text)]
    print('\n'.join(con))


if __name__=='__main__':SuaBaoCao()

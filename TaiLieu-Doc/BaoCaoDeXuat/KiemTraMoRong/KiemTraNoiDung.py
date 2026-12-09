"""Kiểm tra phạm vi biên tập, hình và việc không đưa mã nguồn vào báo cáo."""
from pathlib import Path
import json,re
from docx import Document

THU_MUC=Path(__file__).resolve().parent


def LayBia(taiLieu):
    """Lấy nội dung bìa trước mục lục để so sánh với bản người dùng gửi."""
    ketQua=[]
    for p in taiLieu.paragraphs:
        if p.text=="Mục lục":break
        ketQua.append(p.text)
    return ketQua


def KiemTraNoiDung():
    """Xác minh bìa được giữ, các cơ chế có mặt và không có khối mã nguồn."""
    goc=Document(THU_MUC/"BanGocTruocKhiMoRong.docx")
    moi=Document(THU_MUC.parent/"BaoCaoTongQuanDuAn_4Service.docx")
    chu="\n".join(p.text for p in moi.paragraphs)+"\n"+"\n".join(o.text for b in moi.tables for h in b.rows for o in h.cells)
    mauCam=[r"```",r"using\s+System",r"public\s+(static\s+)?class",r"INSERT\s+INTO",r"CREATE\s+TABLE",r"SELECT\s+\*",r"<script",r"=>\s*\{"]
    coChe=["rowversion","cache-aside","Outbox","Idempotency-Key","PENDING","Circuit Breaker","CorrelationId","DLQ","nghiệm thu","đánh đổi"]
    ketQua={
        "giuNguyenBia":LayBia(goc)==LayBia(moi),
        "giuNguyenDanhSachSinhVien":[[o.text for o in h.cells] for h in goc.tables[0].rows]==[[o.text for o in h.cells] for h in moi.tables[0].rows],
        "soHinh":len(moi.inline_shapes),
        "hinhCoMoTa":all(h._inline.docPr.get('descr') for h in moi.inline_shapes),
        "soBang":len(moi.tables),
        "soPhan":len(moi.sections),
        "duCoChe":{c:c.casefold() in chu.casefold() for c in coChe},
        "mauMaNguonPhatHien":[m for m in mauCam if re.search(m,chu,re.I)],
        "soLienKetNguon":sum(1 for r in moi.part.rels.values() if r.reltype.endswith('/hyperlink') and r.is_external),
        "cacDeMuc":[p.text for p in moi.paragraphs if p.style.name.startswith('Heading')],
    }
    assert ketQua["giuNguyenBia"] and ketQua["giuNguyenDanhSachSinhVien"]
    assert ketQua["soHinh"]==4 and ketQua["hinhCoMoTa"]
    assert all(ketQua["duCoChe"].values()) and not ketQua["mauMaNguonPhatHien"]
    (THU_MUC/"KetQuaNoiDung.json").write_text(json.dumps(ketQua,ensure_ascii=False,indent=2),encoding="utf-8")
    print(json.dumps({k:v for k,v in ketQua.items() if k!='cacDeMuc'},ensure_ascii=False))


if __name__=="__main__":KiemTraNoiDung()

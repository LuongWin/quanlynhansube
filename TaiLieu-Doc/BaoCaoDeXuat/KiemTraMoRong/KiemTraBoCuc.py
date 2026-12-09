"""Kết xuất bản báo cáo đã mở rộng và kiểm tra hình học từng trang."""
from pathlib import Path
import json
from PIL import Image,ImageDraw,ImageFont
from pdf2image import convert_from_path,pdfinfo_from_path
import pdfplumber

THU_MUC=Path(__file__).resolve().parent
TEP_PDF=THU_MUC/"BaoCaoMoRongKiemTra.pdf"
POPPLER="C:/Program Files/WindowsApps/OpenAI.CodexPrimaryRuntime.v26-1105-1297-0_26.1105.1297.0_x64__3k8sg7r9htsxt/dependencies/native/poppler/Library/bin"


def KiemTraBoCuc():
    """Tạo ảnh từng trang và xác định trang trống, chữ vượt vùng in hoặc trang ngang."""
    thuMucTrang=THU_MUC/"Trang";thuMucGhep=THU_MUC/"TongHop"
    thuMucTrang.mkdir(exist_ok=True);thuMucGhep.mkdir(exist_ok=True)
    soTrang=int(pdfinfo_from_path(str(TEP_PDF),poppler_path=POPPLER)["Pages"])
    for so in range(1,soTrang+1):
        tep=thuMucTrang/f"page-{so}.png"
        if not tep.exists() or tep.stat().st_mtime<TEP_PDF.stat().st_mtime:
            convert_from_path(str(TEP_PDF),dpi=115,first_page=so,last_page=so,poppler_path=POPPLER)[0].save(tep)
    ketQua=[]
    with pdfplumber.open(TEP_PDF) as taiLieu:
        for so,trang in enumerate(taiLieu.pages,1):
            chu=trang.extract_words()
            ngoai=[c["text"] for c in chu if c["x0"]<27 or c["x1"]>trang.width-26 or c["top"]<25 or c["bottom"]>trang.height-22]
            ketQua.append({"trang":so,"rong":trang.width,"cao":trang.height,"soTu":len(chu),"soAnh":len(trang.images),"dau":" ".join(c["text"] for c in chu[:22]),"ngoaiLe":ngoai,"noiDung":trang.extract_text()})
    phong=ImageFont.truetype("C:/Windows/Fonts/arial.ttf",23)
    for dau in range(1,soTrang+1,3):
        cacAnh=[]
        for so in range(dau,min(dau+3,soTrang+1)):
            with Image.open(thuMucTrang/f"page-{so}.png") as anh:
                banSao=anh.copy();banSao.thumbnail((820,1150));cacAnh.append((so,banSao))
        tong=Image.new("RGB",(sum(anh.width for _,anh in cacAnh),max(anh.height for _,anh in cacAnh)+40),"#DDE2E8")
        ve=ImageDraw.Draw(tong);x=0
        for so,anh in cacAnh:
            ve.text((x+15,4),f"TRANG {so}",font=phong,fill="black");tong.paste(anh,(x,40));x+=anh.width
        tong.save(thuMucGhep/f"Trang-{dau:02d}-{cacAnh[-1][0]:02d}.png")
    (THU_MUC/"KetQuaBoCuc.json").write_text(json.dumps(ketQua,ensure_ascii=False,indent=2),encoding="utf-8")
    print(json.dumps({"soTrang":soTrang,"trangNgang":[p["trang"] for p in ketQua if p["rong"]>p["cao"]],"trangItChu":[{k:p[k] for k in ['trang','soTu','soAnh','dau']} for p in ketQua if p["soTu"]<60],"chuNgoaiLe":[p["trang"] for p in ketQua if p["ngoaiLe"]]},ensure_ascii=False))


if __name__=="__main__":KiemTraBoCuc()

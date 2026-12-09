// Kết xuất SVG bằng thư viện đi kèm để kiểm tra dấu tiếng Việt và khả năng mở ảnh.
const tep = require('node:fs/promises');
const duongDan = require('node:path');
const sharp = require('C:/Program Files/WindowsApps/OpenAI.CodexPrimaryRuntime.v26-1105-1297-0_26.1105.1297.0_x64__3k8sg7r9htsxt/dependencies/node/node_modules/sharp');

/** Kiểm tra cả bốn SVG và tạo ảnh xem trước tạm phục vụ rà soát. */
async function KiemTraAsync() {
  const thuMuc = __dirname;
  const thuMucKiemTra = duongDan.join(thuMuc, 'KiemTra');
  await tep.mkdir(thuMucKiemTra, { recursive: true });
  const cacTep = (await tep.readdir(thuMuc)).filter(ten => /^0[1-4]-.*\.svg$/.test(ten));
  const ketQua = await Promise.all(cacTep.map(async ten => {
    const noiDung = await tep.readFile(duongDan.join(thuMuc, ten));
    const thongTin = await sharp(noiDung).metadata();
    await sharp(noiDung).png().toFile(duongDan.join(thuMucKiemTra, ten.replace('.svg', '.png')));
    return { ten, rong: thongTin.width, cao: thongTin.height };
  }));
  console.log(JSON.stringify(ketQua));
}

KiemTraAsync().catch(loi => { console.error(loi); process.exitCode = 1; });

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import assert from 'node:assert/strict';

const thuMucHienTai = path.dirname(fileURLToPath(import.meta.url));
const gocBe = path.resolve(thuMucHienTai, '..');
const gocFe = path.resolve(gocBe, '../quanlynhanfe');

function docJson(duongDan) {
  return JSON.parse(fs.readFileSync(duongDan, 'utf8'));
}

function chuanHoaDuongDanPostman(urlRaw) {
  const boHost = urlRaw.replace('{{gatewayUrl}}', '').split('?')[0];
  return boHost
    .replaceAll('{{donTuId}}', '{id}')
    .replaceAll('{{maSuKien}}', '{maSuKien}');
}

const openApi = docJson(path.join(gocBe, 'TaiLieu-Doc/OpenAPI/nghiphep.json'));
assert.ok(typeof openApi.openapi === 'string' && openApi.openapi.startsWith('3.'), 'OpenAPI phai la ban 3.x');

const paths = openApi.paths || {};
for (const healthPath of ['/health', '/health/live', '/health/ready']) {
  assert.ok(paths[healthPath]?.get, `OpenAPI thieu GET ${healthPath}`);
}
const donTuPaths = Object.keys(paths).filter(p => p.startsWith('/api/don-tu'));
assert.ok(donTuPaths.length >= 4, `OpenAPI NghiPhep phai co it nhat 4 route nghiep vu, hien co ${donTuPaths.length}`);
console.log(`DAT OpenAPI nghiphep.json hop le (${donTuPaths.length} route /api/don-tu + 3 route health)`);

const controllerSrc = fs.readFileSync(path.join(gocBe, 'src/DichVu/NghiPhep.Api/Controllers/DonTuController.cs'), 'utf8');
const controllerMatches = [...controllerSrc.matchAll(/\[Http(Get|Post|Put|Delete)\("([^"]+)"\)\]/g)];
assert.ok(controllerMatches.length >= 8, `DonTuController phai co it nhat 8 endpoint, tim thay ${controllerMatches.length}`);
for (const [, methodRaw, routeTemplate] of controllerMatches) {
  const method = methodRaw.toLowerCase();
  const normalizedRoute = '/api/don-tu/' + routeTemplate.replace(/:guid\b/g, '');
  assert.ok(paths[normalizedRoute]?.[method], `OpenAPI thieu ${method.toUpperCase()} ${normalizedRoute} tu DonTuController.cs`);
}
console.log(`DAT DonTuController.cs (${controllerMatches.length} action) khop 100% voi OpenAPI`);

const collection = docJson(path.join(gocBe, 'TaiLieu-Doc/Postman/LuongNghiPhepThongBao.postman_collection.json'));
const items = collection.item || [];
assert.ok(items.length >= 10, `Postman collection phai co it nhat 10 request, hien co ${items.length}`);

for (const item of items) {
  assert.equal(item.protocolProfileBehavior?.disableCookies, true, `Request "${item.name}" phai tat cookie jar`);
  const testEvent = (item.event || []).find(e => e.listen === 'test');
  const scriptText = (testEvent?.script?.exec || []).join('\n');
  assert.ok(scriptText.includes('pm.test('), `Request "${item.name}" thieu khang dinh pm.test(...)`);

  const method = item.request.method.toLowerCase();
  const route = chuanHoaDuongDanPostman(item.request.url);
  if (route.startsWith('/api/don-tu')) {
    assert.ok(paths[route]?.[method], `Postman "${item.name}" goi ${method.toUpperCase()} ${route} khong co trong OpenAPI`);
  }
}
console.log(`DAT Postman LuongNghiPhepThongBao (${items.length} request) khop OpenAPI va co assertion day du`);

const feServicePath = path.join(gocFe, 'src/app/core/services/don-tu.service.ts');
if (fs.existsSync(feServicePath)) {
  const feSrc = fs.readFileSync(feServicePath, 'utf8');
  const feCalls = [...feSrc.matchAll(/this\.http\.(get|post|put|delete)[^(]*\(\s*`\$\{this\.baseUrl\}\/([^`]+)`/g)];
  assert.ok(feCalls.length >= 8, `DonTuService FE phai goi du 8 endpoint chinh, tim thay ${feCalls.length}`);
  for (const [, method, suffix] of feCalls) {
    const normalizedRoute = '/api/don-tu/' + suffix
      .replace('${id}', '{id}')
      .replace('${maSuKien}', '{maSuKien}');
    assert.ok(paths[normalizedRoute]?.[method], `FE DonTuService goi ${method.toUpperCase()} ${normalizedRoute} khong co trong OpenAPI`);
  }
  console.log(`DAT FE DonTuService (${feCalls.length} endpoint) khop 100% voi OpenAPI NghiPhep`);
}

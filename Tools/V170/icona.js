// Dibuixa la icona de Canica Volàtil (32×32 en píxel art, escalada ×16 = 512×512) i la guarda en PNG.
const fs = require('fs'), zlib = require('zlib');
const N = 32, SCALE = 16;
const px = Array.from({ length: N }, () => Array(N).fill(null));
const hex = h => [parseInt(h.slice(0, 2), 16), parseInt(h.slice(2, 4), 16), parseInt(h.slice(4, 6), 16), 255];
const set = (x, y, c) => { if (x >= 0 && y >= 0 && x < N && y < N) px[y][x] = c; };
// Ales (es dibuixa l'esquerra i s'emmirralla)
const wing = [
  '..wwww........',
  '.wwwwwww......',
  'wwwwwwwwww....',
  '.sswwwwwwww...',
  '..wwwwwwwwww..',
  '..sswwwwwwwww.',
  '....wwwwwwwww.',
  '....sswwwwwww.',
  '......sswwwww.',
];
wing.forEach((row, y) => [...row].forEach((ch, x) => {
  if (ch === '.') return;
  const c = ch === 'w' ? hex('f4f1e6') : hex('b9c3d6');
  set(x, y + 7, c); set(N - 1 - x, y + 7, c);
}));
// Canica de vidre
const cx = 15.5, cy = 17.5, r = 9.6;
for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
  const d = Math.hypot(x - cx, y - cy);
  if (d > r) continue;
  const light = Math.hypot(x - (cx - 3.4), y - (cy - 3.8));
  let c = light < 4.2 ? '5fe0f2' : light < 8.6 ? '22a6d6' : light < 12 ? '1670b0' : '104a84';
  // remolí interior
  const swirl = Math.sin((x - cx) * .55 + (y - cy) * .85) ;
  if (swirl > .72 && d < r - 1.6) c = light < 8.6 ? 'ffd35a' : 'e8932c';
  set(x, y, hex(c));
}
for (const [x, y] of [[11, 12], [12, 12], [11, 13], [12, 13], [13, 12], [11, 14]]) set(x, y, hex('ffffff'));
set(19, 23, hex('bff2ff')); set(20, 22, hex('bff2ff'));
// Contorn fosc al voltant de tot
const outline = hex('12182b');
const copy = px.map(r => r.slice());
for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
  if (copy[y][x]) continue;
  if ([[1, 0], [-1, 0], [0, 1], [0, -1]].some(([dx, dy]) => copy[y + dy] && copy[y + dy][x + dx])) px[y][x] = outline;
}
// PNG
const W = N * SCALE, raw = Buffer.alloc((W * 4 + 1) * W);
for (let y = 0; y < W; y++) for (let x = 0; x < W; x++) {
  const c = px[Math.floor(y / SCALE)][Math.floor(x / SCALE)] || [0, 0, 0, 0];
  raw.set(c, y * (W * 4 + 1) + 1 + x * 4);
}
const table = Array.from({ length: 256 }, (_, n) => { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; return c >>> 0; });
const crc = b => { let c = 0xffffffff; for (const v of b) c = table[(c ^ v) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
const chunk = (type, data) => { const len = Buffer.alloc(4); len.writeUInt32BE(data.length); const body = Buffer.concat([Buffer.from(type), data]); const sum = Buffer.alloc(4); sum.writeUInt32BE(crc(body)); return Buffer.concat([len, body, sum]); };
const head = Buffer.alloc(13); head.writeUInt32BE(W, 0); head.writeUInt32BE(W, 4); head[8] = 8; head[9] = 6;
const dir = 'C:/Users/Usuario/Documents/Unity/Canica Alpha/Builds/V162V2-worktree/Assets/Icona';
fs.mkdirSync(dir, { recursive: true });
fs.writeFileSync(dir + '/IconaCanica.png', Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', zlib.deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]));
console.log('icona creada');

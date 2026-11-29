// Cotxes vistos des de dalt (32x16 en horitzontal, partits en dos blocs; en vertical, el mateix girat)
const fs = require('fs'), crypto = require('crypto');
const { write, read } = require('./png.js');
const W = 'C:/Users/Usuario/Documents/Unity/Canica Alpha/Builds/V162V2-worktree/';
const ink = [26, 22, 34], tyre = [34, 32, 42], hub = [92, 92, 108], glass = [92, 150, 190], glassLight = [168, 214, 236], glassDark = [58, 98, 132];
const paints = {
  roig: { base: [206, 52, 52], light: [236, 94, 84], dark: [146, 30, 42] },
  blau: { base: [52, 104, 196], light: [88, 146, 232], dark: [34, 68, 136] },
  blanc: { base: [216, 220, 230], light: [246, 248, 252], dark: [160, 166, 186] },
  groc: { base: [240, 190, 36], light: [255, 220, 88], dark: [182, 134, 16] },
};
function car(color) {
  const c = paints[color], g = Array.from({ length: 16 }, () => Array(32).fill(null));
  const rect = (x0, y0, x1, y1, col) => { for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) if (g[y] && x >= 0 && x < 32) g[y][x] = col; };
  // rodes (sobreïxen un poc per dalt i per baix)
  for (const x of [5, 22]) { rect(x, 1, x + 4, 3, tyre); rect(x, 12, x + 4, 14, tyre); rect(x + 1, 1, x + 3, 1, hub); rect(x + 1, 14, x + 3, 14, hub); }
  // carrosseria amb els cantons arredonits
  rect(2, 3, 29, 12, c.base);
  rect(1, 4, 30, 11, c.base);
  rect(3, 3, 28, 3, c.light);                         // llum de dalt
  rect(3, 12, 28, 12, c.dark); rect(2, 11, 3, 11, c.dark); rect(28, 11, 30, 11, c.dark);
  // capó i maleter
  rect(24, 5, 28, 5, c.light); rect(24, 10, 28, 10, c.dark); rect(25, 7, 28, 8, c.light);
  rect(3, 5, 5, 5, c.light);
  // vidres: parabrisa (davant, a la dreta) i vidre de darrere
  rect(19, 4, 22, 11, glass); rect(19, 4, 20, 6, glassLight); g[7][19] = glassLight; rect(22, 4, 22, 11, glassDark); g[4][22] = glass; g[11][22] = glass;
  rect(7, 5, 9, 10, glassDark); rect(7, 5, 7, 7, glass);
  // sostre
  rect(10, 4, 18, 11, c.light); rect(10, 10, 18, 11, c.base); rect(10, 4, 18, 4, c.base);
  // finestretes laterals
  rect(11, 3, 17, 3, glassDark); rect(11, 12, 17, 12, ink); g[3][14] = c.base; g[12][14] = c.base;
  // espills
  rect(20, 1, 21, 2, c.dark); rect(20, 13, 21, 14, c.dark);
  // fars i pilots
  rect(30, 4, 30, 5, [255, 246, 190]); rect(30, 10, 30, 11, [255, 246, 190]); rect(1, 4, 1, 5, [255, 80, 70]); rect(1, 10, 1, 11, [255, 80, 70]);
  if (color === 'groc') { // taxi: ratlla d'escacs i cartell al sostre
    for (let x = 10; x <= 18; x++) { g[5][x] = x % 2 ? ink : [250, 250, 250]; g[10][x] = x % 2 ? [250, 250, 250] : ink; }
    rect(13, 6, 15, 9, [250, 250, 250]); rect(14, 7, 14, 8, ink);
  }
  // contorn fosc (la unió entre els dos blocs no es talla perquè es dibuixa abans de partir-lo)
  const out = g.map(r => r.slice());
  for (let y = 0; y < 16; y++) for (let x = 0; x < 32; x++)
    if (!g[y][x] && [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([dx, dy]) => g[y + dy] && g[y + dy][x + dx])) out[y][x] = ink;
  return out;
}
const rgba = p => p ? [...p, 255] : [0, 0, 0, 0];
const files = [];
for (const color of Object.keys(paints)) {
  const art = car(color);
  files.push({ name: 'Cotxe_' + color + '_esq', get: (x, y) => rgba(art[y][x]) });
  files.push({ name: 'Cotxe_' + color + '_dre', get: (x, y) => rgba(art[y][x + 16]) });
  // vertical: el morro cap amunt. (vx, vy) del dibuix 16x32 ve de la columna 31 - vy i la fila vx
  files.push({ name: 'CotxeVertical_' + color + '_cap', get: (x, y) => rgba(art[x][31 - y]) });
  files.push({ name: 'CotxeVertical_' + color + '_peus', get: (x, y) => rgba(art[x][31 - (y + 16)]) });
}
const metaModel = fs.readFileSync(W + 'Assets/Resources/Pixel/Blocs/Cataleg/Port/Contenidor_blau_esq.png.meta', 'utf8');
const src = W + 'ArtNou_v1.4/Blocs/Moderns/', dst = W + 'Assets/Resources/Pixel/Blocs/Cataleg/Moderns/';
if (!fs.existsSync(src)) throw new Error('no trobe ' + src);
fs.mkdirSync(dst, { recursive: true });
for (const f of files) {
  write(src + f.name + '.png', 16, 16, f.get);
  fs.copyFileSync(src + f.name + '.png', dst + f.name + '.png');
  const meta = dst + f.name + '.png.meta';
  if (!fs.existsSync(meta)) fs.writeFileSync(meta, metaModel.replace(/guid: \w+/, 'guid: ' + crypto.randomBytes(16).toString('hex')).replace(/Contenidor_blau_esq/g, f.name));
}
// previsualització sobre asfalt
const S = 8, cells = [];
Object.keys(paints).forEach((color, i) => {
  const a = car(color);
  cells.push({ x: 8, y: 8 + i * 17 * S, w: 32, h: 16, get: (x, y) => a[y][x] });
  cells.push({ x: 8 + 36 * S + i * 18 * S, y: 8, w: 16, h: 32, get: (x, y) => a[x][31 - y] });
});
write(__dirname + '/cotxes.png', 36 * S + 4 * 18 * S + 16, 4 * 17 * S + 16, (X, Y) => {
  for (const c of cells) { const x = Math.floor((X - c.x) / S), y = Math.floor((Y - c.y) / S); if (x >= 0 && y >= 0 && x < c.w && y < c.h) { const p = c.get(x, y); if (p) return [...p, 255]; } }
  return [86, 88, 98, 255];
});
console.log(files.length + ' blocs de cotxe');

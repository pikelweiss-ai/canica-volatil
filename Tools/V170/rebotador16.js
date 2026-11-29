// El Rebotador a 16x16: només l'arma (apunta a la dreta)
const fs = require('fs');
const { write, read } = require('./png.js');
const root = 'C:/Users/Usuario/Documents/Unity/Canica Alpha/Builds/V162V2-worktree/Assets/';
const art = [
  '................',
  '................',
  '................',
  '................',
  '...####......##.',
  '..#pppp######LL#',
  '.#pPPPPP#LLLLMM#',
  '.#PryPcP#MMMMMM#',
  '.#qPPPPP#DDDDDD#',
  '..#qqqq########.',
  '..#hG##M#.......',
  '.#hGG#.#........',
  '.#hGG##.........',
  '#hGG#...........',
  '#GGG#...........',
  '####............',
];
const colors = { '#': [24, 18, 36], p: [178, 120, 244], P: [128, 72, 200], q: [86, 44, 138], L: [208, 216, 236], M: [140, 148, 178], D: [88, 92, 120], G: [74, 56, 92], h: [118, 94, 142], r: [255, 78, 82], y: [255, 214, 56], c: [60, 220, 245] };
art.forEach((r, i) => { if (r.length !== 16) throw new Error('fila ' + i + ': ' + r.length); });
// centrat vertical: el dibuix va de la fila 4 a la 15; el puge dues files perquè el canó quede a l'altura de la mà
const lifted = art.slice(2).concat(['................', '................']);
const png = root + 'Sprites/Pixel/Armes/DiscCometa.png';
write(png, 16, 16, (x, y) => lifted[y][x] === '.' ? [0, 0, 0, 0] : [...colors[lifted[y][x]], 255]);
let meta = fs.readFileSync(png + '.meta', 'utf8').replace(/(\bwidth: )22(\r?\n\s+height: )15/g, '$116$216');
if (/width: 22\b/.test(meta)) throw new Error('queda la mida antiga a la meta');
fs.writeFileSync(png + '.meta', meta);
const im = read(png), S = 18;
write('rebotador-gran.png', 16 * S + 140, 16 * S, (X, Y) => {
  const bg = [86, 150, 70, 255];
  if (X < 16 * S) { const o = (Math.floor(Y / S) * 16 + Math.floor(X / S)) * 4; return im.px[o + 3] > 100 ? [im.px[o], im.px[o + 1], im.px[o + 2], 255] : bg; }
  const lx = X - 16 * S - 40, ly = Y - 110;
  if (lx >= 0 && ly >= 0 && lx < 64 && ly < 64) { const o = (Math.floor(ly / 4) * 16 + Math.floor(lx / 4)) * 4; if (im.px[o + 3] > 100) return [im.px[o], im.px[o + 1], im.px[o + 2], 255]; }
  return bg;
});
console.log('Rebotador 16x16 escrit');

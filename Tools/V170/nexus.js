// Nexe v2: pedestal de pedra amb vora daurada, cristall de tres puntes i fragments. Escriu NexusArt.g.cs i una vista prèvia.
const fs = require('fs');
const { write } = require('./png.js');
function canvas(W, H) {
  const g = Array.from({ length: H }, () => Array(W).fill('.'));
  return {
    W, H, g,
    set(x, y, c) { if (x >= 0 && y >= 0 && x < W && y < H) g[y][x] = c; },
    poly(pts, f) { for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const px = x + .5, py = y + .5; let inside = false; for (let i = 0, j = pts.length - 1; i < pts.length; j = i++) { const [xi, yi] = pts[i], [xj, yj] = pts[j]; if ((yi > py) !== (yj > py) && px < (xj - xi) * (py - yi) / (yj - yi) + xi) inside = !inside; } if (inside) g[y][x] = typeof f === 'function' ? f(x, y) : f; } },
    outline(c = '#') { const copy = g.map(r => r.slice()); for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (copy[y][x] === '.' && [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([dx, dy]) => copy[y + dy] && copy[y + dy][x + dx] && copy[y + dy][x + dx] !== '.' && copy[y + dy][x + dx] !== c)) g[y][x] = c; },
    rows() { return g.map(r => r.join('')); }
  };
}
// Punta de cristall facetada: cara clara a l'esquerra, mitjana al centre, fosca a la dreta
function shard(c, tipX, tipY, baseX, baseY, w, shoulder) {
  const sy = tipY + shoulder, L = baseX - w, R = baseX + w;
  c.poly([[tipX, tipY], [L - 1, sy], [L + 1, baseY], [baseX - 1, baseY + 1], [baseX - 1, sy + 3]], '2');
  c.poly([[tipX, tipY], [baseX - 1, sy + 3], [baseX - 1, baseY + 1], [baseX + w * .45, baseY], [baseX + w * .5, sy + 1]], '3');
  c.poly([[tipX, tipY], [baseX + w * .5, sy + 1], [baseX + w * .45, baseY], [R - 1, baseY], [R + 1, sy]], '4');
  c.poly([[tipX, tipY], [L - 1, sy], [L + 2, sy + 1], [tipX, tipY + 2]], '1');
}
const crystal = canvas(32, 36);
// Cada punta es dibuixa a part amb el seu contorn, i la central tapa les dels costats
const lay = args => { const part = canvas(32, 36); shard(part, ...args); part.outline(); for (let y = 0; y < 36; y++) for (let x = 0; x < 32; x++) if (part.g[y][x] !== '.') crystal.g[y][x] = part.g[y][x]; };
lay([6, 14, 7, 31, 4, 6]);     // punta xicoteta esquerra
lay([27, 10, 25, 32, 4, 7]);   // punta mitjana dreta
lay([15, 1, 16, 34, 6, 10]);   // punta central, gran i un poc torta
for (const [x, y] of [[12, 12], [12, 13], [13, 11], [12, 14], [12, 15], [13, 17], [7, 19], [7, 20], [25, 17], [14, 7]]) crystal.set(x, y, 'w');
// vetes interiors
for (let i = 0; i < 9; i++) { crystal.set(16 + (i > 4 ? 1 : 0), 16 + i, '2'); }

const base = canvas(40, 18);
base.poly([[9, 1], [31, 1], [35, 6], [5, 6]], 's');                       // plataforma
base.poly([[5, 6], [35, 6], [34, 9], [6, 9]], 'g');                       // vora daurada
base.poly([[8, 9], [32, 9], [33, 13], [7, 13]], 't');                     // fust
base.poly([[3, 13], [37, 13], [39, 17], [1, 17]], 'S');                   // peu
base.poly([[12, 2], [28, 2], [30, 4], [10, 4]], 'u');                     // llum del cristall sobre la pedra
for (let x = 7; x <= 33; x += 5) { base.set(x, 7, 'G'); base.set(x + 1, 7, 'y'); }
for (let x = 11; x <= 29; x += 6) { base.set(x, 10, '3'); base.set(x, 11, '2'); base.set(x + 1, 11, '3'); base.set(x, 12, '4'); }
for (let x = 4; x < 36; x += 7) base.set(x, 15, 't');
base.outline();

const chip = canvas(7, 11);
chip.poly([[3.5, 0], [6.5, 5], [3.5, 11], [.5, 6]], '3');
chip.poly([[3.5, 0], [.5, 6], [3, 6]], '1');
chip.poly([[3.5, 0], [6.5, 5], [3.5, 6]], '2');
chip.outline();

// Esquerdes: capa transparent damunt del cristall (es mostra segons la vida)
const cracks = [canvas(32, 36), canvas(32, 36)];
const line = (c, pts) => { for (let i = 0; i + 1 < pts.length; i++) { const [a, b] = pts[i], [d, e] = pts[i + 1]; const n = Math.max(Math.abs(d - a), Math.abs(e - b)); for (let k = 0; k <= n; k++) { const x = Math.round(a + (d - a) * k / n), y = Math.round(b + (e - b) * k / n); if (crystal.g[y] && crystal.g[y][x] && crystal.g[y][x] !== '.') { c.set(x, y, '#'); if (crystal.g[y][x + 1] && crystal.g[y][x + 1] !== '.' && crystal.g[y][x + 1] !== '#') c.set(x + 1, y, 'w'); } } } };
line(cracks[0], [[11, 14], [15, 17], [13, 21], [16, 24]]); line(cracks[0], [[24, 15], [22, 20], [25, 23]]);
line(cracks[1], [[18, 6], [15, 11], [19, 15], [17, 21], [21, 26], [18, 32]]); line(cracks[1], [[10, 20], [7, 24], [10, 28]]); line(cracks[1], [[19, 15], [23, 14]]);

const teams = [
  { 1: 'd6f3ff', 2: '7fd2ff', 3: '3b8fe8', 4: '2456b4' },
  { 1: 'ffe0da', 2: 'ff9184', 3: 'e0443f', 4: '9c2230' }];
const fixed = { '#': '12101c', w: 'ffffff', g: 'd9a63a', G: '8c6420', y: 'ffe08a', s: 'a9adbb', t: '6a6f80', S: '4a4e5e', u: 'c9ced9' };
const hex = h => [parseInt(h.slice(0, 2), 16), parseInt(h.slice(2, 4), 16), parseInt(h.slice(4), 16), 255];
const Z = 7;
write(__dirname + '/nexe.png', 2 * 60 * Z, 62 * Z, (X, Y) => {
  const t = Math.floor(X / (60 * Z)), x = Math.floor((X % (60 * Z)) / Z), y = Math.floor(Y / Z);
  const at = (c, ox, oy) => { const v = c.g[y - oy] && c.g[y - oy][x - ox]; return v && v !== '.' ? hex(teams[t][v] || fixed[v]) : null; };
  return (t === 1 ? at(cracks[0], 14, 4) || at(cracks[1], 14, 4) : null) || at(crystal, 14, 4) || at(chip, 5, 18) || at(chip, 49, 12) || at(chip, 46, 32) || at(base, 10, 40) || [46, 62, 78, 255];
});
const block = (n, c) => `    static readonly string[] ${n} =\n    {\n${c.rows().map(r => `        "${r}",`).join('\n')}\n    };\n`;
const cs = `// GENERAT per l'eina del nexe (v1.7): dibuix del nexe PvP.
public static partial class NexusArt
{
${block('Crystal', crystal)}${block('Pedestal', base)}${block('Chip', chip)}${block('CracksLight', cracks[0])}${block('CracksHeavy', cracks[1])}}
`;
fs.writeFileSync('C:/Users/Usuario/Documents/Unity/Canica Alpha/Builds/V162V2-worktree/Assets/Scripts/Pvp/NexusArt.g.cs', cs.replace(/\n/g, '\r\n'), 'utf8');
console.log('fet');

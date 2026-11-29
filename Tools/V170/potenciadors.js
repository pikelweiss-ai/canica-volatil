// Pixel art dels potenciadors a 24x24: escut daurat, espasa de foc (més mal) i llamp (velocitat), amb el mateix estil
const { write } = require('./png.js');
const N = 24;
const ink = [22, 18, 30];
const blank = () => Array.from({ length: N }, () => Array(N).fill(null));
const inPoly = (x, y, poly) => { let inside = false; for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) { const [ax, ay] = poly[i], [bx, by] = poly[j]; if ((ay > y) !== (by > y) && x < (bx - ax) * (y - ay) / (by - ay) + ax) inside = !inside; } return inside; };
const fill = (g, poly, color) => { for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) if (inPoly(x + .5, y + .5, poly)) g[y][x] = typeof color === 'function' ? color(x + .5, y + .5) : color; };
const dot = (g, x, y, c) => { if (x >= 0 && y >= 0 && x < N && y < N) g[y][x] = c; };
const outline = g => { const out = g.map(r => r.slice()); for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) if (!g[y][x] && [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([dx, dy]) => g[y + dy] && g[y + dy][x + dx])) out[y][x] = ink; return out; };

// ---------- Escut: vora d'acer, camp daurat amb dos tons, creu i brillantor
function shield() {
  const g = blank();
  const outer = [[3, 3], [12, 1.4], [21, 3], [21, 11], [18.6, 16.4], [15.4, 19.8], [12, 22.6], [8.6, 19.8], [5.4, 16.4], [3, 11]];
  const rim = [[5, 4.6], [12, 3.3], [19, 4.6], [19, 10.8], [17, 15.4], [14.4, 18.2], [12, 20.2], [9.6, 18.2], [7, 15.4], [5, 10.8]];
  const field = [[6.3, 5.8], [12, 4.8], [17.7, 5.8], [17.7, 10.6], [16, 14.6], [13.7, 17], [12, 18.5], [10.3, 17], [8, 14.6], [6.3, 10.6]];
  fill(g, outer, (x, y) => x < 12 ? (y < 9 ? [250, 252, 255] : [204, 213, 232]) : (y < 9 ? [172, 182, 208] : [124, 134, 164]));
  fill(g, rim, [150, 98, 22]);
  fill(g, field, (x, y) => x < 12 ? (y < 8 ? [255, 240, 150] : y < 13 ? [255, 214, 62] : [240, 184, 36]) : (y < 8 ? [250, 204, 58] : y < 13 ? [226, 162, 28] : [196, 128, 18]));
  fill(g, [[10.8, 6.8], [13.2, 6.8], [13.2, 9.8], [16, 9.8], [16, 12.2], [13.2, 12.2], [13.2, 16], [10.8, 16], [10.8, 12.2], [8, 12.2], [8, 9.8], [10.8, 9.8]], (x) => x < 12 ? [255, 255, 255] : [214, 226, 255]);
  [[7, 6], [8, 6], [7, 7], [7, 8], [4, 4], [5, 4], [4, 5], [4, 6]].forEach(([x, y]) => dot(g, x, y, [255, 255, 236]));
  return outline(g);
}
// ---------- Espasa de foc en diagonal: fulla roja amb fil clar, guarda daurada, puny i pom
function sword() {
  const g = blank();
  // coordenades al llarg de la diagonal: s avança cap amunt i la dreta, t és el costat
  const D = Math.SQRT1_2;
  for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
    const px = x + .5 - 12, py = 12 - (y + .5), s = (px + py) * D, t = (py - px) * D; // t>0: costat de dalt
    let c = null;
    // fulla (de s=-3.4 fins a la punta, s=13.8)
    if (s >= -3.4 && s <= 13.8) {
      const w = s < 9.5 ? 2.5 : 2.5 * (13.8 - s) / 4.3 + .15;
      if (Math.abs(t) <= w) c = Math.abs(t) < .55 ? [255, 226, 190] : t > 0 ? [255, 96, 66] : [190, 26, 40];
      if (c && t > 1.4) c = [255, 140, 90];
    }
    // guarda
    if (s >= -5.6 && s < -3.2 && Math.abs(t) <= 5.4) c = Math.abs(t) > 3.9 ? [255, 236, 130] : t > 0 ? [250, 196, 50] : [190, 128, 20];
    // puny
    if (s >= -10.4 && s < -5.6 && Math.abs(t) <= 1.35) c = (Math.floor((s + 20) / 1.25) % 2) ? [130, 78, 40] : [88, 50, 28];
    // pom
    if ((s + 11.6) ** 2 + t ** 2 <= 3.6) c = t > .3 ? [255, 226, 110] : [214, 150, 28];
    g[y][x] = c;
  }
  const o = outline(g);
  // flames soltes: es veu que és «més mal»
  const flame = [[255, 214, 70], [255, 128, 36], [226, 52, 34]];
  [[4, 6, 0], [4, 7, 1], [5, 7, 1], [4, 8, 2], [17, 14, 0], [17, 15, 1], [16, 15, 1], [17, 16, 2], [9, 2, 0], [9, 3, 1], [20, 10, 1], [21, 9, 0]].forEach(([x, y, k]) => { if (!o[y][x]) o[y][x] = flame[k]; });
  return o;
}
// ---------- Llamp: els dos costats de fora són diagonals EXACTES (un píxel per fila), igual que les bandes de color
function bolt() {
  const g = blank();
  for (let row = 2; row <= 20; row++) {
    // costat de fora esquerre: x + y constant · costat de fora dret: x + y constant
    const left = row <= 12 ? 16 - row : 11, right = row <= 8 ? 23 - row : 31 - row;
    for (let col = left; col <= right; col++) {
      const k = col + row;
      const color = row <= 8 ? (k <= 18 ? [206, 250, 255] : k <= 21 ? [86, 224, 255] : [30, 156, 226])
        : (k <= 21 ? [206, 250, 255] : k <= 27 ? [86, 224, 255] : [30, 156, 226]);
      dot(g, col - 1, row + 1, color);
    }
  }
  const o = outline(g);
  [[3, 5], [4, 5], [5, 5], [6, 5], [1, 8], [2, 8], [3, 8]].forEach(([x, y]) => { if (!o[y][x]) o[y][x] = [150, 232, 255]; });
  return o;
}
const all = { Escut: shield(), Mal: sword(), Velocitat: bolt() };
if (require.main === module) {
  const names = Object.keys(all), S = 14;
  write(__dirname + '/potenciadors.png', names.length * (N * S + 20) + 140, N * S, (X, Y) => {
    const floor = [168, 170, 176, 255], k = Math.floor(X / (N * S + 20)), lx = X % (N * S + 20);
    if (k < names.length) { if (lx >= N * S) return [255, 255, 255, 255]; const c = all[names[k]][Math.floor(Y / S)][Math.floor(lx / S)]; return c ? [...c, 255] : floor; }
    // a la mida aproximada del joc
    const sx = X - names.length * (N * S + 20) - 20, i = Math.floor(Y / 90), ly = Y % 90 - 20;
    if (sx >= 0 && sx < 72 && i < names.length && ly >= 0 && ly < 72) { const c = all[names[i]][Math.floor(ly / 3)][Math.floor(sx / 3)]; if (c) return [...c, 255]; }
    return [86, 150, 70, 255];
  });
  console.log('previsualització feta');
}
module.exports = { all, N };

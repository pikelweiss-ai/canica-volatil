// El Lean a 32x32 (mateixa mida dins del joc, el doble de detall): un got de suro alt, amb vora, anell de got doble i glaçons
const fs = require('fs');
const { read, write } = require('./png.js');
const root = 'C:/Users/Usuario/Documents/Unity/Canica Alpha/Builds/V162V2-worktree/Assets/';
const N = 32, CX = 16;
const px = Array.from({ length: N }, () => Array(N).fill(null));
const ink = [31, 28, 38];
const foam = { shine: [255, 255, 255], light: [247, 248, 253], base: [232, 234, 243], mid: [208, 212, 227], shade: [176, 181, 203], dark: [141, 146, 173] };
const inE = (x, y, cy, rx, ry) => ((x - CX) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1;
// volum d'un cilindre: llum des de l'esquerra
const side = (u, lift = 0) => {
  const steps = [[-.82, 'mid'], [-.68, 'base'], [-.42, 'shine'], [-.2, 'light'], [.28, 'base'], [.58, 'mid'], [.82, 'shade'], [9, 'dark']];
  const order = ['shine', 'light', 'base', 'mid', 'shade', 'dark'];
  const name = steps.find(s => u <= s[0])[1];
  return foam[order[Math.max(0, Math.min(5, order.indexOf(name) - lift))]];
};
const TOP = 7, RX = 10.9, RY = 4.6, LIP = 2.1;
const half = y => 9.4 + (6.4 - 9.4) * Math.min(1, Math.max(0, (y - 9) / 19));
for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
  const X = x + .5, Y = y + .5;
  let color = null;
  // cos
  const hw = half(Y);
  if ((Y >= TOP && Y <= 28 && Math.abs(X - CX) <= hw) || (Y > 28 && inE(X, Y, 28, 6.4, 2.2))) {
    const u = (X - CX) / hw, curve = 2.2 * Math.sqrt(Math.max(0, 1 - u * u));
    color = side(u);
    const underLip = Y - (TOP + LIP + RY * Math.sqrt(Math.max(0, 1 - ((X - CX) / RX) ** 2)));
    if (underLip > 0 && underLip <= 1.1) color = Math.abs(u) > .6 ? foam.dark : foam.shade;
    if (Y > 28.4) color = Math.abs(u) > .55 ? foam.shade : foam.mid;
  }
  // anell del got doble (sobreïx un poc del cos)
  {
    const wide = half(Y) + .8, u = (X - CX) / wide;
    if (Math.abs(u) <= 1) {
      const at = Y - 2.4 * Math.sqrt(1 - u * u);
      if (at > 13.4 && at <= 15.5) color = side(u, 1);
      else if (at > 15.5 && at <= 16.6 && color) color = Math.abs(u) > .6 ? foam.dark : foam.shade;
    }
  }
  // vora gruixuda de dalt
  const lip = inE(X, Y, TOP, RX, RY) || inE(X, Y, TOP + LIP, RX, RY) || (Y >= TOP && Y <= TOP + LIP && Math.abs(X - CX) <= RX);
  if (lip) color = side((X - CX) / RX, 1);
  if (inE(X, Y, TOP, RX, RY)) color = Y < TOP ? foam.light : foam.shine;
  // boca: paret de dins al fons i el líquid
  if (inE(X, Y, TOP, 9.7, 3.8)) {
    color = foam.shade;
    if (inE(X, Y, TOP + .7, 9.8, 3.55)) {
      color = [122, 30, 160];
      if (Y < TOP - 1.2) color = [78, 16, 110];
      else if (((X - CX + 2) / 7) ** 2 + ((Y - TOP - 1.8) / 1.5) ** 2 <= 1) color = [160, 50, 200];
    }
  }
  px[y][x] = color;
}
const stamp = (ox, oy, rows, colors) => rows.forEach((r, j) => [...r].forEach((c, i) => { if (c !== ' ') px[oy + j][ox + i] = colors[c]; }));
const ice = { W: [250, 244, 255], L: [214, 192, 250], M: [164, 126, 228], D: [118, 62, 178], h: [214, 130, 242] };
stamp(10, 5, [' WW ', 'WLLM', 'LLMM', ' DD '], ice);
stamp(18, 7, ['WWL', 'LMM', ' D '], ice);
stamp(12, 9, ['hhh'], ice);     // reflexos del líquid
stamp(17, 5, ['hh'], ice);
stamp(21, 6, ['h'], ice);
// contorn fosc al voltant de tot el got
const out = px.map(r => r.slice());
for (let y = 0; y < N; y++) for (let x = 0; x < N; x++)
  if (!px[y][x] && [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([dx, dy]) => px[y + dy] && px[y + dy][x + dx])) out[y][x] = ink;

const png = root + 'Sprites/Pixel/Items/Lean.png';
write(png, N, N, (x, y) => out[y][x] ? [...out[y][x], 255] : [0, 0, 0, 0]);
const meta = fs.readFileSync(png + '.meta', 'utf8')
  .replace('spritePixelsToUnits: 16', 'spritePixelsToUnits: 44')
  .replace(/(name: Lean_0\r?\n\s+rect:\r?\n\s+serializedVersion: 2\r?\n\s+x: 0\r?\n\s+y: 0\r?\n\s+width: )\d+(\r?\n\s+height: )\d+/, (a, b, c) => b + N + c + N);
if (!/spritePixelsToUnits: 44/.test(meta) || !/width: 32\r?\n\s+height: 32/.test(meta)) throw new Error('meta no actualitzada');
fs.writeFileSync(png + '.meta', meta);

// Vista: gran, i al costat de les altres cures a la mateixa mida que al joc
const others = ['Poma', 'PocioVida'].map(n => read(root + 'Sprites/Pixel/Items/' + n + '.png'));
const lean = read(png), all = [others[0], others[1], lean];
const S = 12, W = 32 * S + 24 + 3 * 100, H = 32 * S;
write('lean-gran.png', W, H, (X, Y) => {
  const green = [86, 150, 70, 255];
  if (X < 32 * S) { const o = (Math.floor(Y / S) * 32 + Math.floor(X / S)) * 4; return lean.px[o + 3] > 100 ? [lean.px[o], lean.px[o + 1], lean.px[o + 2], 255] : green; }
  const rx = X - 32 * S - 24; if (rx < 0) return [255, 255, 255, 255];
  const k = Math.floor(rx / 100), lx = rx % 100 - 18, ly = Y - 160, im = all[k];
  if (lx >= 0 && lx < 64 && ly >= 0 && ly < 64) { const o = (Math.floor(ly * im.H / 64) * im.W + Math.floor(lx * im.W / 64)) * 4; if (im.px[o + 3] > 100) return [im.px[o], im.px[o + 1], im.px[o + 2], 255]; }
  return green;
});
console.log('Lean 32x32 escrit');

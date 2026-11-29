// Cura nova de qualitat Especial (verda): el Batut verd. Dibuix propi 32x32 i el seu asset
const fs = require('fs'), crypto = require('crypto');
const { write, read } = require('./png.js');
const root = 'C:/Users/Usuario/Documents/Unity/Canica Alpha/Builds/V162V2-worktree/Assets/';
const N = 32, ink = [26, 30, 28];
const g = Array.from({ length: N }, () => Array(N).fill(null));
const set = (x, y, c) => { if (x >= 0 && y >= 0 && x < N && y < N) g[y][x] = c; };
const rect = (x0, y0, x1, y1, c) => { for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) set(x, y, c); };
// canya inclinada amb ratlles
for (let k = 0; k <= 12; k++) { const x = 17 + Math.round(k * .55), y = 13 - k; rect(x, y, x + 2, y, Math.floor(k / 2) % 2 ? [250, 250, 250] : [236, 70, 90]); }
// got de vidre ample per dalt i estret per baix, ple de batut verd
for (let y = 10; y <= 29; y++) {
  const half = Math.round(9.2 - (y - 10) * .17), left = 16 - half, right = 15 + half;
  for (let x = left; x <= right; x++) {
    const u = (x + .5 - 16) / half;
    let c = u < -.7 ? [96, 190, 70] : u < -.35 ? [168, 236, 96] : u < .35 ? [112, 208, 74] : u < .72 ? [74, 168, 56] : [46, 122, 44];
    if (y <= 11) c = u < -.5 ? [214, 240, 226] : u < .5 ? [190, 226, 212] : [150, 190, 180]; // vora de vidre
    if (y >= 28) c = u < -.4 ? [186, 216, 206] : [132, 170, 162];                            // cul del got
    set(x, y, c);
  }
}
// escuma clara dalt del batut i bombolles
for (let x = 8; x <= 23; x++) { const y = 12 + (Math.sin(x * .9) > .3 ? 1 : 0); set(x, 12, [214, 252, 160]); if (y === 13) set(x, 13, [190, 244, 130]); }
for (const [x, y] of [[11, 17], [12, 17], [19, 21], [13, 24], [20, 15], [18, 26]]) set(x, y, [208, 250, 156]);
// reflex del vidre
rect(10, 14, 10, 22, [226, 252, 214]); rect(11, 24, 11, 25, [226, 252, 214]);
// rodanxa de llima a la vora
const lx = 8, ly = 10;
for (let y = -5; y <= 5; y++) for (let x = -5; x <= 5; x++) {
  const d = Math.sqrt(x * x + y * y); if (d > 5.2) continue;
  let c = d > 4.1 ? [70, 150, 40] : d > 3.4 ? [236, 250, 190] : [176, 226, 74];
  if (d <= 3.4 && (Math.abs(x) < .6 || Math.abs(y) < .6 || Math.abs(Math.abs(x) - Math.abs(y)) < .6)) c = [236, 250, 190];
  set(lx + x, ly + y, c);
}
const out = g.map(r => r.slice());
for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) if (!g[y][x] && [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([dx, dy]) => g[y + dy] && g[y + dy][x + dx])) out[y][x] = ink;

const items = root + 'Sprites/Pixel/Items/';
write(items + 'BatutVerd.png', N, N, (x, y) => out[y][x] ? [...out[y][x], 255] : [0, 0, 0, 0]);
const guidOf = f => fs.existsSync(f) ? fs.readFileSync(f, 'utf8').match(/guid: (\w+)/)[1] : crypto.randomBytes(16).toString('hex');
const pngGuid = guidOf(items + 'BatutVerd.png.meta');
fs.writeFileSync(items + 'BatutVerd.png.meta', fs.readFileSync(items + 'Lean.png.meta', 'utf8').replace(/guid: \w+/, 'guid: ' + pngGuid).replace(/Lean_0/g, 'BatutVerd_0'));
// rarity 4 = PocComu, que al joc es diu «Especial» (verd)
const lean = fs.readFileSync(root + 'Resources/Items/Lean.asset', 'utf8');
fs.writeFileSync(root + 'Resources/Items/BatutVerd.asset', lean.replace('m_Name: Lean', 'm_Name: BatutVerd').replace('itemName: Lean', 'itemName: Batut verd')
  .replace(/icon: \{.*\}/, 'icon: {fileID: 21300000, guid: ' + pngGuid + ', type: 3}').replace('rarity: 2', 'rarity: 4')
  .replace('speedMultiplier: 1.3', 'speedMultiplier: 1').replace('speedSeconds: 5', 'speedSeconds: 0\n  regenAmount: 1\n  regenDelay: 3'));
const meta = root + 'Resources/Items/BatutVerd.asset.meta';
const assetGuid = guidOf(meta);
fs.writeFileSync(meta, fs.readFileSync(root + 'Resources/Items/Lean.asset.meta', 'utf8').replace(/guid: \w+/, 'guid: ' + assetGuid));

// previsualització al costat de la poma, el Lean i la poció
const all = ['Poma', 'BatutVerd', 'Bena', 'Lean', 'PocioVida'].map(n => read(items + n + '.png'));
const S = 11, W = 32 * S + 40 + all.length * 90;
write(__dirname + '/batut.png', W, 32 * S, (X, Y) => {
  const floor = [150, 112, 72, 255];
  if (X < 32 * S) { const p = out[Math.floor(Y / S)][Math.floor(X / S)]; return p ? [...p, 255] : floor; }
  const rx = X - 32 * S - 40; if (rx < 0) return [255, 255, 255, 255];
  const im = all[Math.floor(rx / 90)]; if (!im) return floor;
  const lx2 = rx % 90 - 13, ly2 = Y - 140;
  if (lx2 >= 0 && ly2 >= 0 && lx2 < 64 && ly2 < 64) { const o = (Math.floor(ly2 * im.H / 64) * im.W + Math.floor(lx2 * im.W / 64)) * 4; if (im.px[o + 3] > 100) return [im.px[o], im.px[o + 1], im.px[o + 2], 255]; }
  return floor;
});
console.log('Batut verd creat');

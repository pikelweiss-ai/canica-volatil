// Genera els barrets nous a doble resolució (la canica = 32×32 px) i una vista prèvia damunt la canica original.
const fs = require('fs');
const { read, write } = require('./png.js');
const S = 32;

function canvas(W, H, fx, fy) {
  const g = Array.from({ length: H }, () => Array(W).fill('.'));
  return {
    W, H, fx, fy, g,
    // coordenades de la canica (0..31); poden eixir-se'n
    set(x, y, c) { const X = x + fx, Y = y + fy; if (X >= 0 && Y >= 0 && X < W && Y < H) g[Y][X] = c; },
    get(x, y) { const X = x + fx, Y = y + fy; return (X >= 0 && Y >= 0 && X < W && Y < H) ? g[Y][X] : '.'; },
    outline(c = '#') {
      const copy = g.map(r => r.slice());
      for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
        if (copy[y][x] !== '.') continue;
        if ([[1, 0], [-1, 0], [0, 1], [0, -1]].some(([dx, dy]) => copy[y + dy] && copy[y + dy][x + dx] && copy[y + dy][x + dx] !== '.' && copy[y + dy][x + dx] !== c)) g[y][x] = c;
      }
    },
    rows() { return g.map(r => r.join('')); }
  };
}
const inEllipse = (x, y, cx, cy, rx, ry) => ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1;

// ---------------------------------------------------------------- Turban (mocador estampat + gorro negre)
function turban() {
  const c = canvas(46, 58, 7, 9);
  // Estampat repetit: motius foscos menuts en files obliqües sobre gris clar
  const print = (x, y, shade) => {
    const row = Math.floor((y + 60 + Math.floor(x / 5)) / 3);
    const u = (x + 60 + (row % 2) * 2) % 4, v = (y + 60 + Math.floor(x / 5)) % 3;
    const motif = v < 2 && (u === 0 || (u === 1 && v === 0));
    if (shade === 2) return motif ? 'D' : 'm';      // plec en ombra
    if (shade === 0) return motif ? 'm' : 'w';      // llum
    return motif ? 'd' : 'l';
  };
  // Obertura de la cara: ulls i boca a la vista
  const face = (x, y) => inEllipse(x, y, 15.5, 14.4, 12.6, 14);
  // Caputxa: de dalt del cap fins als muscles, un poc més ampla per l'esquerra, com cau la tela
  const hood = (x, y) => inEllipse(x, y, 15.2, 13.6, 19.6, 19.4) || inEllipse(x, y, 13, 24, 19, 11);
  for (let y = -9; y < 43; y++) for (let x = -7; x < 39; x++) {
    if (!hood(x, y) || face(x, y) || y > 31) continue;
    let shade = 1;
    const ring = Math.hypot((x - 15.5) / 12.6, (y - 14.4) / 14);
    if (ring < 1.16) shade = 0;                                   // vora de la caputxa, amb llum
    else if (ring < 1.27) shade = 2;                              // ombra davall la vora
    else if (x > 28 || (x < 0 && y > 12)) shade = 2;
    if (Math.abs((x + y * .55) - 4) < 1 && y < 22) shade = 2;     // plec de l'esquerra
    if (Math.abs((x - y * .35) - 27) < 1 && y > 2) shade = 2;     // plec de la dreta
    c.set(x, y, print(x, y, shade));
  }
  // Gorro negre de punt davall la caputxa (mai tapa els ulls, que comencen a la fila 8)
  for (let y = 0; y <= 6; y++) for (let x = 0; x < 32; x++) {
    if (!face(x, y) || y > 6) continue;
    c.set(x, y, y >= 5 ? (x % 2 ? 'k' : 'K') : (x % 3 === 0 ? 'K' : 'k'));
  }
  for (let x = 0; x < 32; x++) if (face(x, 7)) c.set(x, 7, '#');
  // Volta del mocador al coll: tapa la barbeta en diagonal
  for (let y = 22; y < 37; y++) for (let x = -5; x < 37; x++) {
    const top = 25.6 + Math.sin(x * .16 + .4) * 1.6 + Math.max(0, Math.abs(x - 16) - 9) * -.55;
    if (y < top || !inEllipse(x, y, 15.8, 25.5, 19.8, 10.6)) continue;
    let shade = 1;
    if (y - top < 1.6) shade = 0;
    const fold1 = 28.4 + (x - 8) * .22, fold2 = 33 - (x - 6) * .16;
    if (Math.abs(y - fold1) < .8 || Math.abs(y - fold2) < .8) shade = 2;
    if (Math.abs(y - fold1 - 1.5) < .7) shade = 0;
    c.set(x, y, print(x + 2, y + 1, shade));
  }
  for (let x = -5; x < 37; x++) {   // línia fosca damunt la volta, perquè es separe de la cara
    const top = Math.ceil(25.6 + Math.sin(x * .16 + .4) * 1.6 + Math.max(0, Math.abs(x - 16) - 9) * -.55);
    if (inEllipse(x, top, 15.8, 25.5, 19.8, 10.6) && face(x, top - 1)) c.set(x, top - 1, '#');
  }
  // Punta que penja, amb serrells
  for (let y = 31; y <= 44; y++) {
    const left = Math.round(5 - (y - 31) * .25), right = Math.round(16 + (y - 31) * .1);
    for (let x = left; x <= right; x++) {
      let shade = 1;
      if (x === left + 1 || Math.abs(x - (11 - (y - 31) * .2)) < .8) shade = 2;
      if (Math.abs(x - (8 - (y - 31) * .2)) < .8) shade = 0;
      c.set(x, y, print(x - 1, y + 2, shade));
    }
    c.set(left - 1, y, '#'); c.set(right + 1, y, '#');
  }
  for (let x = 3; x <= 17; x++) if (x % 2) { c.set(x, 45, 'l'); c.set(x, 46, x % 4 === 1 ? 'l' : 'm'); c.set(x, 47, x % 4 === 1 ? 'm' : '.'); }
  c.outline();
  return c;
}

// ---------------------------------------------------------------- Copa amb trenes (més gran)
function braids() {
  const c = canvas(48, 56, 8, 20);
  // Copa alta
  for (let y = -18; y <= 1; y++) for (let x = 5; x <= 26; x++) {
    let col = 'k';
    if (x >= 8 && x <= 10) col = 'K';
    if (x >= 23) col = 'Q';
    if (y === -18) col = 'K';
    if (y >= -4 && y <= -1) col = y === -4 ? 'R' : 'r';
    c.set(x, y, col);
  }
  // Ala ampla (sobreix dos píxels per banda) recolzada damunt el cap
  for (let y = 2; y <= 5; y++) for (let x = -4; x <= 35; x++) {
    if ((y === 2 || y === 5) && (x < -2 || x > 33)) continue;
    c.set(x, y, y === 2 ? 'K' : y === 5 ? 'Q' : 'k');
  }
  // Trenes: nusos alternats que baixen pels costats, amb anella i borla daurades
  const braid = (left) => {
    for (let y = 6; y <= 31; y++) {
      const sway = y > 22 ? Math.round((y - 22) * .18) : 0;
      const x0 = left < 16 ? left - sway : left + sway;
      const phase = (y - 6) % 5;
      for (let dx = 0; dx < 5; dx++) {
        if ((phase === 4) && (dx === 0 || dx === 4)) continue;         // estretiment entre nusos
        const half = Math.floor((y - 6) / 5) % 2;
        const diagonal = half ? dx - phase : (4 - dx) - phase;
        c.set(x0 + dx, y, diagonal > 1 ? 'i' : diagonal < -1 ? 'H' : 'h');
      }
    }
    const x0 = left < 16 ? left - 2 : left + 2;
    for (let dx = 0; dx < 5; dx++) { c.set(x0 + dx, 32, 'y'); c.set(x0 + dx, 33, 'Y'); }
    for (let dx = 1; dx < 4; dx++) { c.set(x0 + dx, 34, 'h'); c.set(x0 + dx, 35, dx === 2 ? 'h' : 'H'); }
  };
  braid(-4); braid(31);
  c.outline();
  return c;
}

const ink = {
  '.': null, '#': '141018', w: 'f2f2f4', l: 'cdccd2', m: '9b9aa4', d: '55535e', D: '38363f',
  k: '1f1d26', K: '46434f', Q: '15131b', r: 'd93844', R: 'f2626b', h: '7a4c2c', H: '4a2c1a', i: 'a56c40', y: 'ffd35a', Y: 'c98a24'
};
const rgba = h => h ? [parseInt(h.slice(0, 2), 16), parseInt(h.slice(2, 4), 16), parseInt(h.slice(4), 16), 255] : [0, 0, 0, 0];

const out = { turban: turban(), braids: braids() };
// Vista prèvia ×10 damunt la canica original, una al costat de l'altra
const marble = read('C:/Users/Usuario/Documents/Unity/Canica Alpha/Builds/V162V2-worktree/Assets/Sprites/pixil-frame-0.png');
const mp = (x, y) => { const i = ((y * 4 + 2) * marble.W + (x * 4 + 2)) * 4; return [...marble.px.slice(i, i + 4)]; };
const list = Object.values(out), Z = 10, cellW = 56, cellH = 66;
write(__dirname + '/barrets.png', cellW * Z * list.length, cellH * Z, (X, Y) => {
  const n = Math.floor(X / (cellW * Z)), c = list[n];
  const ax = Math.floor((X % (cellW * Z)) / Z) - 4, ay = Math.floor(Y / Z) - 3;
  if (ax >= 0 && ay >= 0 && ax < c.W && ay < c.H && c.g[ay][ax] !== '.') return rgba(ink[c.g[ay][ax]]);
  const x = ax - c.fx, y = ay - c.fy;
  if (x >= 0 && y >= 0 && x < S && y < S) { const p = mp(x, y); if (p[3] > 128) return p; }
  return [38, 58, 74, 255];
});
fs.writeFileSync(__dirname + '/barrets.json', JSON.stringify(Object.fromEntries(Object.entries(out).map(([k, c]) => [k, { rows: c.rows(), fx: c.fx, fy: c.fy }]))));
console.log('fet');

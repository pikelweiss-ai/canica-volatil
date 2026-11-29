// Eina de mapes PvP v2: temes, mapes dibuixats a mà (mig mapa + simetria) o compostos, i comprovacions estrictes.
const fs = require('fs'), path = require('path');
const { blocks, read, write } = require('./blocks.js');
const N = n => 'Natura/' + n, T = n => 'Terres/' + n, PA = n => 'Parets/' + n, PO = n => 'Port/' + n, TR = n => 'Troncs/' + n, V = n => 'Vegetacio/' + n, OB = n => 'Objectes/' + n, LAB = n => 'Laboratori/' + n, ESC = n => 'Escola/' + n;
const need = id => { if (!blocks[id]) throw new Error('Bloc inexistent: ' + id); return id; };
const isBush = id => id && id.startsWith('Vegetacio/Seto');
const isWater = id => /Aigua/.test(id);

const flowers = [V('Flor_margarida'), V('Flor_mata_mixta'), V('Flor_lliri_blau'), V('Flor_rosa')];
const grass = { floor: N('Gespa_1'), patch: [N('Gespa_trevols'), N('Gespa_alta')], speck: [N('Gespa_flors_margarides'), N('Gespa_flors_grogues'), N('Gespa_flors_blaves')] };
const themes = {
  bosc: { ...grass, path: T('Terra'), indoor: T('Parquet'), base: T('Rajola_blava'), wall: PA('Castell_blocs'), wall2: [N('Fulles_verd')], bush: [V('Seto_verd'), V('Seto_dens')], props: [TR('Roca_musgo'), TR('Soca'), TR('Roca_gran')], water: N('Aigua_profunda'), bridge: T('Parquet'), decor: flowers, decorRate: .035 },
  mines: { floor: T('Terra'), patch: [T('Grava')], speck: [], path: T('Parquet'), indoor: T('Formigo_fosc'), base: T('Rajola_blava'), wall: PA('Castell_fosc'), wall2: [N('Roca_cova_gran'), N('Roca_cova_gran'), N('Roca_cova_1'), N('Roca_cova_1'), N('Mineral_ametista')], bush: [V('Seto_lila')], props: [N('Mineral_diamant'), N('Mineral_ametista'), PO('Barril_centre'), PO('Caixa_fusta_centre')], water: N('Aigua_nit'), bridge: T('Parquet'), decor: [], decorRate: 0 },
  tundra: { floor: T('Neu_1'), patch: [T('Neu_2')], speck: [T('Neu_pisada')], path: T('Neu_pisada'), indoor: T('Parquet'), base: T('Rajola_blava'), wall: PA('Castell_blocs'), wall2: [N('Gel_glacera'), N('Gel_glacera'), N('Gel_trencat')], bush: [V('Seto_neu')], props: [TR('Roca_gran'), TR('Soca'), PO('Caixa_fusta_centre')], water: N('Aigua_fosca'), bridge: T('Parquet'), decor: [], decorRate: 0 },
  volca: { floor: T('Formigo_fosc'), patch: [T('Asfalt')], speck: [], path: T('Grava'), indoor: T('Rajola_negra'), base: T('Rajola_blava'), wall: PA('Castell_fosc'), wall2: [N('Roca_cova_magma'), N('Roca_cova_magma'), N('Roca_cova_marro')], bush: [V('Seto_tardor')], props: [TR('Roca_gran'), N('Mineral_robi'), N('Mineral_carbo')], water: N('Aigua_nit'), bridge: T('Parquet'), decor: [], decorRate: 0 },
  fabrica: { floor: T('Formigo'), patch: [T('Formigo_fosc')], speck: [], path: T('Rajola_franja_groga'), indoor: T('Rajola_blanca'), base: T('Rajola_blava'), wall: PA('Totxo_blanc'), wall2: [LAB('Cuba_verda'), LAB('Cuba_blava')], bush: [V('Seto_alt')], props: [PO('Barril_centre'), PO('Caixa_fusta_centre'), PO('Contenidor_verd_mig')], water: N('Aigua_profunda'), bridge: T('Parquet'), decor: [], decorRate: 0 },
  castells: { ...grass, path: T('Vorera'), indoor: T('Marbre'), base: T('Rajola_blava'), wall: PA('Castell_blocs'), wall2: [N('Fulles_verd')], bush: [V('Seto_flors_blanques'), V('Seto_flors_roses')], props: [TR('Roca_gran'), PO('Barril_centre'), TR('Soca')], water: N('Aigua_profunda'), bridge: T('Parquet'), decor: [V('Flor_rosa'), V('Flor_tulipa_vermella'), V('Flor_tulipa_groga')], decorRate: .04 },
  moll: { floor: T('Vorera'), patch: [T('Formigo')], speck: [], path: T('Parquet'), indoor: T('Parquet'), base: T('Rajola_blava'), wall: PA('Paret_fusta_vertical'), wall2: [PA('Paret_roig_fosc')], bush: [V('Seto_alt')], props: [PO('Barril_centre'), PO('Caixa_fusta_centre'), PO('Caixa_peix_centre'), PO('Corda_enrotllada_centre')], water: N('Aigua_fosca'), bridge: T('Parquet'), decor: [], decorRate: 0 },
  escola: { floor: T('Parquet'), patch: [], speck: [], path: T('Rajola_blanca'), indoor: T('Escacs'), base: T('Rajola_blava'), wall: PA('Totxo_vermell'), wall2: [ESC('Prestatge_llibres')], bush: [V('Seto_verd')], props: [ESC('Pupitre_marro_centre'), ESC('Pupitre_verd_centre'), ESC('Taula_classe_marro_centre')], water: N('Aigua_profunda'), bridge: T('Parquet'), decor: [], decorRate: 0 },
  temple: { floor: T('Sorra'), patch: [N('Gespa_seca')], speck: [], path: T('Terra'), indoor: T('Marbre'), base: T('Rajola_blava'), wall: PA('Castell_blocs'), wall2: [PA('Totxo_vermell')], bush: [V('Seto_tardor')], props: [TR('Cactus'), TR('Roca_gran'), PO('Caixa_fusta_centre')], water: N('Aigua_profunda'), bridge: T('Parquet'), decor: [], decorRate: 0 },
  barri: { floor: T('Vorera'), patch: [T('Formigo')], speck: [], path: T('Asfalt'), indoor: T('Parquet'), base: T('Rajola_blava'), wall: PA('Totxo_vermell'), wall2: [PA('Totxo_blanc')], bush: [V('Seto_verd')], props: [PO('Contenidor_verd_mig'), PO('Caixa_fusta_centre'), OB('Taula_blanca'), PO('Barril_centre')], water: N('Aigua_profunda'), bridge: T('Passos_vianants'), decor: [], decorRate: 0 },
};
const redSwap = { [T('Rajola_blava')]: T('Catifa_vermella'), [PA('Teulada_blava')]: PA('Teulada_vermella'), [PO('Contenidor_blau_mig')]: PO('Contenidor_roig_mig') };

class MapB {
  constructor(name, mode, theme, w, h, sym, seed) {
    Object.assign(this, { name, mode, theme: themes[theme], w, h, sym, s: seed || 7, info: '' });
    this.g = Array.from({ length: h }, () => Array(w).fill(this.theme.floor));
    this.o = Array.from({ length: h }, () => Array(w).fill(null));
    this.keep = Array.from({ length: h }, () => Array(w).fill(false));
    this.marks = { nexus: null, flag: null, spawns: [], items: [], chests: [] }; // items: [x, y, tipus] 0 cura 1 velocitat 2 mal 3 escut
  }
  rnd() { this.s = (this.s * 1103515245 + 12345) % 2147483648; return this.s / 2147483648; }
  pick(l) { return l[Math.floor(this.rnd() * l.length)]; }
  in(x, y) { return x >= 0 && y >= 0 && x < this.w && y < this.h; }
  ground(x, y, id) { if (this.in(x, y)) this.g[y][x] = need(id); }
  obj(x, y, id) { if (this.in(x, y)) this.o[y][x] = id ? need(id) : null; }
  rect(x0, y0, x1, y1, f) { for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) if (this.in(x, y)) f(x, y); }
  floor(x0, y0, x1, y1, id) { this.rect(x0, y0, x1, y1, (x, y) => this.ground(x, y, id)); }
  fill(x0, y0, x1, y1, id) { this.rect(x0, y0, x1, y1, (x, y) => this.obj(x, y, id)); }
  frame(x0, y0, x1, y1, id) { this.rect(x0, y0, x1, y1, (x, y) => { if (x === x0 || x === x1 || y === y0 || y === y1) this.obj(x, y, id); }); }
  clear(x0, y0, x1, y1) { this.rect(x0, y0, x1, y1, (x, y) => { this.o[y][x] = null; this.keep[y][x] = true; }); }
  reserve(x0, y0, x1, y1) { this.rect(x0, y0, x1, y1, (x, y) => this.keep[y][taken(x)] = true); }
  ellipse(cx, cy, rx, ry, f, wob = 0) { this.rect(Math.floor(cx - rx - 2), Math.floor(cy - ry - 2), Math.ceil(cx + rx + 2), Math.ceil(cy + ry + 2), (x, y) => { if (((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1 + (wob ? (this.rnd() - .5) * wob : 0)) f(x, y); }); }
  path(pts, width, id) { for (let i = 0; i + 1 < pts.length; i++) { const [ax, ay] = pts[i], [bx, by] = pts[i + 1], n = Math.max(Math.abs(bx - ax), Math.abs(by - ay), 1); for (let k = 0; k <= n; k++) { const x = Math.round(ax + (bx - ax) * k / n), y = Math.round(ay + (by - ay) * k / n); this.rect(x, y, x + width - 1, y + width - 1, (px, py) => { this.g[py][px] = need(id); this.o[py][px] = null; this.keep[py][px] = true; }); } } }
  free(x, y) { return this.in(x, y) && !this.keep[y][x] && !this.o[y][x] && !isWater(this.g[y][x]); }
  scatter(x0, y0, x1, y1, count, ids, ok = () => true) { let n = 0; for (let t = 0; t < count * 40 && n < count; t++) { const x = x0 + Math.floor(this.rnd() * (x1 - x0 + 1)), y = y0 + Math.floor(this.rnd() * (y1 - y0 + 1)); if (!this.free(x, y) || !ok(x, y)) continue; this.o[y][x] = need(this.pick(ids)); n++; } }
  clumps(list, ids, wob = .5) { for (const [cx, cy, rx, ry] of list) this.ellipse(cx, cy, rx, ry, (x, y) => { if (this.in(x, y) && !this.keep[y][x] && !isWater(this.g[y][x])) this.o[y][x] = need(this.pick(ids)); }, wob); }
  bushes(list) { this.clumps(list, this.theme.bush, .6); }
  house(x0, y0, x1, y1, wall, floor, doors, inside = []) { this.floor(x0, y0, x1, y1, floor); this.rect(x0, y0, x1, y1, (x, y) => { this.o[y][x] = null; this.keep[y][x] = true; }); this.frame(x0, y0, x1, y1, wall); for (const [dx, dy] of doors) { this.o[dy][dx] = null; for (const [ox, oy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) if (this.in(dx + ox, dy + oy)) { const X = dx + ox, Y = dy + oy; if (X < x0 || X > x1 || Y < y0 || Y > y1) { this.o[Y][X] = null; this.keep[Y][X] = true; } } } for (const [ix, iy, id] of inside) this.obj(ix, iy, id); }
  chest(x, y, rarity) { this.o[y][x] = null; this.keep[y][x] = true; this.marks.chests.push([x, y, rarity]); }
  item(x, y, type) { this.o[y][x] = null; this.keep[y][x] = true; this.marks.items.push([x, y, type]); }
  // Detall del terra: taques arrodonides d'una variant, motes soltes i flors
  texture() {
    const t = this.theme;
    for (let i = 0; i < (this.w * this.h) / 55 && t.patch.length; i++) { const cx = this.rnd() * this.w, cy = this.rnd() * this.h, id = this.pick(t.patch); this.ellipse(cx, cy, 1 + this.rnd() * 2.2, .8 + this.rnd() * 1.6, (x, y) => { if (this.in(x, y) && this.g[y][x] === t.floor) this.g[y][x] = id; }, .7); }
    for (let y = 0; y < this.h; y++) for (let x = 0; x < this.w; x++) {
      if (this.g[y][x] === t.floor && t.speck.length && this.rnd() < .05) this.g[y][x] = this.pick(t.speck);
      if (!this.o[y][x] && !this.keep[y][x] && this.g[y][x] === t.floor && this.rnd() < t.decorRate) this.o[y][x] = this.pick(t.decor);
    }
  }
  // Copia la meitat esquerra a la dreta (mirall o mitja volta)
  symmetrize() {
    const other = (x, y) => this.sym === 'rot' ? [this.w - 1 - x, this.h - 1 - y] : [this.w - 1 - x, y];
    for (let y = 0; y < this.h; y++) for (let x = 0; x < this.w / 2; x++) { const [X, Y] = other(x, y); this.g[Y][X] = redSwap[this.g[y][x]] || this.g[y][x]; this.o[Y][X] = this.o[y][x] ? (redSwap[this.o[y][x]] || this.o[y][x]) : null; }
    this.other = other;
  }
}
function taken(x) { return x; }

// ---------------------------------------------------------------- mapa dibuixat a mà (mig mapa)
// # muralla  % paret del tema  o objecte  " matoll (amaga)  ~ aigua  = pont  . terra  , camí  : interior  b base
// N nexe  F bandera  S eixida  + cura  v velocitat  d mal  e escut
function drawn(name, mode, theme, sym, seed, info, art) {
  const rows = art.trim().split('\n').map(r => r.trim());
  const half = rows[0].length, h = rows.length;
  rows.forEach((r, i) => { if (r.length !== half) throw new Error(`${name}: la fila ${i} fa ${r.length} i n'esperava ${half}: ${r}`); });
  const m = new MapB(name, mode, theme, half * 2, h, sym, seed); m.info = info;
  const t = m.theme, floors = { '.': t.floor, ',': t.path, ':': t.indoor, b: t.base, '=': t.bridge, '~': t.water };
  const under = (x, y) => { // el terra davall d'un objecte o marca: el dels veïns
    const count = {};
    for (const [dx, dy] of [[-1, 0], [1, 0], [0, -1], [0, 1]]) { const c = rows[y + dy] && rows[y + dy][x + dx]; if (c && floors[c] && c !== '~') count[c] = (count[c] || 0) + 1; }
    const best = Object.entries(count).sort((a, b) => b[1] - a[1])[0];
    return best ? floors[best[0]] : t.floor;
  };
  for (let y = 0; y < h; y++) for (let x = 0; x < half; x++) {
    const c = rows[y][x];
    if (floors[c]) { m.g[y][x] = floors[c]; if (c !== '.') m.keep[y][x] = true; continue; }
    m.g[y][x] = under(x, y);
    if (c === '#') m.o[y][x] = t.wall;
    else if (c === '%') m.o[y][x] = m.pick(t.wall2);
    else if (c === '"') m.o[y][x] = t.bush[(x + y) % t.bush.length];
    else if (c === 'o') m.o[y][x] = m.pick(t.props);
    else if (c === 'f') m.o[y][x] = m.pick(t.decor.length ? t.decor : flowers);
    else {
      m.keep[y][x] = true;
      if (c === 'N') m.marks.nexus = [x, y];
      else if (c === 'F') m.marks.flag = [x, y];
      else if (c === 'S') m.marks.spawns.push([x, y]);
      else if ('+vde'.includes(c)) m.marks.items.push([x, y, '+vde'.indexOf(c)]);
      else throw new Error(`${name}: símbol desconegut «${c}» a ${x},${y}`);
    }
  }
  m.texture();
  m.symmetrize();
  teamChests(m);
  teamHeals(m);
  return m;
}

// Si el dibuix no té cap «+», se'n posen dos per bàndol (un a dalt i un a baix), entre 7 i 18 passos de la base.
function teamHeals(m) {
  if (m.marks.items.some(i => i[2] === 0)) return;
  const solid = (x, y) => !m.in(x, y) || (m.o[y][x] && !blocks[m.o[y][x]].passable) || isWater(m.g[y][x]);
  const dist = new Map(), queue = [];
  for (const [x, y] of m.marks.spawns) { dist.set(x + ',' + y, 0); queue.push([x, y]); }
  while (queue.length) {
    const [x, y] = queue.shift();
    for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
      const X = x + dx, Y = y + dy, k = X + ',' + Y;
      if (!solid(X, Y) && !dist.has(k)) { dist.set(k, dist.get(x + ',' + y) + 1); queue.push([X, Y]); }
    }
  }
  const busy = [m.marks.nexus, m.marks.flag, ...m.marks.spawns, ...m.marks.items, ...m.marks.chests].filter(Boolean);
  const options = [];
  for (let y = 1; y < m.h - 1; y++) for (let x = 1; x < m.w / 2 - 2; x++) {
    const d = dist.get(x + ',' + y);
    if (solid(x, y) || m.o[y][x] || d === undefined || d < 7 || d > 18 || m.g[y][x] === m.theme.base) continue;
    const near = Math.min(...busy.map(p => Math.abs(p[0] - x) + Math.abs(p[1] - y)));
    if (near < 3) continue;
    options.push({ x, y, score: Math.min(near, 8) + Math.abs(y - (m.h - 1) / 2) * .6 - Math.abs(d - 12) * .3 });
  }
  options.sort((a, b) => b.score - a.score);
  for (const half of [o => o.y < m.h / 2, o => o.y >= m.h / 2]) {
    const spot = options.find(half);
    if (!spot) throw new Error(m.name + ': no trobe lloc per a les cures');
    m.item(spot.x, spot.y, 0);
  }
}

// Quatre cofres als mapes d'equips (dos per bàndol, reflectits): en racons, lluny de la base i prop de matolls.
// Val la pena explorar els flancs. Mai en un pas estret: un cofre no pot tallar cap camí.
function teamChests(m) {
  const solid = (x, y) => !m.in(x, y) || (m.o[y][x] && !blocks[m.o[y][x]].passable) || isWater(m.g[y][x]);
  const dist = new Map(), queue = [];
  for (const [x, y] of m.marks.spawns) { dist.set(x + ',' + y, 0); queue.push([x, y]); }
  while (queue.length) {
    const [x, y] = queue.shift();
    for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
      const X = x + dx, Y = y + dy, k = X + ',' + Y;
      if (!solid(X, Y) && !dist.has(k)) { dist.set(k, dist.get(x + ',' + y) + 1); queue.push([X, Y]); }
    }
  }
  const marks = [m.marks.nexus, m.marks.flag, ...m.marks.spawns, ...m.marks.items].filter(Boolean);
  const ring = [[-1, -1], [0, -1], [1, -1], [1, 0], [1, 1], [0, 1], [-1, 1], [-1, 0]];
  const options = [];
  for (let y = 1; y < m.h - 1; y++) for (let x = 1; x < m.w / 2 - 3; x++) {
    if (solid(x, y) || m.o[y][x] || !dist.has(x + ',' + y) || m.g[y][x] === m.theme.base) continue;
    if (marks.some(p => Math.abs(p[0] - x) + Math.abs(p[1] - y) < 4)) continue;
    const around = ring.map(([dx, dy]) => !solid(x + dx, y + dy));
    const arcs = around.filter((free, i) => free && !around[(i + 7) % 8]).length; // 1 = no és un pas
    const closed = around.filter(free => !free).length;
    if (arcs !== 1 || closed < 2) continue;
    let bush = 0;
    for (let dy = -2; dy <= 2; dy++) for (let dx = -2; dx <= 2; dx++) if (m.in(x + dx, y + dy) && isBush(m.o[y + dy][x + dx])) bush++;
    options.push({ x, y, score: Math.min(dist.get(x + ',' + y), 22) * 1.2 + Math.min(bush, 8) + closed * 1.5 });
  }
  options.sort((a, b) => b.score - a.score);
  const first = options.find(o => o.y < m.h / 2);
  const second = options.find(o => o.y >= m.h / 2 && (!first || Math.abs(o.y - first.y) + Math.abs(o.x - first.x) > 8));
  const chosen = [first, second].filter(Boolean).sort((a, b) => b.score - a.score);
  if (chosen.length < 2) throw new Error(m.name + ': no trobe dos llocs per als cofres');
  chosen.forEach((c, i) => {
    const rarity = i === 0 ? 'Epic' : 'Rar';
    m.chest(c.x, c.y, rarity);
    const [X, Y] = m.other(c.x, c.y);
    m.chest(X, Y, rarity);
  });
}

// ---------------------------------------------------------------- comprovacions
function check(m) {
  const errors = [];
  const other = m.other || ((x, y) => [x, y]);
  m.red = { nexus: m.marks.nexus && other(...m.marks.nexus), flag: m.marks.flag && other(...m.marks.flag), spawns: m.sym === 'none' ? [] : m.marks.spawns.map(p => other(...p)) };
  m.items = m.sym === 'none' ? m.marks.items : m.marks.items.flatMap(([x, y, k]) => [[x, y, k], [...other(x, y), k]]);
  m.items = m.items.filter((a, i) => m.items.findIndex(b => b[0] === a[0] && b[1] === a[1]) === i);
  for (let y = 0; y < m.h; y++) for (let x = 0; x < m.w; x++) {
    const g = m.g[y][x], o = m.o[y][x];
    if (!blocks[g].passable) errors.push(`terra sòlid ${g} a ${x},${y}`);
    if (o && isWater(g)) { m.o[y][x] = null; }
  }
  const shopCells = new Set((m.marks.merchants || []).flatMap(([x, y]) => [x + ',' + y, x + ',' + (y + 1)]));
  const walk = (x, y, blocked) => m.in(x, y) && !shopCells.has(x + ',' + y) && !(m.o[y][x] && !blocks[m.o[y][x]].passable) && !isWater(m.g[y][x]) && !(blocked && blocked.has(x + ',' + y));
  const route = (from, to, blocked) => { const prev = new Map([[from.join(), null]]), q = [from]; while (q.length) { const [x, y] = q.shift(); if (x === to[0] && y === to[1]) { const path = []; let k = to.join(); while (k) { path.push(k.split(',').map(Number)); k = prev.get(k); } return path; } for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const X = x + dx, Y = y + dy, k = X + ',' + Y; if (!prev.has(k) && (walk(X, Y, blocked) || (X === to[0] && Y === to[1]))) { prev.set(k, [x, y].join()); q.push([X, Y]); } } } return null; };
  const start = m.marks.spawns[0];
  const targets = [...m.marks.spawns, ...m.red.spawns, ...m.items.map(i => [i[0], i[1]]), ...m.marks.chests.map(c => [c[0], c[1]]), m.marks.nexus, m.red.nexus, m.marks.flag, m.red.flag].filter(Boolean);
  for (const [x, y] of targets) if (!walk(x, y)) errors.push(`marca damunt d'obstacle o aigua a ${x},${y}`);
  for (const p of targets) if (!route(start, p)) errors.push(`inaccessible ${p.join()}`);
  // Rutes diferents fins a l'objectiu rival: en trobar-ne una es tapa el seu tram central i se'n busca una altra
  m.routes = 0;
  const goal = m.red.nexus || m.red.flag;
  if (goal) {
    const home = m.marks.nexus || m.marks.flag, blocked = new Set();
    for (let n = 0; n < 5; n++) {
      const path = route(home, goal, blocked);
      if (!path) break;
      m.routes++;
      for (const [x, y] of path) if (x > m.w * .3 && x < m.w * .7) for (let dx = -1; dx <= 1; dx++) for (let dy = -1; dy <= 1; dy++) blocked.add((x + dx) + ',' + (y + dy));
    }
    if (m.routes < 2) errors.push('només hi ha una ruta cap a la base rival');
  }
  let bushes = 0, solid = 0, open = 0;
  for (let y = 0; y < m.h; y++) for (let x = 0; x < m.w; x++) { if (isBush(m.o[y][x])) bushes++; if (walk(x, y)) open++; else solid++; }
  m.stats = { bushes, open, solid };
  return errors;
}

// ---------------------------------------------------------------- imatge (previsualització i miniatura del joc)
const assets = path.resolve(__dirname, '../../Assets');
const cache = {}; const img = id => cache[id] || (cache[id] = id === 'Terres/Rajola_blava' ? read(path.join(assets, 'Resources/Pixel/PvpTerres/CatifaBlava.png')) : blocks[id].file ? read(blocks[id].file) : null);
const original = read(path.join(assets, 'Sprites/auia new 2.png'));
const covers = {};
const cover = id => { if (covers[id] === undefined) { const im = img(id); let n = 0; for (let i = 3; i < im.px.length; i += 4) if (im.px[i] > 100) n++; covers[id] = n / (im.W * im.H); } return covers[id]; };
const fullWall = (m, x, y) => m.in(x, y) && !!m.o[y][x] && !blocks[m.o[y][x]].passable && cover(m.o[y][x]) >= .9;
function render(m, file, S, withMarks) {
  const marks = [];
  const blue = [90, 170, 255], red = [255, 90, 80];
  if (m.marks.nexus) marks.push([...m.marks.nexus, blue, 2], [...m.red.nexus, red, 2]);
  if (m.marks.flag) marks.push([...m.marks.flag, blue, 2], [...m.red.flag, red, 2]);
  if (withMarks) {
    for (const [x, y] of m.marks.merchants || []) marks.push([x, y, [255, 140, 220], 1.4]);
    for (const c of m.marks.chests) marks.push([c[0], c[1], { Comu: [210, 210, 210], Rar: [80, 140, 255], Epic: [180, 90, 255], Llegendari: [255, 190, 40] }[c[2]], 0]);
    for (const [x, y, k] of m.items) marks.push([x, y, [[80, 255, 120], [80, 230, 255], [255, 120, 60], [255, 230, 90]][k], 0]);
  }
  write(file, m.w * S, m.h * S, (X, Y) => {
    const x = Math.floor(X / S), y = Math.floor(Y / S), lx = (X % S) / S, ly = (Y % S) / S;
    for (const [mx, my, col, size] of marks) { const r = size ? .95 : .3; const dx = Math.abs((X + .5) / S - mx - .5), dy = Math.abs((Y + .5) / S - my - .5); if (dx + dy <= r) return dx + dy > r - .18 ? [12, 10, 18, 255] : [...col, 255]; }
    let out = [30, 30, 40, 255];
    const wetAt = (X, Y) => m.in(X, Y) && isWater(m.g[Y][X]);
    if (wetAt(x, y) && !m.o[y][x]) {
      const px = Math.floor(lx * 16), py = Math.floor(ly * 16);
      const edge = (!wetAt(x - 1, y) && px < 2) || (!wetAt(x + 1, y) && px > 13) || (!wetAt(x, y - 1) && py < 2) || (!wetAt(x, y + 1) && py > 13);
      if (edge) return [8, 8, 12, 255];
      const o = (Math.floor(ly * original.H) * original.W + Math.floor(lx * original.W)) * 4;
      return [original.px[o], original.px[o + 1], original.px[o + 2], 255];
    }
    if (fullWall(m, x, y)) {
      const px = Math.floor(lx * S), py = Math.floor(ly * S), line = Math.max(1, Math.round(S / 14));
      const edge = (!fullWall(m, x - 1, y) && px < line) || (!fullWall(m, x + 1, y) && px >= S - line) || (!fullWall(m, x, y - 1) && py < line) || (!fullWall(m, x, y + 1) && py >= S - line);
      if (edge) return [14, 12, 20, 255];
    }
    if (m.o[y][x] === 'Moderns/Paret_supermercat') {
      const px = Math.floor(lx * 16), py = Math.floor(ly * 16);
      const dx = Math.max(7 - px, px - 8), dy = Math.max(7 - py, py - 8);
      const hasWall = (i, j) => m.in(i, j) && m.o[j][i] === 'Moderns/Paret_supermercat';
      let distance = Math.max(dx, dy);
      if (hasWall(x, y + (py < 8 ? -1 : 1))) distance = Math.min(distance, dx);
      if (hasWall(x + (px < 8 ? -1 : 1), y)) distance = Math.min(distance, dy);
      return distance === 0 ? [96, 161, 93, 255] : distance === 1 ? [44, 111, 66, 255]
        : distance === 2 ? [181, 195, 147, 255] : [236, 226, 200, 255];
    }
    for (const id of [m.g[y][x], m.o[y][x]]) { if (!id) continue; const im = img(id); if (!im) continue; const o = (Math.floor(ly * im.H) * im.W + Math.floor(lx * im.W)) * 4; if (im.px[o + 3] > 100) out = [im.px[o], im.px[o + 1], im.px[o + 2], 255]; }
    return out;
  });
}
// La vora del mapa sempre és una paret: si no, es pot eixir al buit. Si ja ho és, no es toca; si no, s'hi afig un
// anell al voltant (així no canvia res del mapa) i es mouen totes les marques una casella.
function border(m) {
  const solidWall = id => !!id && !blocks[id].passable && cover(id) >= .9;
  let closed = true;
  for (let y = 0; y < m.h; y++) for (let x = 0; x < m.w; x++) if ((x === 0 || y === 0 || x === m.w - 1 || y === m.h - 1) && !solidWall(m.o[y][x])) closed = false;
  if (closed) return m;
  const named = { "L'illa": N('Roca_cova_gran') };
  const walls = { bosc: N('Fulles_verd'), mines: N('Roca_cova_gran'), tundra: N('Gel_glacera'), volca: N('Roca_cova_magma'), fabrica: PA('Totxo_blanc'), castells: PA('Castell_blocs'), moll: PA('Paret_fusta_vertical'), escola: PA('Totxo_vermell'), temple: PA('Castell_blocs'), barri: PA('Totxo_vermell') };
  const key = Object.keys(themes).find(k => themes[k] === m.theme);
  const wall = need(named[m.name] || walls[key] || PA('Castell_blocs'));
  const pad = (grid, edge) => [Array(m.w + 2).fill(edge), ...grid.map(r => [edge, ...r, edge]), Array(m.w + 2).fill(edge)];
  m.g = pad(m.g, m.theme.floor); m.o = pad(m.o, wall); m.keep = pad(m.keep, true);
  m.w += 2; m.h += 2;
  const move = p => p && (p[0]++, p[1]++, p);
  const seen = new Set();
  for (const p of [m.marks.nexus, m.marks.flag, ...m.marks.spawns, ...m.marks.items, ...m.marks.chests]) if (p && !seen.has(p)) { seen.add(p); move(p); }
  return m;
}
// Mercaders (amb el taulell davall) i màquines expenedores, arrambats a alguna cosa i sense tallar cap pas.
// Es proven els millors llocs un a un: el que deixa el mapa passant totes les comprovacions, es queda.
function addShops(m) {
  m.marks.merchants = [];
  const solid = (x, y) => !m.in(x, y) || (m.o[y][x] && !blocks[m.o[y][x]].passable) || isWater(m.g[y][x]);
  const marked = () => [m.marks.nexus, m.marks.flag, ...m.marks.spawns, ...m.marks.items, ...m.marks.chests, ...m.marks.merchants].filter(Boolean);
  const team = m.sym !== 'none';
  const mirror = (x, y) => m.other(x, y);
  const free = (x, y) => m.in(x, y) && !solid(x, y) && !m.o[y][x] && m.g[y][x] !== m.theme.base && !marked().some(p => p[0] === x && p[1] === y);
  const farFrom = (x, y, list, d) => list.every(p => Math.abs(p[0] - x) + Math.abs(p[1] - y) >= d);
  const distances = () => {
    const dist = new Map(), queue = [];
    for (const [x, y] of m.marks.spawns) { dist.set(x + ',' + y, 0); queue.push([x, y]); }
    while (queue.length) { const [x, y] = queue.shift(); for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const X = x + dx, Y = y + dy; if (!solid(X, Y) && !dist.has(X + ',' + Y)) { dist.set(X + ',' + Y, dist.get(x + ',' + y) + 1); queue.push([X, Y]); } } }
    return dist;
  };
  function place(kind, count, near, far, spread) {
    const dist = distances(), options = [];
    const maxX = team ? m.w / 2 - 3 : m.w - 3;
    for (let y = 2; y < m.h - 3; y++) for (let x = 2; x < maxX; x++) {
      const d = dist.get(x + ',' + y);
      if (!free(x, y) || d === undefined || (team && (d < near || d > far))) continue;
      if (kind === 'merchant' && !free(x, y + 1)) continue;
      if (team && kind === 'merchant') { const [X, Y] = mirror(x, y); if (!free(X, Y) || !free(X, Y + 1) || Math.abs(X - x) < 4) continue; }
      if (team && kind === 'vending') { const [X, Y] = mirror(x, y); if (!free(X, Y)) continue; }
      if (!farFrom(x, y, marked(), 3)) continue;
      const backed = (solid(x, y - 1) ? 6 : 0) + (solid(x - 1, y) ? 2 : 0) + (solid(x + 1, y) ? 2 : 0);
      if (!backed) continue; // sempre arrambat a alguna cosa
      options.push({ x, y, score: backed + m.rnd() * (team ? 3 : 8) - (team ? Math.abs(d - (near + far) / 2) * .4 : 0) });
    }
    options.sort((a, b) => b.score - a.score);
    const chosen = [];
    for (const o of options) {
      if (chosen.length >= count) break;
      if (!farFrom(o.x, o.y, chosen.map(c => [c.x, c.y]), spread)) continue;
      const spots = team ? [[o.x, o.y], mirror(o.x, o.y)] : [[o.x, o.y]];
      const saved = spots.map(([x, y]) => m.o[y][x]);
      if (kind === 'merchant') for (const s of spots) m.marks.merchants.push(s.slice());
      else for (const [x, y] of spots) m.o[y][x] = need('Objectes/Maquina_vending');
      if (check(m).length) {
        if (kind === 'merchant') m.marks.merchants.splice(m.marks.merchants.length - spots.length, spots.length);
        else spots.forEach(([x, y], i) => { m.o[y][x] = saved[i]; });
        continue;
      }
      for (const [x, y] of spots) { m.keep[y][x] = true; if (kind === 'merchant') m.keep[y + 1][x] = true; }
      chosen.push(o);
    }
    if (chosen.length < count) throw new Error(m.name + ': només he trobat ' + chosen.length + ' llocs per a ' + kind);
  }
  if (team) { place('merchant', 1, 5, 14, 8); place('vending', 1, 6, 18, 6); }
  else { place('merchant', 3, 0, 999, 18); place('vending', 3, 0, 999, 14); }
  return m;
}

module.exports = { addShops, border, MapB, drawn, check, render, themes, blocks, N, T, PA, PO, TR, V, OB, LAB, ESC, isBush };

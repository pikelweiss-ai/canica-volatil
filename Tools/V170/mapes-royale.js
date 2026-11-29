// 5 mapes de battle royale (compostos). Els cofres bons, als llocs apartats o exposats.
const { MapB, themes, N, T, PA, PO, TR, V, OB, LAB, ESC } = require('./mapkit.js');
const maps = [];
function royale(name, theme, size, seed, info) { const m = new MapB(name, 'BattleRoyale', theme, size, size, 'none', seed); m.info = info; return m; }
const onFloor = m => (x, y) => m.g[y][x] === m.theme.floor || m.theme.patch.includes(m.g[y][x]);
// Adorns i amagatalls a tot el mapa: només on no hi ha res reservat
function dress(m, area, bushGroups, props, propList, flowersCount, flowerList) {
  const [x0, y0, x1, y1] = area;
  for (let i = 0, made = 0; made < bushGroups && i < bushGroups * 30; i++) {
    const cx = x0 + Math.floor(m.rnd() * (x1 - x0)), cy = y0 + Math.floor(m.rnd() * (y1 - y0));
    if (!m.free(cx, cy) || !onFloor(m)(cx, cy)) continue;
    m.ellipse(cx, cy, 1 + m.rnd() * 1.6, .8 + m.rnd() * 1.2, (x, y) => { if (m.free(x, y) && onFloor(m)(x, y)) m.o[y][x] = m.theme.bush[(x + y) % m.theme.bush.length]; }, .5);
    made++;
  }
  if (props) m.scatter(x0, y0, x1, y1, props, propList, onFloor(m));
  if (flowersCount) m.scatter(x0, y0, x1, y1, flowersCount, flowerList, onFloor(m));
}
// Llig els cofres i objectes d'una llista curta: "x,y,R x,y,E"
const R = { C: 'Comu', R: 'Rar', E: 'Epic', L: 'Llegendari' };
const chests = (m, s) => s.split(' ').forEach(t => { const [x, y, r] = t.split(','); m.chest(+x, +y, R[r]); });
const items = (m, s) => s.split(' ').forEach(t => { const [x, y, k] = t.split(','); m.item(+x, +y, +k); });
const spawns = (m, s) => { m.marks.spawns = s.split(' ').map(t => t.split(',').map(Number)); for (const [x, y] of m.marks.spawns) m.clear(x - 1, y - 1, x + 1, y + 1); };

// ============================================================= 1 · L'illa
{
  const m = royale("L'illa", 'bosc', 56, 53, 'Poble, llac, granja, bosc i runes en una illa. La platja és ràpida però descoberta.');
  m.floor(0, 0, 55, 55, N('Aigua_profunda'));
  m.ellipse(27.5, 27.5, 26, 25.5, (x, y) => m.ground(x, y, T('Sorra')), .08);
  m.ellipse(27.5, 27.5, 23.5, 23, (x, y) => m.ground(x, y, N('Gespa_1')), .1);
  m.floor(23, 23, 32, 32, T('Vorera')); m.clear(23, 23, 32, 32);
  m.frame(26, 26, 29, 29, PA('Castell_blocs')); m.floor(27, 27, 28, 28, N('Aigua_nit')); m.clear(27, 26, 28, 26);
  for (const [a, b] of [[[27, 23], [27, 13]], [[27, 32], [27, 43]], [[23, 27], [12, 27]], [[32, 27], [43, 27]], [[18, 27], [18, 20]], [[38, 27], [38, 36]]]) m.path([a, b], 2, T('Terra'));
  const roofs = [PA('Totxo_blanc'), PA('Totxo_vermell'), PA('Paret_fusta_vertical')];
  [[15, 18, 21, 23, [[18, 23], [21, 20]]], [34, 17, 41, 23, [[34, 20], [38, 23]]], [14, 31, 22, 37, [[22, 34], [18, 31]]], [34, 33, 40, 38, [[34, 35], [37, 33]]], [20, 10, 25, 14, [[25, 12], [22, 14]]], [31, 42, 37, 46, [[31, 44], [34, 42]]]]
    .forEach(([x0, y0, x1, y1, doors], i) => { m.house(x0, y0, x1, y1, roofs[i % 3], i % 2 ? T('Parquet') : T('Parquet'), doors, [[x0 + 1, y0 + 1, PO('Barril_centre')], [x1 - 1, y1 - 1, PO('Caixa_fusta_centre')]]); m.chest(x1 - 1, y0 + 1, i % 3 === 0 ? 'Rar' : 'Comu'); });
  // bosc espés del nord-est amb senderes
  m.clumps([[39, 10, 4, 3], [45, 17, 3, 3.4], [33, 7, 2.6, 2], [47, 23, 2, 2.4]], [N('Fulles_verd')]);
  m.path([[31, 13], [38, 13], [41, 14]], 2, T('Terra')); m.clear(40, 9, 43, 12);
  // granja
  m.floor(9, 38, 19, 46, T('Terra')); for (let y = 38; y <= 46; y += 2) for (let x = 9; x <= 19; x++) m.ground(x, y, N('Gespa_seca'));
  for (const [x, y] of [[10, 39], [11, 39], [12, 39], [16, 41], [17, 41], [10, 43], [14, 45], [15, 45], [18, 39], [18, 40]]) m.obj(x, y, PA('Bala_palla'));
  m.reserve; m.rect(9, 38, 19, 46, (x, y) => m.keep[y][x] = true);
  // llac amb embarcador
  m.ellipse(13, 13, 4.6, 3.6, (x, y) => { m.ground(x, y, N('Aigua_profunda')); m.o[y][x] = null; m.keep[y][x] = true; }, .15);
  m.floor(13, 13, 19, 13, T('Parquet')); m.clear(13, 13, 19, 13);
  // runes amb dos entrades
  for (const [x0, y0, x1, y1] of [[40, 41, 46, 41], [40, 41, 40, 44], [40, 47, 43, 47], [46, 44, 46, 47]]) m.fill(x0, y0, x1, y1, PA('Castell_fosc'));
  m.clear(42, 43, 44, 45);
  chests(m, '43,44,E 13,13,E 14,42,R 42,10,L 10,27,C 45,28,C 27,8,C 28,48,C 24,24,R 31,31,C 8,34,C 48,34,R 25,39,C 33,15,C');
  items(m, '25,21,0 12,27,1 43,27,0 27,43,3 27,13,2 41,14,1 12,44,0 43,45,3');
  dress(m, [6, 6, 49, 49], 42, 34, [TR('Roca_gran'), TR('Soca'), TR('Tronc_caigut'), TR('Roca_musgo')], 60, [V('Flor_margarida'), V('Flor_mata_mixta'), V('Flor_gira_sol')]);
  spawns(m, '47,27 8,27 28,49 28,6 42,37 11,20 22,45 38,6');
  maps.push(m);
}
// ============================================================= 2 · Poble del desert
{
  const m = royale('Poble del desert', 'temple', 54, 67, 'Carrerons d\'adob al voltant d\'un oasi. El tresor és al mig, a la vista de tots.');
  m.floor(0, 0, 53, 53, T('Sorra')); m.frame(0, 0, 53, 53, PA('Totxo_vermell')); m.frame(1, 1, 52, 52, PA('Paret_roig_fosc'));
  m.path([[3, 26], [49, 26]], 2, T('Terra')); m.path([[26, 3], [26, 49]], 2, T('Terra'));
  m.ellipse(26.5, 26.5, 9, 8, (x, y) => { m.ground(x, y, N('Gespa_seca')); m.o[y][x] = null; }, .12);
  m.ellipse(26.5, 26.5, 5, 4, (x, y) => { m.ground(x, y, N('Aigua_profunda')); m.keep[y][x] = true; }, .1);
  m.floor(26, 21, 27, 32, T('Parquet')); m.floor(25, 25, 28, 28, T('Vorera')); m.clear(26, 21, 27, 32); m.clear(25, 25, 28, 28);
  for (const [x, y] of [[20, 23], [21, 31], [33, 22], [32, 31], [22, 20], [31, 33]]) m.obj(x, y, TR('Falguera'));
  const walls = [PA('Totxo_blanc'), PA('Totxo_vermell')];
  [[6, 6, 13, 12, [[13, 9], [9, 12]]], [17, 5, 23, 11, [[20, 11], [17, 8]]], [33, 6, 40, 13, [[33, 9], [37, 13]]], [43, 15, 49, 22, [[43, 18], [46, 22]]], [5, 16, 11, 23, [[11, 19], [8, 16]]], [5, 32, 12, 38, [[12, 35], [8, 38]]], [14, 40, 21, 47, [[18, 40], [21, 44]]], [32, 40, 39, 46, [[32, 43], [36, 40]]], [42, 33, 49, 39, [[42, 36], [46, 33]]], [42, 43, 49, 49, [[42, 46]]]]
    .forEach(([x0, y0, x1, y1, doors], i) => { m.house(x0, y0, x1, y1, walls[i % 2], i % 3 === 0 ? T('Rajola_blanca') : T('Parquet'), doors, [[x0 + 1, y1 - 1, PO('Barril_centre')], [x0 + 3, y0 + 3, i % 2 ? walls[0] : walls[1]]]); m.chest(x1 - 1, y0 + 1, i % 4 === 0 ? 'Rar' : 'Comu'); });
  // mercat: parades en ziga-zaga que tallen la vista
  for (const [x, y] of [[15, 15], [18, 18], [14, 20], [34, 17], [37, 20], [15, 33], [18, 36], [34, 34], [37, 31], [29, 15], [22, 38]]) { m.fill(x, y, x + 1, y, PA('Teulada_vermella')); m.obj(x + 2, y, PO('Caixa_fusta_centre')); }
  for (const [x0, y0, x1, y1] of [[22, 43, 22, 49], [31, 43, 31, 49], [22, 49, 31, 49], [22, 43, 24, 43], [29, 43, 31, 43]]) m.fill(x0, y0, x1, y1, PA('Castell_blocs'));
  m.floor(23, 44, 30, 48, T('Marbre')); m.rect(22, 43, 31, 49, (x, y) => m.keep[y][x] = true);
  chests(m, '26,26,L 26,46,E 26,5,E 4,27,R 49,28,R 15,27,C 37,24,C 12,49,C 49,5,R 4,49,C');
  items(m, '18,26,1 35,26,3 26,14,0 26,38,2 10,46,0 45,9,1');
  dress(m, [3, 3, 50, 50], 26, 70, [TR('Cactus'), TR('Cactus'), TR('Roca_gran'), PO('Caixa_fusta_centre')], 0, []);
  spawns(m, '49,25 4,25 26,50 27,3 40,29 14,4 4,43 44,4');
  maps.push(m);
}
// ============================================================= 3 · La ciutat (inspirada en la referència)
{
  const m = royale('La ciutat', 'barri', 56, 83, 'Carrers amb vehicles, locals amb interiors, aparcament i parc. Moltes portes i cantonades.');
  m.floor(0, 0, 55, 55, T('Vorera')); m.frame(0, 0, 55, 55, PA('Totxo_vermell'));
  const road = (x0, y0, x1, y1) => { m.floor(x0, y0, x1, y1, T('Asfalt')); m.clear(x0, y0, x1, y1); };
  road(2, 18, 53, 21); road(2, 36, 53, 39); road(18, 2, 21, 53); road(37, 2, 40, 53);
  for (let i = 3; i < 53; i += 1) { if (!(i >= 18 && i <= 21) && !(i >= 37 && i <= 40)) { m.ground(i, 19, T('Asfalt_linia')); m.ground(i, 37, T('Asfalt_linia')); } }
  for (const x of [17, 22, 36, 41]) { m.floor(x, 18, x, 21, T('Passos_vianants')); m.floor(x, 36, x, 39, T('Passos_vianants')); }
  // Cotxes de veritat: als carrers verticals i a l'aparcament van en vertical
  const car = (x, y, color) => {
    const paint = color === 'verd' ? ((x + y) % 2 ? 'blanc' : 'groc') : color;
    const upright = (x >= 18 && x <= 21) || (x >= 37 && x <= 40) || (y >= 42 && x >= 24 && x <= 34);
    if (upright) { m.obj(x, y, 'Moderns/CotxeVertical_' + paint + '_cap'); m.obj(x, y + 1, 'Moderns/CotxeVertical_' + paint + '_peus'); m.keep[y][x] = m.keep[y + 1][x] = true; }
    else { m.obj(x, y, 'Moderns/Cotxe_' + paint + '_esq'); m.obj(x + 1, y, 'Moderns/Cotxe_' + paint + '_dre'); m.keep[y][x] = m.keep[y][x + 1] = true; }
  };
  for (const [x, y, c] of [[6, 20, 'blau'], [13, 18, 'verd'], [27, 20, 'roig'], [32, 18, 'blau'], [46, 20, 'verd'], [9, 36, 'roig'], [25, 38, 'blau'], [33, 36, 'verd'], [48, 38, 'roig'], [18, 9, 'blau'], [20, 29, 'roig'], [39, 11, 'verd'], [37, 47, 'blau'], [18, 45, 'verd']]) car(x, y, c);
  const shop = (x0, y0, x1, y1, wall, floor, doors, kind) => {
    m.house(x0, y0, x1, y1, wall, floor, doors);
    if (kind === 'bar') for (let y = y0 + 2; y < y1 - 1; y += 3) for (let x = x0 + 2; x < x1 - 1; x += 3) m.obj(x, y, OB('Taula_blanca'));
    if (kind === 'super') for (let x = x0 + 2; x < x1 - 1; x += 3) m.fill(x, y0 + 2, x, y1 - 3, [OB('Estanteria_fruita'), OB('Estanteria_llaunes'), OB('Estanteria_begudes')][x % 3]);
    if (kind === 'casa') { const mx = Math.floor((x0 + x1) / 2); m.fill(mx, y0 + 1, mx, y1 - 3, wall); }
    if (kind === 'oficina') { const my = Math.floor((y0 + y1) / 2); m.fill(x0 + 2, my, x1 - 3, my, wall); }
  };
  shop(4, 4, 15, 15, PA('Totxo_vermell'), T('Parquet'), [[15, 9], [9, 15], [4, 11]], 'bar');
  shop(24, 4, 34, 14, PA('Totxo_blanc'), T('Rajola_supermercat'), [[24, 12], [34, 7], [29, 14]], 'super');
  shop(43, 4, 51, 15, PA('Paret_roig_fosc'), T('Parquet'), [[43, 8], [47, 15]], 'casa');
  shop(4, 24, 14, 33, PA('Paret_roig_fosc'), T('Escacs'), [[9, 24], [14, 29], [9, 33]], 'oficina');
  shop(43, 24, 52, 33, PA('Totxo_blanc'), T('Rajola_blanca'), [[43, 28], [47, 24], [47, 33]], 'bar');
  shop(4, 42, 14, 52, PA('Paret_fusta_vertical'), T('Parquet'), [[14, 46], [9, 42]], 'casa');
  shop(43, 43, 52, 52, PA('Totxo_vermell'), T('Rajola_supermercat'), [[43, 47], [48, 43]], 'super');
  // plaça-parc central amb font
  m.floor(25, 24, 33, 33, N('Gespa_1')); m.clear(25, 24, 33, 33); m.floor(28, 27, 30, 30, N('Aigua_profunda'));
  for (const [x, y] of [[26, 25], [27, 25], [26, 26], [31, 25], [32, 25], [32, 26], [26, 31], [26, 32], [27, 32], [32, 31], [31, 32], [32, 32]]) m.obj(x, y, V('Seto_verd'));
  // aparcament tancat al sud, com el de la referència
  m.floor(24, 42, 34, 52, T('Formigo_fosc')); m.fill(24, 42, 34, 42, PA('Totxo_blanc')); m.fill(24, 42, 24, 49, PA('Totxo_blanc')); m.fill(34, 45, 34, 52, PA('Totxo_blanc')); m.clear(28, 42, 29, 42);
  for (const [x, y, c] of [[26, 45, 'blau'], [30, 45, 'roig'], [26, 49, 'verd'], [30, 49, 'blau']]) car(x, y, c);
  chests(m, '5,5,R 14,5,C 25,5,C 33,13,R 50,5,E 5,25,C 13,32,R 51,25,C 44,32,C 5,51,E 13,43,C 51,51,R 44,44,C 29,50,E 29,25,L 16,53,C 41,2,C');
  items(m, '19,19,1 38,37,1 29,22,0 29,35,0 16,28,3 42,28,2 23,53,0 35,3,3');
  m.texture();
  dress(m, [2, 2, 53, 53], 0, 26, [PO('Caixa_fusta_centre'), PO('Barril_centre'), OB('Maquina_vending')], 0, []);
  for (const [x, y] of [[16, 16], [16, 23], [23, 16], [35, 23], [42, 34], [23, 40], [35, 40], [42, 16], [16, 41], [2, 2], [53, 2], [2, 34], [53, 34], [16, 3], [42, 52], [2, 17]]) m.ellipse(x, y, 1.4, 1.2, (px, py) => { if (m.free(px, py) && m.g[py][px] !== T('Asfalt')) m.o[py][px] = V('Seto_verd'); }, .4);
  spawns(m, '53,20 2,20 20,53 39,2 53,41 2,40 36,53 22,2');
  maps.push(m);
}
// ============================================================= 4 · Bosc encantat
{
  const m = royale('Bosc encantat', 'bosc', 54, 101, 'Bosc tancat amb clarianes unides per senderes. Perdre\'s és fàcil; amagar-se, també.');
  m.floor(0, 0, 53, 53, N('Gespa_1')); m.rect(0, 0, 53, 53, (x, y) => m.o[y][x] = N('Fulles_verd'));
  const glade = (cx, cy, rx, ry) => m.ellipse(cx, cy, rx, ry, (x, y) => { if (x > 1 && y > 1 && x < 52 && y < 52) { m.o[y][x] = null; m.g[y][x] = m.rnd() < .12 ? N('Gespa_trevols') : N('Gespa_1'); } }, .18);
  const G = [[27, 27, 7, 6], [10, 10, 5, 4.5], [27, 8, 5.5, 3.6], [44, 10, 5, 4.5], [9, 27, 4.2, 5.5], [45, 27, 4.4, 5.5], [10, 44, 5, 4.5], [27, 45, 5.5, 3.8], [44, 44, 5, 4.5], [18, 19, 3, 2.6], [37, 19, 3, 2.6], [18, 36, 3, 2.6], [37, 36, 3, 2.6]];
  G.forEach(g => glade(...g));
  const trail = (a, b, w = 2) => { const mid = [Math.round((a[0] + b[0]) / 2 + (m.rnd() - .5) * 6), Math.round((a[1] + b[1]) / 2 + (m.rnd() - .5) * 6)]; m.path([a, mid, b], w, T('Terra')); };
  const c = G.map(g => [g[0], g[1]]);
  for (const [a, b] of [[1, 2], [2, 3], [3, 5], [5, 8], [8, 7], [7, 6], [6, 4], [4, 1], [1, 9], [3, 10], [6, 11], [8, 12], [9, 0], [10, 0], [11, 0], [12, 0], [2, 10], [7, 11], [4, 9], [5, 12]]) trail(c[a], c[b]);
  m.rect(0, 0, 53, 53, (x, y) => { if (m.keep[y][x]) m.keep[y][x] = false; });
  // riu que travessa amb tres guals
  for (let y = 2; y <= 51; y++) { const x = Math.round(33 + Math.sin(y * .22) * 4); for (let dx = 0; dx < 2; dx++) { m.g[y][x + dx] = N('Aigua_nit'); m.o[y][x + dx] = null; m.keep[y][x + dx] = true; } }
  for (const y of [8, 9, 19, 20, 27, 28, 36, 37, 45, 46]) for (let x = 27; x <= 40; x++) if (m.g[y][x] === N('Aigua_nit')) m.g[y][x] = T('Parquet');
  // ruïnes al centre i cabanes
  for (const [x0, y0, x1, y1] of [[23, 23, 25, 23], [23, 23, 23, 25], [30, 23, 30, 25], [23, 30, 23, 31], [23, 31, 26, 31], [29, 31, 30, 31]]) m.fill(x0, y0, x1, y1, PA('Castell_fosc'));
  m.clear(25, 26, 28, 28);
  [[7, 7, 12, 11, [[12, 9], [9, 11]]], [42, 42, 47, 47, [[42, 44], [45, 42]]], [42, 7, 47, 11, [[42, 9], [44, 11]]], [7, 42, 12, 47, [[12, 44], [10, 42]]]].forEach(([x0, y0, x1, y1, d], i) => { m.house(x0, y0, x1, y1, PA('Paret_fusta_vertical'), T('Parquet'), d, [[x0 + 1, y1 - 1, PO('Barril_centre')]]); m.chest(x0 + 1, y0 + 1, i % 2 ? 'Rar' : 'Epic'); });
  chests(m, '27,27,L 27,7,E 27,46,R 8,27,R 46,27,C 18,19,C 37,18,C 18,36,C 39,36,C 24,28,C 31,10,C 22,44,C 13,25,C 42,29,C');
  items(m, '24,9,1 30,45,1 7,30,0 47,24,0 17,20,3 38,37,2 22,29,0 27,43,0');
  m.rect(1, 1, 52, 52, (x, y) => { if (!m.o[y][x] && !m.keep[y][x] && m.g[y][x].startsWith('Natura/Gespa') && m.rnd() < .05) m.o[y][x] = m.pick([V('Flor_lliri_blau'), V('Flor_lavanda'), V('Flor_margarida')]); });
  dress(m, [3, 3, 50, 50], 52, 24, [TR('Soca'), TR('Tronc_caigut'), TR('Roca_musgo')], 0, []);
  spawns(m, '47,27 6,27 27,47 22,7 45,45 8,9 9,45 45,8');
  maps.push(m);
}
// ============================================================= 5 · Estació nevada
{
  const m = royale('Estació nevada', 'tundra', 54, 119, 'Una base polar amb passadissos, un llac gelat i fileres de pins de gel.');
  m.floor(0, 0, 53, 53, T('Neu_1')); m.frame(0, 0, 53, 53, N('Gel_glacera')); m.frame(1, 1, 52, 52, N('Gel_glacera'));
  m.path([[4, 12], [49, 12]], 2, T('Neu_pisada')); m.path([[4, 40], [49, 40]], 2, T('Neu_pisada')); m.path([[12, 4], [12, 49]], 2, T('Neu_pisada')); m.path([[40, 4], [40, 49]], 2, T('Neu_pisada'));
  // base central amb quatre ales i sala de comandament
  m.house(19, 19, 34, 34, PA('Castell_blocs'), T('Rajola_blanca'), [[26, 19], [27, 19], [26, 34], [27, 34], [19, 26], [19, 27], [34, 26], [34, 27]]);
  m.fill(23, 23, 25, 23, PA('Castell_fosc')); m.fill(23, 23, 23, 25, PA('Castell_fosc')); m.fill(28, 23, 30, 23, PA('Castell_fosc')); m.fill(30, 23, 30, 25, PA('Castell_fosc'));
  m.fill(23, 30, 25, 30, PA('Castell_fosc')); m.fill(23, 28, 23, 30, PA('Castell_fosc')); m.fill(28, 30, 30, 30, PA('Castell_fosc')); m.fill(30, 28, 30, 30, PA('Castell_fosc'));
  for (const [x, y] of [[21, 21], [32, 21], [21, 32], [32, 32]]) m.obj(x, y, PO('Caixa_fusta_centre'));
  [[4, 4, 10, 9, [[10, 7], [7, 9]]], [43, 4, 49, 9, [[43, 7], [46, 9]]], [4, 43, 10, 49, [[10, 46], [7, 43]]], [43, 43, 49, 49, [[43, 46], [46, 43]]], [22, 4, 31, 8, [[22, 6], [31, 6], [26, 8]]], [22, 45, 31, 49, [[22, 47], [31, 47], [26, 45]]]]
    .forEach(([x0, y0, x1, y1, d], i) => { m.house(x0, y0, x1, y1, i < 4 ? PA('Paret_fusta_vertical') : PA('Castell_blocs'), T('Parquet'), d, [[x0 + 2, y0 + 1, PO('Barril_centre')]]); m.chest(x1 - 1, y0 + 1, i < 4 ? (i % 2 ? 'Rar' : 'Comu') : 'Epic'); });
  m.ellipse(7, 26, 3.6, 6.5, (x, y) => { m.ground(x, y, N('Aigua_fosca')); m.o[y][x] = null; m.keep[y][x] = true; }, .15);
  m.floor(3, 26, 11, 27, T('Parquet')); m.clear(3, 26, 11, 27);
  m.clumps([[46, 20, 2.4, 2], [48, 31, 2, 2.4], [45, 36, 1.8, 1.4], [16, 5, 2, 1.8], [36, 5, 2, 1.6], [16, 48, 2.2, 1.6], [37, 48, 2, 2], [16, 17, 1.4, 1.2], [37, 36, 1.4, 1.2], [37, 17, 1.4, 1.2], [16, 36, 1.4, 1.2]], [N('Gel_glacera'), N('Gel_trencat')]);
  chests(m, '26,26,L 7,26,E 50,26,E 17,26,C 36,27,C 26,15,C 27,38,C 15,15,C 38,38,C 15,38,R 38,15,R 3,20,C 3,34,C 47,15,C');
  items(m, '26,22,0 27,31,3 12,26,1 41,26,1 26,12,2 26,40,0 4,15,0 49,37,3');
  m.texture();
  dress(m, [3, 3, 50, 50], 38, 40, [TR('Roca_gran'), TR('Soca'), PO('Caixa_fusta_centre')], 0, []);
  spawns(m, '50,22 3,12 26,51 18,2 50,50 3,3 3,50 50,3');
  maps.push(m);
}

module.exports = maps;

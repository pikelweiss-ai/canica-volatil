const { MapB, drawn, N, T, PA, PO, TR, V, OB, LAB } = require('./mapkit.js');

const maps = [];
function team(name, mode, theme, seed, info, plan, rotation = 'mirror') {
  const rows = Array.from({ length: 30 }, () => Array(24).fill('.'));
  const rect = (x0, y0, x1, y1, cell) => {
    for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) rows[y][x] = cell;
  };
  rect(1, 10, 8, 19, 'b');
  plan(rect);
  rect(5, 6, 5, 9, '#');
  rect(6, 6, 7, 9, ',');
  rect(3, 8, 4, 8, '"');
  rect(4, 14, 4, 14, mode === 'Nexus' ? 'N' : 'F');
  for (const [x, y, cell] of [[3, 12, 'S'], [6, 13, 'S'], [3, 17, 'S'], [6, 16, 'S'], [11, 7, '+'], [12, 22, '+'], [19, 12, 'd'], [21, 23, 'e']])
    rect(x, y, x, y, cell);
  rect(0, 0, 23, 0, '#'); rect(0, 29, 23, 29, '#'); rect(0, 0, 0, 29, '#');
  maps.push(drawn(name, mode, theme, rotation, seed, info, rows.map(r => r.join('')).join('\n')));
}

team('Jardins de vidre', 'Nexus', 'castells', 121, 'Tres avingudes entre jardins. Els corredors de tanques tenen eixides pels dos costats.', r => {
  for (const y of [5, 14, 24]) r(7, y, 23, y + 2, ',');
  for (const y of [7, 18]) {
    r(13, y, 20, y + 2, '%'); r(12, y + 3, 13, y + 4, '"'); r(19, y + 3, 21, y + 4, '"');
  }
  r(5, 5, 7, 10, ','); r(5, 19, 7, 24, ',');
  for (const [x, y] of [[5, 3], [10, 3], [16, 3], [20, 3], [10, 27], [15, 27], [20, 27], [8, 9], [9, 19]]) r(x, y, x, y, 'f');
});
team('La presa', 'Nexus', 'fabrica', 123, 'Canal al centre i tres ponts. Les sales de turbines donen cobertura abans de creuar.', r => {
  r(20, 1, 23, 28, '~');
  for (const y of [5, 13, 23]) r(17, y, 23, y + 2, '=');
  r(12, 9, 17, 10, '%'); r(12, 17, 17, 18, '%');
  r(13, 3, 16, 3, 'o'); r(14, 25, 16, 25, 'o');
});
team('El planetari', 'Nexus', 'mines', 125, 'Anells de cobertura al voltant de la sala central, amb escapades pels passadissos laterals.', r => {
  r(15, 9, 23, 20, ':'); r(15, 9, 23, 9, '#'); r(15, 20, 23, 20, '#');
  r(15, 10, 15, 12, '#'); r(15, 17, 15, 19, '#'); r(20, 11, 23, 12, '%'); r(20, 17, 23, 18, '%');
  r(9, 4, 18, 5, '"'); r(9, 25, 18, 26, '"');
}, 'rot');
team('Trinxeres de coure', 'Nexus', 'volca', 127, 'Trinxeres esglaonades en diagonal. Les obertures trenquen les línies de tir.', r => {
  for (const [x, y] of [[9, 2], [12, 8], [16, 2], [18, 16], [10, 19]]) {
    r(x, y, x, y + 5, '#'); r(x, y + 5, x + 3, y + 5, '#');
  }
  r(19, 7, 23, 8, ','); r(20, 25, 23, 26, ','); r(14, 23, 16, 25, '"');
}, 'rot');
team('Observatori polar', 'Nexus', 'tundra', 129, 'Dues sales de control i una pista de gel partida per passos amples.', r => {
  r(10, 10, 23, 19, ','); r(16, 11, 18, 17, '%');
  for (const y of [3, 23]) {
    r(10, y, 18, y + 4, ':'); r(10, y, 18, y, '#'); r(10, y + 4, 14, y + 4, '#'); r(16, y + 4, 18, y + 4, '#');
    r(10, y + 1, 10, y + 2, '#'); r(18, y + 1, 18, y + 3, '#');
  }
  r(3, 4, 5, 4, 'o'); r(8, 21, 9, 22, '%'); r(19, 4, 22, 5, '"');
  r(20, 26, 22, 28, '%'); r(3, 25, 5, 26, '"');
});

team('Dipòsits de la marina', 'Flag', 'moll', 141, 'El moll central és ràpid. Els passadissos entre càrregues són una volta coberta.', r => {
  r(10, 12, 23, 16, '='); r(10, 1, 13, 4, 'o'); r(15, 7, 19, 10, 'o');
  r(12, 17, 16, 20, 'o'); r(19, 25, 23, 27, 'o'); r(10, 9, 10, 10, '#');
}, 'rot');
team('Claustre de la lluna', 'Flag', 'castells', 143, 'Una font dividix el pati. Hi ha corredors als dos extrems del claustre.', r => {
  r(10, 6, 23, 23, ':'); r(10, 6, 23, 6, '#'); r(10, 23, 23, 23, '#');
  r(10, 7, 10, 12, '#'); r(10, 18, 10, 22, '#');
  r(20, 11, 23, 18, '~'); r(16, 13, 18, 15, '"');
});
team('Les cartes perdudes', 'Flag', 'escola', 145, 'L’oficina de correus té arxius, mostradors i dreceres entre les taules.', r => {
  r(9, 3, 23, 25, ':');
  for (const [x, y] of [[10, 3], [13, 10], [16, 4], [16, 20], [20, 15]]) r(x, y, x + 2, y + 3, '%');
  r(8, 24, 19, 24, '#'); r(8, 3, 8, 8, '#'); r(22, 7, 23, 8, 'o');
}, 'rot');
team('Hortes inundades', 'Flag', 'bosc', 147, 'Solcs d’aigua, matolls i un pont llarg per als retorns més arriscats.', r => {
  r(9, 5, 23, 7, '~'); r(10, 18, 23, 20, '~');
  for (const x of [10, 16, 22]) { r(x, 5, x + 1, 7, '='); r(x, 18, x + 1, 20, '='); }
  r(13, 10, 17, 14, '"'); r(17, 24, 21, 26, '"'); r(15, 2, 19, 3, '%');
});
team('El desviament', 'Flag', 'barri', 149, 'Un carrer ample entre tallers i carrerons laterals amb cobertura.', r => {
  r(7, 13, 23, 16, ',');
  for (const [x, y] of [[9, 4], [17, 3], [13, 20], [20, 22]]) {
    r(x, y, x + 3, y + 4, ':'); r(x, y, x + 3, y, '#'); r(x, y + 1, x, y + 4, '#'); r(x + 3, y + 3, x + 3, y + 4, '#');
  }
  r(16, 12, 17, 12, 'o'); r(18, 16, 19, 16, 'o');
}, 'rot');

function royale(name, theme, seed, info, build, loot) {
  const m = new MapB(name, 'BattleRoyale', theme, 54, 54, 'none', seed);
  m.info = info;
  build(m);
  const starts = [[5, 7], [47, 6], [6, 46], [47, 47], [25, 5], [26, 48], [5, 25], [47, 25]];
  for (const [x, y] of starts) {
    m.clear(x - 1, y - 1, x + 1, y + 1);
    m.floor(x - 1, y - 1, x + 1, y + 1, m.theme.path);
  }
  m.marks.spawns = starts;
  for (const [x, y] of [[8, 8], [44, 8], [8, 43], [44, 43], [25, 8], [25, 45], [8, 25], [44, 25]]) {
    m.ground(x, y, m.theme.path);
    m.chest(x, y, 'Comu');
  }
  for (const [x, y, quality] of loot) m.chest(x, y, quality);
  for (const [x, y, item] of [[12, 12, 1], [40, 12, 2], [12, 40, 3], [40, 40, 0]]) {
    m.ground(x, y, m.theme.path);
    m.item(x, y, item);
  }
  m.frame(0, 0, 53, 53, PA('Totxo_blanc'));
  maps.push(m);
}

royale('El supermercat', 'barri', 151, 'Passadissos de prestatgeries, línia de caixes, magatzem i un pàrquing amb cotxes.', m => {
  const wall = 'Moderns/Paret_supermercat', tile = T('Rajola_supermercat');
  m.floor(1, 1, 52, 52, T('Asfalt'));
  m.floor(8, 8, 44, 40, T('Vorera'));
  m.floor(10, 41, 43, 48, T('Formigo_fosc'));
  for (const x of [10, 15, 20, 31, 36, 41])
    m.floor(x, 43, x, 47, T('Rajola_blanca'));
  m.path([[25, 48], [25, 41]], 2, T('Passos_vianants'));
  m.floor(15, 3, 36, 6, T('Formigo'));
  for (const x of [15, 20, 31, 36]) m.fill(x, 3, x, 4, PO('Caixa_fusta_centre'));
  m.house(9, 9, 43, 39, wall, tile, [[9, 18], [9, 30], [43, 20], [43, 31], [23, 39], [24, 39], [25, 39], [28, 39], [29, 39], [30, 39], [26, 9]]);
  m.floor(11, 11, 41, 16, T('Formigo'));
  m.fill(10, 17, 42, 17, wall);
  for (const x of [15, 26, 36]) m.clear(x, 17, x + 1, 17);
  const shelves = ['begudes', 'fruita', 'llaunes', 'neteja', 'pa', 'snacks'];
  shelves.forEach((kind, i) => {
    const x = 14 + 5 * i;
    m.fill(x, 21, x, 25, OB('Estanteria_' + kind));
    m.fill(x, 28, x, 31, OB('Estanteria_' + kind));
  });
  for (const x of [14, 18, 22, 27, 34, 39]) m.obj(x, 35, OB('Caixa_registradora'));
  for (const [x, y] of [[11, 37], [12, 37], [32, 37], [40, 34], [17, 27], [32, 23]])
    m.obj(x, y, OB('Carro_compra'));
  for (const x of [12, 14, 16, 32, 34, 36, 38]) m.obj(x, 11, PO('Caixa_fusta_centre'));
  for (const x of [33, 34, 35, 36, 37, 38]) m.obj(x, 19, OB('Nevera_super'));
  for (const [x, color] of [[13, 'roig'], [18, 'blanc'], [33, 'blau'], [38, 'groc']]) {
    m.floor(x - 1, 43, x + 2, 46, T('Formigo'));
    m.obj(x, 44, 'Moderns/Cotxe_' + color + '_esq');
    m.obj(x + 1, 44, 'Moderns/Cotxe_' + color + '_dre');
  }
  for (const [x, y] of [[4, 16], [4, 33], [49, 15], [49, 35], [9, 49], [43, 49]]) {
    m.floor(x - 1, y - 2, x + 1, y + 2, N('Gespa_1'));
    m.obj(x, y, TR('Falguera'));
  }
  m.bushes([[6, 34, 1.5, 2], [47, 14, 2, 1.5], [4, 16, 1, 1.5], [49, 35, 1, 1.5]]);
}, [[26, 14, 'Epic'], [26, 26, 'Llegendari'], [16, 33, 'Rar'], [37, 33, 'Rar'], [13, 19, 'Rar'], [34, 37, 'Epic'], [22, 42, 'Comu'], [30, 20, 'Comu']]);

royale('Les salines', 'moll', 153, 'Basses escalonades comunicades per ponts. Les casetes laterals donen refugi.', m => {
  m.floor(1, 1, 52, 52, T('Sorra'));
  for (const [x, y] of [[14, 10], [31, 13], [17, 30], [32, 33]]) {
    m.floor(x, y, x + 10, y + 9, N('Aigua_profunda'));
    m.path([[x - 1, y + 4], [x + 11, y + 4]], 2, T('Parquet'));
    m.path([[x + 5, y - 1], [x + 5, y + 10]], 2, T('Parquet'));
  }
  m.house(8, 16, 13, 23, PA('Paret_fusta_vertical'), T('Parquet'), [[10, 23], [13, 20]]);
  m.house(41, 23, 47, 30, PA('Paret_fusta_vertical'), T('Parquet'), [[43, 23], [41, 28]]);
  m.path([[39, 40], [43, 40]], 2, T('Parquet'));
  m.path([[4, 12], [10, 13], [13, 19]], 2, T('Terra'));
  m.path([[45, 29], [48, 34], [45, 43]], 2, T('Terra'));
  m.house(19, 43, 22, 49, PA('Totxo_blanc'), T('Vorera'), [[21, 43], [22, 47]], [[20, 47, PO('Barril_centre')]]);
  for (const [x, y] of [[7, 13], [17, 7], [43, 10], [12, 34], [13, 48], [44, 35]]) {
    m.ellipse(x, y, 3, 2, (px, py) => m.ground(px, py, T('Grava')));
    m.obj(x, y, TR('Roca_gran'));
    m.obj(x + 1, y - 1, PO('Barril_centre'));
  }
  m.bushes([[20, 23, 3, 2], [30, 28, 4, 2], [16, 45, 4, 2], [35, 7, 3, 2]]);
}, [[19, 14, 'Rar'], [36, 17, 'Epic'], [22, 34, 'Epic'], [37, 37, 'Rar'], [26, 26, 'Llegendari'], [11, 19, 'Rar'], [44, 28, 'Comu'], [31, 44, 'Comu']]);

royale('La fira ambulant', 'castells', 155, 'Parades en ziga-zaga al voltant d’una pista central oberta.', m => {
  m.floor(12, 11, 41, 42, T('Vorera'));
  m.floor(21, 20, 32, 33, T('Marbre'));
  for (const [a, b] of [[[4, 25], [14, 25]], [[40, 25], [48, 25]], [[26, 6], [26, 15]], [[27, 40], [27, 49]]])
    m.path([a, b], 3, T('Vorera'));
  m.house(4, 18, 9, 22, PA('Totxo_blanc'), T('Rajola_blanca'), [[8, 22], [9, 20]], [[5, 19, OB('Caixa_registradora')]]);
  m.house(45, 30, 50, 34, PA('Totxo_blanc'), T('Rajola_blanca'), [[47, 30], [45, 32]], [[49, 32, OB('Caixa_registradora')]]);
  for (const [x, y] of [[7, 40], [46, 9], [14, 8], [37, 47]])
    m.frame(x, y, x + 3, y + 2, V('Seto_flors_roses'));
  for (const [x, y, roof] of [[12, 14, 'Teulada_blava'], [22, 13, 'Teulada_vermella'], [34, 14, 'Teulada_blava'], [14, 24, 'Teulada_vermella'], [35, 24, 'Teulada_vermella'], [12, 34, 'Teulada_blava'], [23, 37, 'Teulada_vermella'], [34, 35, 'Teulada_blava']]) {
    m.fill(x, y, x + 3, y + 1, PA(roof));
    m.obj(x + 4, y + 1, PO('Caixa_fusta_centre'));
  }
  m.bushes([[8, 15, 3, 2], [44, 17, 2, 3], [9, 34, 2, 3], [43, 36, 3, 2]]);
}, [[17, 18, 'Rar'], [31, 16, 'Comu'], [20, 28, 'Epic'], [32, 30, 'Rar'], [26, 26, 'Llegendari'], [17, 38, 'Epic'], [37, 39, 'Comu'], [28, 36, 'Rar']]);

royale('Refugi de la tempesta', 'tundra', 157, 'Un refugi polar amb corredors interiors, patis oberts i murs de gel.', m => {
  const wall = PA('Castell_blocs');
  m.house(15, 12, 38, 40, wall, T('Formigo_fosc'), [[24, 12], [25, 12], [15, 22], [15, 23], [38, 28], [38, 29], [28, 40], [29, 40]]);
  m.fill(16, 21, 37, 21, wall); m.clear(24, 21, 26, 21); m.clear(34, 21, 36, 21);
  m.fill(16, 31, 37, 31, wall); m.clear(19, 31, 21, 31); m.clear(27, 31, 29, 31);
  m.fill(30, 22, 30, 29, LAB('Cuba_blava'));
  for (const [x, y] of [[8, 7], [40, 6], [7, 38], [42, 41]]) {
    m.house(x, y, x + 5, y + 4, PA('Paret_fusta_vertical'), T('Parquet'), [[x + 2, y + 4], [x + 5, y + 2]], [[x + 1, y + 1, PO('Caixa_fusta_centre')]]);
  }
  m.path([[11, 11], [15, 14], [22, 10], [31, 10], [40, 12]], 2, T('Neu_pisada'));
  m.path([[12, 42], [22, 43], [30, 42], [41, 44]], 2, T('Neu_pisada'));
  m.clumps([[9, 17, 3, 4], [44, 17, 3, 4], [10, 33, 4, 2], [43, 36, 3, 2]], [N('Gel_glacera')]);
  m.bushes([[12, 27, 2, 2], [41, 26, 2, 2]]);
}, [[19, 16, 'Rar'], [34, 16, 'Epic'], [23, 25, 'Llegendari'], [35, 26, 'Rar'], [23, 36, 'Rar'], [33, 36, 'Epic'], [12, 30, 'Comu'], [41, 30, 'Comu']]);

royale('Cantera del tro', 'mines', 159, 'Galeries al voltant d’una excavació. El botí central queda a la vista des de dos ponts.', m => {
  for (const road of [[[4, 21], [11, 20], [16, 25]], [[36, 25], [43, 26], [49, 22]], [[24, 4], [25, 16]], [[25, 36], [29, 47], [35, 49]]])
    m.path(road, 2, T('Grava'));
  m.ellipse(26, 26, 9, 8, (x, y) => m.ground(x, y, N('Aigua_nit')));
  m.path([[16, 25], [36, 25]], 2, T('Parquet'));
  m.path([[25, 16], [25, 36]], 2, T('Parquet'));
  for (const [x, y, dx, dy] of [[11, 12, 15, 1], [33, 10, 1, 12], [11, 32, 1, 10], [26, 40, 17, 1], [40, 20, 1, 14]])
    m.fill(x, y, x + dx, y + dy, N('Roca_cova_gran'));
  for (const [x, y] of [[16, 21], [18, 37], [37, 19], [37, 35], [23, 15], [29, 37]]) m.obj(x, y, N('Mineral_ametista'));
  m.house(6, 9, 10, 14, PA('Paret_fusta_vertical'), T('Parquet'), [[8, 14], [10, 11]], [[7, 11, PO('Barril_centre')]]);
  m.house(43, 39, 49, 44, PA('Paret_fusta_vertical'), T('Parquet'), [[45, 39], [43, 42]], [[48, 42, PO('Caixa_fusta_centre')]]);
  m.clumps([[11, 22, 2, 2], [40, 16, 3, 2], [32, 46, 3, 2], [8, 34, 2, 2]], [N('Mineral_diamant'), N('Roca_cova_gran')]);
  m.bushes([[14, 15, 3, 2], [37, 12, 3, 2], [13, 28, 2, 2], [44, 35, 3, 2]]);
}, [[25, 25, 'Llegendari'], [25, 18, 'Rar'], [19, 25, 'Epic'], [33, 25, 'Rar'], [25, 34, 'Rar'], [17, 39, 'Epic'], [37, 37, 'Comu'], [37, 14, 'Comu']]);

module.exports = maps;

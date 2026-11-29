// Icones del Creador: 16x16 (dibuix de 14x14 + contorn automàtic). Genera la previsualització i el .cs del joc.
const fs = require('fs');
const { write } = require('./png.js');
const colors = {
  w: [246, 247, 252], g: [166, 176, 200], G: [104, 112, 140], y: [255, 212, 62], Y: [206, 142, 22], o: [244, 134, 42], r: [236, 66, 66], R: [160, 32, 46],
  e: [86, 206, 92], E: [38, 134, 62], b: [84, 164, 255], B: [42, 94, 186], c: [100, 226, 244], p: [176, 116, 244], P: [112, 62, 176], n: [172, 108, 60], N: [112, 68, 38], s: [244, 214, 164], k: [40, 36, 54],
};
const ink = [20, 16, 28];
const I = {};
const icon = (name, art) => { const rows = art.trim().split('\n').map(r => r.trim()); if (rows.length > 14) throw new Error(name + ': massa files'); for (const r of rows) if (r.length !== 14) throw new Error(name + ': «' + r + '» fa ' + r.length); while (rows.length < 14) rows.push('..............'); I[name] = rows; };

icon('NOU MAPA', `
..wwwwwww.....
..wwwwwwwg....
..wwwwwwwgg...
..wwwwwwwwww..
..wwwwwwwwww..
..wwwwwwwwww..
..wwwwwwwwww..
..wwwwwwwwww..
..wwwwwweeee..
..wwwwweeEEee.
..wwwwweEwwEe.
..wwwwweEwwEe.
.......eeEEee.
........eeee..`);
icon('GUARDAR', `
.bbbbbbbbbbb..
.bBwwwwwwwBbb.
.bBwwwwwGwBbbb
.bBwwwwwGwBbbb
.bBwwwwwwwBbbb
.bbBBBBBBBbbbb
.bbbbbbbbbbbbb
.bbggggggggbbb
.bbgwwwwwwgbbb
.bbgwGGGGwgbbb
.bbgwwwwwwgbbb
.bbgwGGGwwgbbb
.bbgwwwwwwgbbb
.BBBBBBBBBBBBB`);
icon('OBRIR', `
..............
.nnnnn........
.nnnnnn.......
.nnnnnnnnnnn..
.nwwwwwwwwwn..
.nwgggggggwn..
yyyyyyyyyyyyyy
yyyyyyyyyyyyyY
.yyyyyyyyyyyY.
.yyyyyyyyyyyY.
.yyyyyyyyyyyY.
.yyyyyyyyyyyY.
.YYYYYYYYYYYY.`);
icon('ROTAR', `
..............
.....ccccc....
...ccccccccc..
..ccc.....ccc.
.ccc.......cc.
.cc.......cccc
.cc........cc.
.cc...........
.cc.......cc..
.ccc.....ccc..
..ccc...ccc...
...ccccccc....
.....ccc......`);
icon('PROVAR SOL', `
..............
...ee.........
...eeee.......
...eeeeee.....
...eeeeeeee...
...eeeeeeeeee.
...eeeeeeeeeee
...eeeeeeeeeE.
...eeeeeeeEE..
...eeeeeEE....
...eeeEE......
...eEE........
...EE.........`);
icon('HOST ONLINE', `
....bbbbbb....
..bbbbeebbbb..
.bbeeeeebbbbb.
.beeeeeebbeeb.
bbbeeeebbeeeeb
bbbbeeebbbeeeb
bbbbbebbbbbebb
bbbbbbbbbbbbbb
bbbbeeeebbbbbb
.bbeeeeeeebbb.
.bbbeeeeebbbb.
..bbbeeebbbb..
....bbbbbb....`);
icon('COPIAR CODI', `
.....wwwwwwww.
.....wggggggw.
.....wwwwwwww.
..wwwwwwwwgww.
..wppwwpwwgww.
..wpwwwwpwwww.
..wpwwwwpwggw.
..ppwwwwppwww.
..wpwwwwpwwww.
..wpwwwwpwggw.
..wppwwppwwww.
..wwwwwwww....
..wwwwwwww....`);
icon('IMPORTAR CODI', `
......ee......
......ee......
......ee......
...eeeeeeee...
....eeeeee....
.....eeee.....
......ee......
..............
..pp..pp..pp..
.pp....pp..pp.
.p......pp..p.
.pp....pp..pp.
..pp..pp..pp..`);
icon('EIXIR', `
.nnnnnnnn.....
.nNNNNNNn.....
.nNnnnnNn.....
.nNnnnnNn..r..
.nNnnnnNn..rr.
.nNnnnnNrrrrrr
.nNnnynNrrrrrr
.nNnnnnNn..rr.
.nNnnnnNn..r..
.nNnnnnNn.....
.nNnnnnNn.....
.nNNNNNNn.....
.nnnnnnnn.....`);
icon('EXPORTAR', `
......bb......
.....bbbb.....
....bbbbbb....
...bbbbbbbb...
.....bbbb.....
.....bbbb.....
.....bbbb.....
..............
.gg........gg.
.gg........gg.
.gggggggggggg.
.GGGGGGGGGGGG.`);
icon('IMPORTAR', `
.....eeee.....
.....eeee.....
.....eeee.....
...eeeeeeee...
....eeeeee....
.....eeee.....
......ee......
..............
.gg........gg.
.gg........gg.
.gggggggggggg.
.GGGGGGGGGGGG.`);
icon('AJUDA', `
....yyyyyy....
..yyyyyyyyyy..
.yyyykkkkyyyy.
.yykkyyyykkyy.
yyykkyyyykkyyy
yyyyyyyykkyyyy
yyyyyyykkyyyyy
yyyyyykkyyyyyy
yyyyyykkyyyyyy
yyyyyyyyyyyyyy
.yyyyykkyyyyY.
.yyyyykkyyyYY.
..yyyyyyyyYY..
....YYYYYY....`);
icon('PINTAR', `
...........nn.
..........nnn.
.........nnnN.
........nnnN..
.......nnnN...
......nnnN....
.....ggnN.....
....gwgg......
...bbgg.......
..bbbbb.......
.bbbbbB.......
.bbbbBB.......
bbbbBB........
bbBBB.........`);
icon('ESBORRAR', `
..............
.......pppp...
......pppppp..
.....pppppppP.
....pppppppPP.
...pppppppPP..
..wwpppppPP...
.wwwwpppPP....
wwwwwwpPP.....
wwwwwwwP......
.wwwwwg.......
..wwwg........
...gg.ggggggg.`);
icon('OMPLIR', `
......gg......
.....g..g.....
.....g..g.....
....gggggg....
...gwwwwwwg...
..gwcccccccg..
.gwcccccccccg.
gwcccccccccccg
.gccccccccccgc
..gccccccccg.c
...gccccccg.cc
....gccccg..cc
.....gccg...cc
......gg......`);
icon('RECTANGLE', `
..............
bbbbbbbbbbbbbb
bwwbbbbbbbbbbb
bw..........bb
bb..........bb
bb..........bb
bb..........bb
bb..........bb
bb..........bb
bb..........bb
bbbbbbbbbbbbbb
bbbbbbbbbbbbBB`);
icon('R. PLE/BUIT', `
..............
bbbbbbbbbbbbbb
bbbbbbbbbbbbbb
bbbbbbbb....bb
bbbbbbb.....bb
bbbbbb......bb
bbbbb.......bb
bbbb........bb
bbb.........bb
bb..........bb
bbbbbbbbbbbbbb
bbbbbbbbbbbbbb`);
icon('LÍNIA', `
..........rrr.
..........rrr.
..........rrr.
.........yy...
........yy....
.......yy.....
......yy......
.....yy.......
....yy........
...yy.........
.rrr..........
.rrr..........
.rrr..........`);
icon('COMPTAGOTES', `
.........kkk..
........kkkkk.
........kkkkk.
.......kkkkkk.
......wgkkkk..
.....wwwgkk...
....wwwg......
...wwwg.......
..wwwg........
..wwg.........
.eeg..........
.ee...........
ee............
e.............`);
icon('DESFER', `
..............
....o.........
...oo.........
..ooo.........
.oooooooooo...
oooooooooooo..
.ooooooooooo..
..ooo....oooo.
...oo.....ooo.
....o.....ooo.
.........ooo..
......ooooo...
......oooo....`);
icon('REFER', `
..............
.........c....
.........cc...
.........ccc..
...cccccccccc.
..cccccccccccc
..ccccccccccc.
.cccc....ccc..
.ccc.....cc...
.ccc.....c....
..ccc.........
...ccccc......
....cccc......`);
icon('CAPA', `
......yy......
....yyyyyy....
..yyyyyyyyyy..
yyyyyyyyyyyyyy
..yyyyyyyyyy..
e...yyyyyy...e
eee...yy...eee
..eee....eee..
b...eeeeee...b
bbb...ee...bbb
..bbb....bbb..
....bbbbbb....
......bb......`);
icon('V. CAPA', `
..............
..............
.....wwww.....
...wwwwwwww...
..wwwbbbbwww..
.wwwbbkkbbwww.
wwwbbkwkkbbwww
wwwbbkkkkbbwww
.wwwbbkkbbwww.
..wwwbbbbwww..
...wwwwwwww...
.....wwww.....`);
icon('JUGADOR', `
....yyyyyy....
..yyyyyyyyyy..
.yywwyyyyyyyy.
.ywwyyyyyyyyy.
yyyykkyyykkyyy
yyyykkyyykkyyy
yyyykkyyykkyyy
yyyyyyyyyyyyyy
yyykyyyyyyyky.
.yyykkkkkkkyY.
.yyyyyyyyyyYY.
..YYyyyyyYYY..
....YYYYYY....`);
icon('ENEMIC', `
..............
..............
.....eeee.....
...eeeeeeee...
..ewweeeeeee..
.ewweeeeeeeee.
.eekkeeeekkee.
eeekkeeeekkeee
eeeeeeeeeeeeee
eeeekkkkkkeeee
eeeeekkkkeeeee
EEeeeeeeeeeeEE
.EEEEEEEEEEEE.`);
icon('COFRE', `
..............
..NNNNNNNNNN..
.NnnnnnnnnnnN.
NnnnnnnnnnnnnN
NnnnnnnnnnnnnN
yyyyyyyyyyyyyy
NnnnnyYYynnnnN
NnnnnyYkynnnnN
NnnnnyyyynnnnN
NnnnnnnnnnnnnN
NNNNNNNNNNNNNN
yy..........yy`);
icon('FINAL', `
..gg..........
..ggrrrrwwrr..
..ggrrrrwwrrrr
..ggwwrrrrwwrr
..ggwwrrrrwwrr
..ggrrwwrrrrww
..ggrrwwrrrr..
..gg..........
..gg..........
..gg..........
..gg..........
.gggg.........
GGGGGG........`);
icon('MERCADER', `
.....nnnn.....
....n.NN.n....
.....nnnn.....
....nnnnnn....
...nnnnnnnn...
..nnnnyynnnn..
.nnnnyyyynnnn.
.nnnyyYnnnnnn.
nnnnnyyyynnnnn
nnnnnnnYyynnnn
nnnnyyyyynnnnN
.nnnnyynnnnNN.
..NNNNNNNNNN..`);
icon('COPIAR', `
.....bbbbbbbb.
.....bwwwwwwb.
.....bwwwwwwb.
..wwwwwwwwwwb.
..wggggggwwwb.
..wwwwwwwwwwb.
..wgggggwwwwb.
..wwwwwwwwwwb.
..wggggggwbbb.
..wwwwwwwww...
..wgggwwwww...
..wwwwwwwww...
..wwwwwwwww...`);
icon('ENGANXAR', `
....nnNNnn....
..nnnGGGGnnn..
..nnnnnnnnnn..
..nwwwwwwwwn..
..nwggggggwn..
..nwwwwwwwwn..
..nwgggggwwn..
..nwwwwwwwwn..
..nwggggggwn..
..nwwwwwwwwn..
..nwgggwwwwn..
..nwwwwwwwwn..
..nnnnnnnnnn..`);
icon('ROTAR POSAT', `
.....ccccc....
...cccc.cccc..
..cc.......cc.
.cc.......cccc
.c.........cc.
.c............
.c..yyyyyy....
.c..yyyyyY....
....yyyyyY....
.cc.yyyyyY....
..c.yyyyyY....
....YYYYYY....`);
icon('VOLTEJAR POSAT', `
......ww......
......ww......
.....wwww.....
.p....ww....c.
.pp...ww...cc.
.ppp..ww..ccc.
.pppp.ww.cccc.
.ppp..ww..ccc.
.pp...ww...cc.
.p....ww....c.
.....wwww.....
......ww......
......ww......`);
icon('GRAELLA', `
gggggggggggggg
g...g...g...gg
g...g...g...gg
g...g...g...gg
gggggggggggggg
g...gyyyg...gg
g...gyyyg...gg
g...gyyyg...gg
gggggggggggggg
g...g...g...gg
g...g...g...gg
g...g...g...gg
gggggggggggggg`);
icon('HITBOXES', `
rr.rrr.rrr.rrr
r............r
.............r
r....bbbb....r
r...bbbbbb....
r..bbwbbbbb..r
...bbbbbbbb..r
r..bbbbbbbb..r
r...bbbbbb...r
r....bbbb.....
.............r
r............r
rrr.rrr.rrr.rr`);
icon('NETEJAR ZONA', `
...........nn.
..........nn..
.........nn...
........nn....
.......nn.....
......nn......
.....rrr......
....rrrrr.....
...yyyyyyy....
..yyyYyYyy....
.yyYyYyYy.....
yyyYyYyy..e...
yYyYyY...eee..
.Y.Y.Y....e...`);
icon('VISTA', `
......yy......
......yy......
.....yyyy.....
.....yyyy.....
yyyyyyyyyyyyyy
.yyyyyyyyyyyy.
..yyyyyyyyyy..
...yyyyyyyy...
...yyyyyyyyY..
..yyyyyyyyYY..
..yyyY..yyYY..
.yyY......yYY.
.Y..........Y.`);
icon('CENTRAR', `
cccc......cccc
cccc......cccc
cc..........cc
cc..........cc
......ww......
.....wwww.....
....wwyyww....
....wwyyww....
.....wwww.....
......ww......
cc..........cc
cc..........cc
cccc......cccc
cccc......cccc`);

icon('PARET', `
rrrrrrrrrrrrrr
rrrrrRrrrrrrRr
rrrrrRrrrrrrRr
RRRRRRRRRRRRRR
rrRrrrrrrRrrrr
rrRrrrrrrRrrrr
RRRRRRRRRRRRRR
rrrrrRrrrrrrRr
rrrrrRrrrrrrRr
RRRRRRRRRRRRRR
kkkkkkkkkkkkkk
.kkkkkkkkkkkk.`);
icon('TERRA', `
..............
..............
....eeeeee....
..eeEeeeeeee..
eeeeeeeeEeeeee
eeEeeeeeeeeEee
eeeeeeeeeeeeee
nnneeEeeeeennn
nnnnneeeennnnn
nnnnnnnnnnnnnn
.nnnNnnnnNnnn.
...nnnnnnnn...`);
icon('OBJECTE', `
....nnnnnn....
..nnssssssnn..
..nnnnnnnnnn..
.NggggggggggN.
.nnNnnNnnNnnn.
nnnNnnNnnNnnnn
nnnNnnNnnNnnnn
nnnNnnNnnNnnnn
.nnNnnNnnNnnn.
.NggggggggggN.
..nnNnnNnnnn..
...nnnnnnnn...`);

function pixels(rows) {
  const g = Array.from({ length: 16 }, () => Array(16).fill(null));
  rows.forEach((r, y) => [...r].forEach((ch, x) => { if (ch !== '.') { if (!colors[ch]) throw new Error('color ' + ch); g[y + 1][x + 1] = colors[ch]; } }));
  const out = g.map(r => r.slice());
  for (let y = 0; y < 16; y++) for (let x = 0; x < 16; x++)
    if (!g[y][x] && [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([dx, dy]) => g[y + dy] && g[y + dy][x + dx])) out[y][x] = ink;
  return out;
}

const names = Object.keys(I);
const cols = 8, S = 5, cell = 16 * S + 16;
write(__dirname + '/icones.png', cols * cell, Math.ceil(names.length / cols) * cell, (X, Y) => {
  const k = Math.floor(Y / cell) * cols + Math.floor(X / cell), lx = X % cell - 8, ly = Y % cell - 8, bg = [34, 62, 78, 255];
  const name = names[k]; if (!name) return bg;
  const art = pixels(I[name]);
  const at = (px, py) => px >= 0 && py >= 0 && px < 16 * S && py < 16 * S ? art[Math.floor(py / S)][Math.floor(px / S)] : null;
  const c = at(lx, ly); if (c) return [...c, 255];
  return at(lx - S, ly - S) ? [14, 26, 34, 255] : bg;
});

// El .cs del joc: cada icona com a files de lletres
const letters = Object.keys(colors);
let cs = `using System.Collections.Generic;
using UnityEngine;

// GENERAT per l'eina d'icones (v1.7). Icones del Creador en píxel art de 16×16.
public static partial class CreatorIcons
{
    static readonly Dictionary<char, Color32> Ink = new Dictionary<char, Color32>
    {
        { '#', new Color32(${ink.join(', ')}, 255) },
${letters.map(k => `        { '${k}', new Color32(${colors[k].join(', ')}, 255) },`).join('\n')}
    };

    static readonly Dictionary<string, string[]> Art = new Dictionary<string, string[]>
    {
`;
for (const name of names) {
  const art = pixels(I[name]);
  const rows = art.map(r => r.map(c => !c ? '.' : c === ink ? '#' : letters.find(k => colors[k] === c)).join(''));
  cs += `        { ${JSON.stringify(name)}, new[] {\n${rows.map(r => `            "${r}",`).join('\n')}\n        } },\n`;
}
cs += '    };\n}\n';
fs.writeFileSync('C:/Users/Usuario/Documents/Unity/Canica Alpha/Builds/V162V2-worktree/Assets/Scripts/CreatorIcons.g.cs', cs.replace(/\n/g, '\r\n'), 'utf8');
console.log(names.length + ' icones');

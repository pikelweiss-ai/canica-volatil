// Els 10 mapes d'equips, dibuixats a mà. Llegenda a mapkit.js (drawn).
const { drawn, T } = require('./mapkit.js');
// Mapes «plegats»: es dibuixa la meitat de dalt i la de baix és el seu reflex, amb els potenciadors canviats
const fold = (top, swap = { v: 'd', d: 'v', e: '+', '+': 'e' }) => {
  const rows = top.trim().split('\n').map(r => r.trim());
  return rows.concat(rows.slice().reverse().map(r => r.replace(/[vde+]/g, c => swap[c]))).join('\n');
};
const maps = [];

// ============================================================= NEXE
maps.push(drawn('Bosc del riu', 'Nexus', 'bosc', 'mirror', 11,
'Tres camins i tres ponts. Els flancs del bosc amaguen potenciadors.', fold(`
%%%%%%%%%%%%%%%%%%%%%~~~
%%"""".%%%%%%%%%%%...~~~
%""v""....%%%%%.....+~~~
%""""..oo....%...,,,,~~~
%%"...%%%,,,,,,,,,,,,===
%%...%%%,,,,%%""..,,,===
%...,,,,,..%%%"""..o.~~~
%.f.,,....%%%%%....""~~~
####,,###...%%...%%""~~~
#bbbbbbb#.....o%%%.".~~~
#bobbbbbb,,,,..%%..%%~~~
#bbbbbbbb,,,,,,....".~~~
#bbSbbbb..%%%.,,,,,,,~~~
#bbNbSbbb,,%..,,o,,,,===
`)));

maps.push(drawn('Tundra gelada', 'Nexus', 'tundra', 'mirror', 31,
'Parets de gel formen un laberint obert. El llac del mig es creua per dos passos.', fold(`
%%%%%%%%%%%%%%%%%%%%%%%%
%""".....%%....""...e%%%
%"v".%%%.....%%""..%%...
%""..%.....o.%%.....%..~
%%..,,,,,,,,,,,,,,,,,.~~
%..,,%%%%..""%%%...,,~~~
%..,%%""..."".....%,=~~~
%.,,."""%%%%..%%%.%,=~~~
###,###""...o.%"""..,.~~
#bbbbbb#..%%..%""%%.,..~
#bbbbbbb..%%.....%%.,,..
#bobbbbbb,,,,,%%....",,.
#bbSbbbb.,,%,,,,o..%%,,,
#bbNbbSbb,,%%.,,,,,,,,,,
`)));

maps.push(drawn('La fàbrica', 'Nexus', 'fabrica', 'mirror', 47,
'Naus amb dipòsits: passadissos curts, moltes cantonades i una sala central.', fold(`
########################
#....o....#...%%...d...#
#.""......#...%%......o#
#.""..##..#..,,,,,,.##.#
#.....#e.....,,%%,,.#..#
#..%%.####.###,%%,#.#..#
#..%%....o.#::::::#....#
#,,,,,,....#:o::::::,,,,
####.,##.###::::%%::,##,
#bbbb,#.....:::::%%:,#..
#bbbbbbb..""###::::#,#.+
#bobbbbbb.""#..o...#,#..
#bbSbbbb,,,,,,,,,,,,,,,,
#bbNbbSb,,,,%%,,,o,,,,%%
`)));

maps.push(drawn('Mines de cristall', 'Nexus', 'mines', 'rot', 23,
'Galeries que s\'encreuen al voltant d\'un llac. Cada túnel té el seu premi.', `
%%%%%%%%%%%%%%%%%%%%%%%%
%bbbbbbb%%%%%""..d..%%%%
%bbbbbbb%%""""..%%...%%%
%bbbSbbb,,,,,,,,,,,,,,,,
%bbNbbbb,%%%%%%%%%%,,,,,
%bbbbSbb,%%""""%%%%%%..%
%bbbbbbb,%""e"".....%..%
%bobbbbb,%%""..%%%%.....
%%%,,%%%,.....%%%%%%..%%
%%%,,%%%,,,%%%%%""....%%
%..,,.%%%%,,%%""".%%...%
%.v..."%%%%,,,,.....%%%%
%...""""%%%%%%,,,....%%.
%%%.""%%%%.....%,,.....~
%%%.,%%%"".%%%%%%,,,.~~~
%%..,%%""...%%%%%..,,,~~
%...,,,,,,,,,,,,,,,,,===
%.%%,%%%%%%%%....%%..~~~
%.%%,%%""....o...%%%..~~
%...,%""%%%%%..""......~
%""",,.%%%%%%%%""%%%%...
%""%%,.....""%%%%%%%%%..
%%%%%,,,,,,,""..+.%%%%%.
%%%%%%%%%%%,,,,,,,,,,,,,
%%%""..%%%%%%%%%%%%,,,,,
%%"+"......%%%%%......%%
%%""...%%..........%%%%%
%%%%%%%%%%%%%%%%%%%%%%%%
`));

maps.push(drawn('La forja del volcà', 'Nexus', 'volca', 'rot', 59,
'Colades de roca roja partixen el mapa en tres anells.', `
%%%%%%%%%%%%%%%%%%%%%%%%
%..."""..%%.....%%..v...
%.d."""..%%..o..%%......
%....%%......%%.....%%%.
%%%..%%,,,,,,%%,,,,,,%%,
%""..,,,%%%%,,,,%%%%,,,,
%"".,,%%%%%%%%%%%%%%%%%%
%...,%%""....."""....%%%
###,,##""%%%%%.....%%...
#bbbbbb#..%%%%%.o..%%%..
#bbbbbbb,......%%.....""
#bobbbbb,,,,,,.%%%.%%.""
#bbSbbbb,,%%,,,,,,.%%%..
#bbNbbSb,,%%%%..,,,,,,,,
#bbbbbbb,,.%%%%...%%.,,,
#bbbbbbb,....%%%%.%%....
##bbbbb,,""......o..%%%.
%###,###,""%%%%""...%%%%
%...,....%%%%%%""""....%
%.""",,,,,,,....%%%%.e..
%.""".%%%%%,,,,,%%%%....
%%%...%%%%%%%%%,,,,,,,,,
%%...""%%%""......%%%,,,
%..+.""......%%%..%%%...
%....%%%%.o..%%%......%%
%%%..%%%%.........""..%%
%%%.......%%%%..+.""....
%%%%%%%%%%%%%%%%%%%%%%%%
`));

// ============================================================= BANDERA
maps.push(drawn('Els dos castells', 'Flag', 'castells', 'mirror', 37,
'Castells amb tres portes, jardí amb laberint de tanques i font central.', fold(`
#######################
#...""...,,,,,,,,,,,v,,
#..%%%%%.,%%%""..%%%,,,
#.,,,,,,,,%""%%%.%""..,
####::###.%""..%.%""%%,
#::::::::#,,,,.%.....%,
#:#::::#:#.%%,,,,%%%.%,
#:#::::#::,,%""",%d..%,
#:::##::#:.,%""",%%%.%,
#:::::::::,,%%%.,,....,
#bbb##::#.,.....%%%%.~~
#bbbbbbb:,,,,"""%..,,~~
#bFbSbSb::,,,"""...,=~~
`)));

maps.push(drawn('L\'escola', 'Flag', 'escola', 'mirror', 71,
'Aules amb dos portes, passadissos en creu i el pati amb matolls.', fold(`
#######################
#::::::#,,,,#::::::#,,,
#:o:o::#,,,,#:o::o:#,,,
#::::::,,,,,,::::::,,,,
#:o:o::#,,,,#:o::o:#,,,
###::###,,,,###::###,,,
#,,,,,,,,v,,,,,,,,,,,,,
####,###,,,,###,####.""
#:::::::#,,,#::::::#."d
#::%%:%:::,,::%%:%:#.""
#::::::#.,"""#:::::::..
#bbbbbb#.,"""#%%::%%,,,
#bFbSbSbb,,,,,,,,,,,,,,
`)));

maps.push(drawn('El temple de la sorra', 'Flag', 'temple', 'mirror', 83,
'Un temple en ruïnes amb oasi: pòrtics, columnes i dos passos laterals.', fold(`
%%%%%%%%%%%%%%%%%%%%%%%
%..""..o....%%%.....v..
%.""".%%%%......%%%%...
%.""..%..,,,,,,,%..%..%
%.....%.,,#:#:#,,..%.""
%%%.%%%.,##:::##,#...""
%.......,#::#::#,##.%%%
%##:###.,,:::::,,...%..
%#::::#..,#:#:#,.""....
%:::#:::..,,,,,..""%%..
%bbb#bb#..%%.%%..""%.~~
%bbbbbbb:,,,,,,,,..,~~~
%bFbSbSbb,,,o""o,,,,=~~
`)));

maps.push(drawn('El moll', 'Flag', 'moll', 'rot', 41,
'Passarel·les sobre l\'aigua: ràpides però descobertes. Les naus són l\'amagatall.', `
~~~~~~~~~~~~~~~~~~~~~~~
~########~~~~......~~~~
~#:::o::#====..v...====
~#::::::#====......====
~#:o::::,,,~~..oo..~~~~
~###::###,,~~......~~~~
~,,,,,,,,,,,,,,,,,,~~~~
~,,oo,,..""..%%..,,~~~~
~,,,,,,..""..%%..,,===,
~bbbbbb.,,,,,,,,,,,===,
~bbbbbb.,%%%.....,,~~~,
~bFbSbbb,,,,,oo..,,~~..
~bbbbSbb,,,,,......====
~bbbbbb.,%%%..%%...====
~bbSbbb.,,,,,,%%..,~~~,
~,,,,,,,,..""""...,~~~,
~,,##:###..""e"...,===,
~,,#::::#.......oo,===,
~,,#:o::#,,,,,,,,,,~~~~
~,,#:::::,,~~~~~~,,~~~~
~,,########~~~~~~,,~~~~
~,,,,,,,,,,====..,,,,,,
~..""..o.,,====.....,,,
~.""+....,,~~~~..""..,,
~..""....,,~~~~.."+..,,
~~~~~~~~~~~~~~~~~~~~~~~
`));

maps.push(drawn('El barri', 'Flag', 'barri', 'rot', 97,
'Inspirat en la teua imatge: carrer amb vehicles, aparcament, bars i patis.', `
#######################
#,,,,#.....""....#.....
#,oo,#.::::::::..#.""..
#,,,,#.:o::o::o..#.""v.
#,,,,..::::::::..#.....
#,,,,#.:o::o::o:....###
#,oo,#.::::::::.,,,,,,,
#,,,,####::####.,,,,,,,
#,,,,,,,,,,,,,,.,,ooo,,
##,,###..""....,,,,,,,,
#bbbbbb#.""%%%%,,,,,,,,
#bbbbbbb.....:%,,ooo,,,
#bFbSbSb,,,,,:%,,,,,,,,
#bbbbbbb,,,,,:%,,,,,,,,
#bbSbbbb.....:%::::::::
#bbbbbb#.%%%%%%:o::o:::
##,,,###.""....::::::::
#,,,,,,,,,,,,..##::##..
#,%%%%%%%,,""..,,,,,,..
#,%::::::%,""..,,oo,,.%
#,%:o::o:%,.%%.,,,,,,.%
#,::::::::,.%%.,,,,,,.%
#,%::::::%,....,,oo,,..
#,%%%::%%%,,,,,,,,,,,..
#.."".,,,..""".....e"""
#######################
`));

// Al barri, els parells d'objectes aparcats al carrer són cotxes (es fa després de la simetria perquè cap quede partit al revés)
{
  const barri = maps.find(m => m.name === 'El barri');
  const parked = (x, y) => { const id = barri.o[y][x]; return !!id && barri.theme.props.includes(id) && barri.g[y][x] === T('Asfalt'); };
  const paints = ['roig', 'blau', 'groc', 'blanc'];
  let cars = 0;
  for (let y = 0; y < barri.h; y++) for (let x = 0; x + 1 < barri.w; x++) {
    if (!parked(x, y) || !parked(x + 1, y)) continue;
    const paint = paints[(y * 3 + x) % paints.length];
    barri.o[y][x] = 'Moderns/Cotxe_' + paint + '_esq'; barri.o[y][x + 1] = 'Moderns/Cotxe_' + paint + '_dre';
    cars++; x++;
  }
  if (cars < 4) throw new Error('al barri només he posat ' + cars + ' cotxes');
}
module.exports = maps;

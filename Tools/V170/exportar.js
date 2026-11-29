// Escriu PvpMaps.g.cs i les miniatures del selector amb els 15 mapes
const fs = require('fs'), path = require('path');
const { check, render, border, addShops } = require('./mapkit.js');
const maps = [...require('./mapes-equips.js'), ...require('./mapes-royale.js'), ...require('./mapes-ampliacio.js')];
let bad = 0; for (const m of maps) { border(m); check(m); addShops(m); const e = check(m); if (e.length) { console.log(m.name, e.slice(0, 4)); bad += e.length; } }
if (bad) process.exit(1);
const W = path.resolve(__dirname, '../../Assets') + '/';
const ids = [...new Set(maps.flatMap(m => [...m.g.flat(), ...m.o.flat()]).filter(Boolean))].sort();
const letters = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789!#$%&()*+,-/:;<=>?@[]^_{|}~' + Array.from({ length: 96 }, (_, i) => String.fromCharCode(0x100 + i)).join('');
if (ids.length > letters.length) throw new Error('massa blocs: ' + ids.length);
const code = id => id ? letters[ids.indexOf(id)] : '.';
const rows = g => g.slice().reverse().map(r => '"' + r.map(code).join('') + '"');   // fila 0 del joc = BAIX
const str = s => JSON.stringify(s);
const v2 = (m, p) => `new Vector2Int(${p[0]}, ${m.h - 1 - p[1]})`;
const list = (m, ps) => ps.length ? `new[] { ${ps.map(p => v2(m, p)).join(', ')} }` : 'System.Array.Empty<Vector2Int>()';
fs.mkdirSync(W + 'Resources/PvpMaps', { recursive: true });
let cs = `using UnityEngine;

// GENERAT per l'eina de mapes (v1.7). Els mapes PvP del joc: fila 0 = baix del mapa.
public static partial class PvpMaps
{
    static readonly string[] Blocks =
    {
${ids.map(i => `        "${i}",`).join('\n')}
    };
    const string Alphabet = ${str(letters.slice(0, ids.length))};

    static readonly Definition[] All =
    {
`;
maps.forEach((m, n) => {
  const thumb = 'mapa' + String(n).padStart(2, '0');
  render(m, W + 'Resources/PvpMaps/' + thumb + '.png', 6, false);
  cs += `        new Definition
        {
            name = ${str(m.name)}, mode = RoomMode.${m.mode}, thumbnail = "${thumb}",
            info = ${str(m.info)},
            ground = new[] { ${rows(m.g).join(',\n                ')} },
            objects = new[] { ${rows(m.o).join(',\n                ')} },
            nexus = ${list(m, m.marks.nexus ? [m.marks.nexus, m.red.nexus] : [])},
            flags = ${list(m, m.marks.flag ? [m.marks.flag, m.red.flag] : [])},
            spawnsBlue = ${list(m, m.marks.spawns)},
            spawnsRed = ${list(m, m.red.spawns)},
            items = new Vector3Int[] { ${m.items.map(([x, y, k]) => `new Vector3Int(${x}, ${m.h - 1 - y}, ${k})`).join(', ')} },
            chests = new MapChest[] { ${m.marks.chests.map(c => `new MapChest { x = ${c[0]}, y = ${m.h - 1 - c[1]}, rarity = "${c[2]}" }`).join(', ')} },
            merchants = ${list(m, m.marks.merchants)}
        },
`;
});
cs += '    };\n}\n';
fs.writeFileSync(W + 'Scripts/Pvp/PvpMaps.g.cs', cs.replace(/\n/g, '\r\n'), 'utf8');
console.log(`PvpMaps.g.cs: ${maps.length} mapes, ${ids.length} blocs; miniatures a Resources/PvpMaps`);

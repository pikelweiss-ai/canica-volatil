// La base blava dels mapes PvP: una catifa a joc amb la roja (així no es confon amb l'aigua)
const fs = require('fs'), crypto = require('crypto');
const { read, write } = require('./png.js');
const W = 'C:/Users/Usuario/Documents/Unity/Canica Alpha/Builds/V162V2-worktree/Assets/';
const source = W + 'Resources/Pixel/Blocs/Cataleg/Terres/Catifa_vermella.png';
const im = read(source);
const dir = W + 'Resources/Pixel/PvpTerres/';
fs.mkdirSync(dir, { recursive: true });
write(dir + 'CatifaBlava.png', im.W, im.H, (x, y) => {
  const o = (y * im.W + x) * 4, r = im.px[o], g = im.px[o + 1], b = im.px[o + 2], a = im.px[o + 3];
  return r > g * 1.7 ? [b, Math.min(255, g + Math.round(r * .2)), r, a] : [r, g, b, a]; // només els rojos; el daurat es queda
});
const metaPath = dir + 'CatifaBlava.png.meta';
if (!fs.existsSync(metaPath)) fs.writeFileSync(metaPath, fs.readFileSync(source + '.meta', 'utf8').replace(/guid: \w+/, 'guid: ' + crypto.randomBytes(16).toString('hex')).replace(/Catifa_vermella/g, 'CatifaBlava'));

// El joc: als mapes PvP, la rajola blava de les bases es dibuixa com la catifa blava
const file = W + 'Scripts/Dungeon/DungeonGenerator.cs';
let cs = fs.readFileSync(file, 'utf8');
const from = 'tile.sprite = cell.resolvedSprite != null ? cell.resolvedSprite : block.sprite;';
if (cs.split(from).length !== 2) throw new Error('no trobe la línia del sprite');
const eol = cs.includes('\r\n') ? '\r\n' : '\n';
cs = cs.replace(from, from + eol + '            if (pvp && block.id == "Terres/Rajola_blava") tile.sprite = Resources.Load<Sprite>("Pixel/PvpTerres/CatifaBlava") ?? tile.sprite; // base blava: catifa, no es confon amb l\'aigua');
fs.writeFileSync(file, cs);

// I a les miniatures
const kit = __dirname + '/mapkit.js';
let k = fs.readFileSync(kit, 'utf8');
const old = "const cache = {}; const img = id => cache[id] || (cache[id] = blocks[id].file ? read(blocks[id].file) : null);";
if (k.split(old).length !== 2) throw new Error('no trobe img');
k = k.replace(old, "const cache = {}; const img = id => cache[id] || (cache[id] = id === 'Terres/Rajola_blava' ? read('" + dir + "CatifaBlava.png') : blocks[id].file ? read(blocks[id].file) : null);");
fs.writeFileSync(kit, k);
console.log('catifa blava feta');

// Comprova els mapes i en fa les imatges: node provar-mapes.js <fitxer de mapes> [prefix]
const path = require('path');
const { check, render, border, addShops } = require('./mapkit.js');
let maps;
try { maps = require(path.resolve(process.argv[2])); } catch (e) { console.log(e.message); process.exit(1); }
const prefix = process.argv[3] || 'm';
let total = 0;
maps.forEach((m, i) => {
  border(m); check(m); addShops(m);
  const errors = check(m);
  total += errors.length;
  console.log(`${i} ${m.name.padEnd(24)} ${m.w}x${m.h} rutes:${m.routes} matolls:${m.stats.bushes} objectes:${m.items.length} cofres:${m.marks.chests.length} mercaders:${m.marks.merchants.length}` + (errors.length ? `  ERRORS(${errors.length}): ${errors.slice(0, 7).join(' | ')}` : '  bé'));
  render(m, path.join(__dirname, `${prefix}-${i}.png`), 14, true);
});
console.log(total ? `${total} errors` : 'tots els mapes passen');

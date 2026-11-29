// Edició exacta de fitxers amb final de línia CRLF o LF.
// Ús: node edit.js <fitxer.js amb module.exports = [[ruta, antic, nou, (vegades)], ...]>
const fs = require('fs');
const list = require(require('path').resolve(process.argv[2]));
const root = 'C:/Users/Usuario/Documents/Unity/Canica Alpha/Builds/V162V2-worktree/';
const files = new Map();
let failed = 0;
for (const [rel, from, to, times = 1] of list) {
  if (!files.has(rel)) {
    const raw = fs.readFileSync(root + rel, 'utf8');
    files.set(rel, { text: raw.replace(/\r\n/g, '\n'), crlf: raw.includes('\r\n') });
  }
  const f = files.get(rel);
  const parts = f.text.split(from);
  if (parts.length - 1 !== times) { console.log(`FALLA ${rel}: ${parts.length - 1} coincidències (n'esperava ${times}): ${from.slice(0, 90)}`); failed++; continue; }
  f.text = parts.join(to);
}
if (failed) { console.log('No s\'ha escrit cap fitxer.'); process.exit(1); }
for (const [rel, f] of files) fs.writeFileSync(root + rel, f.crlf ? f.text.replace(/\n/g, '\r\n') : f.text);
console.log(`OK: ${list.length} canvis en ${files.size} fitxers`);

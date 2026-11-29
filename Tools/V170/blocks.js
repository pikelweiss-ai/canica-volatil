const fs=require('fs'),path=require('path');const {read,write}=require('./png.js');
const root=path.resolve(__dirname, '../../Assets') + '/';
const guid={};(function walk(d){for(const f of fs.readdirSync(d,{withFileTypes:true})){const p=path.join(d,f.name);if(f.isDirectory())walk(p);else if(f.name.endsWith('.png.meta')){const m=fs.readFileSync(p,'utf8').match(/guid: (\w+)/);if(m)guid[m[1]]=p.slice(0,-5);}}})(root+'');
const blocks={};(function walk(d){for(const f of fs.readdirSync(d,{withFileTypes:true})){const p=path.join(d,f.name);if(f.isDirectory())walk(p);else if(f.name.endsWith('.asset')){const t=fs.readFileSync(p,'utf8');const id=(t.match(/^  id: (.*)$/m)||[])[1];if(!id)continue;const sp=t.match(/^  sprite: \{fileID: (-?\d+), guid: (\w+)/m);
blocks[id.replace(/^"|"$/g,'').trim()]={passable:/passable: 1/.test(t),full:/fullBlock: 1/.test(t),damage:+(t.match(/damage: ([\d.]+)/)||[0,0])[1],breakable:/breakable: 1/.test(t),file:sp&&guid[sp[2]]};}}})(root+'Blocks');
module.exports={blocks,read,write};

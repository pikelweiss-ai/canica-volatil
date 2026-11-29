const fs=require('fs');const {read,write}=require('./png.js');
const dir='C:/Users/Usuario/Documents/Unity/Canica Alpha/Builds/V162V2-worktree/Assets/Sprites/';
const names=fs.readdirSync(dir).filter(f=>/^(aiua|auia).*\.png$/.test(f)).sort();
const ims=[];for(const n of names){try{const i=read(dir+n);ims.push([n,i]);console.log(n,i.W+'x'+i.H, fs.readFileSync(dir+n+'.meta','utf8').match(/spritePixelsToUnits: (\d+)/)[1],'ppu', 'mode', fs.readFileSync(dir+n+'.meta','utf8').match(/spriteMode: (\d)/)[1])}catch(e){console.log(n,e.message)}}
const T=128,cols=6;write('aiua-fulla.png',cols*(T+8),Math.ceil(ims.length/cols)*(T+8),(X,Y)=>{const k=Math.floor(Y/(T+8))*cols+Math.floor(X/(T+8)),lx=X%(T+8),ly=Y%(T+8);const e=ims[k];if(!e||lx>=T||ly>=T)return[255,0,255,255];const im=e[1];const o=(Math.floor(ly/T*im.H)*im.W+Math.floor(lx/T*im.W))*4;return im.px[o+3]>20?[im.px[o],im.px[o+1],im.px[o+2],255]:[255,255,255,255];});

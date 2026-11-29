// Passa els fotogrames del vídeo a pixel art: fons fora, paleta curta (el color que més es repetix, sense mescles borroses),
// les ratlles negres es conserven i es tanca el contorn. Totes les postures van al MATEIX llenç, amb els peus
// al mateix punt, perquè no boten en canviar.  us: node pixel.js <eixida>
const fs=require('fs'),zlib=require('zlib'),cp=require('child_process'),path=require('path');
const FF='C:/Users/Usuario/AppData/Local/Microsoft/WinGet/Packages/Gyan.FFmpeg_Microsoft.Winget.Source_8wekyb3d8bbwe/ffmpeg-9.0.2-full_build/bin/ffmpeg.exe';
const W=480,H=512,DIR=__dirname,OUT=path.resolve(process.argv[2]||'final');
const TALL=96, SIDE=128, FOOT=16;   // alçada del personatge, costat del llenç i files lliures davall dels peus
const load=n=>cp.execFileSync(FF,['-v','error','-i',path.join(DIR,'f',String(n).padStart(3,'0')+'.png'),'-f','rawvideo','-pix_fmt','rgb24','-'],{maxBuffer:1<<26});
const lum=(r,g,b)=>.299*r+.587*g+.114*b;
// fons = el que s'alcança des de les vores amb el gris del fons
function mask(px){const bg=[px[0],px[1],px[2]],m=new Uint8Array(W*H).fill(1),q=[];
 const diff=i=>Math.abs(px[i*3]-bg[0])+Math.abs(px[i*3+1]-bg[1])+Math.abs(px[i*3+2]-bg[2]);
 const add=i=>{if(m[i]&&diff(i)<17){m[i]=0;q.push(i)}};
 for(let x=0;x<W;x++){add(x);add((H-1)*W+x)}for(let y=0;y<H;y++){add(y*W);add(y*W+W-1)}
 while(q.length){const i=q.pop(),x=i%W,y=i/W|0;if(x)add(i-1);if(x<W-1)add(i+1);if(y)add(i-W);if(y<H-1)add(i+W)}
 for(let i=0;i<W*H;i++)if(m[i]&&diff(i)<5)m[i]=0; // forats de fons tancats entre els dits
 return m}
const cache=new Map();
const frame=n=>{if(!cache.has(n)){const px=load(n);cache.set(n,{px,m:mask(px)})}return cache.get(n)};
function box(n){const{m}=frame(n);let x0=W,y0=H,x1=0,y1=0;for(let i=0;i<W*H;i++)if(m[i]){const x=i%W,y=i/W|0;if(x<x0)x0=x;if(x>x1)x1=x;if(y<y0)y0=y;if(y>y1)y1=y}return{x0,y0,x1:x1+1,y1:y1+1}}
const INK=[22,10,8];
const SKIN=[[240,128,87],[214,108,70],[184,86,56],[247,160,124],[255,214,196],[255,255,255],[226,220,218],[222,28,34],[150,14,20],[92,32,22],[240,128,140],[150,100,80]];
const CONFETTI=[[128,30,128],[32,0,170],[0,196,40],[250,44,176],[240,250,184],[236,48,0],[186,224,0],[20,128,176],[40,32,140]];
const near=(c,pal)=>{let b=0,bd=1e9;for(let i=0;i<pal.length;i++){const p=pal[i],d=2*(c[0]-p[0])**2+4*(c[1]-p[1])**2+3*(c[2]-p[2])**2;if(d<bd){bd=d;b=i}}return b};
const idle=box(81),scale=(idle.y1-idle.y0)/TALL;
// place: quin punt del vídeo cau en quin punt del llenç. 'own' centra cada postura i la posa damunt la línia de terra;
// 'video' respecta el moviment del vídeo respecte de la postura quieta; 'spin' gira la postura sobre el seu centre.
function placement(n,mode,lift){const b=box(n),ax=SIDE/2,ay=SIDE-FOOT;
 if(mode==='video')return{sx:(idle.x0+idle.x1)/2,sy:idle.y1,tx:ax,ty:ay};
 if(mode==='spin')return{sx:(b.x0+b.x1)/2,sy:(b.y0+b.y1)/2,tx:ax,ty:ay-TALL*.42-lift};
 return{sx:(b.x0+b.x1)/2,sy:b.y1,tx:ax,ty:ay}}
function pixelate(n,mode,{turn=0,lift=0,party=false}={}){const{px,m}=frame(n),p=placement(n,mode,lift);
 const out=Buffer.alloc(SIDE*SIDE*4),pal=party?SKIN.concat(CONFETTI):SKIN,SAMPLES=6;
 const a=-turn*Math.PI/180,cos=Math.cos(a),sin=Math.sin(a);
 for(let ty=0;ty<SIDE;ty++)for(let tx=0;tx<SIDE;tx++){
  let fg=0,dark=0;const total=SAMPLES*SAMPLES,votes=new Array(pal.length).fill(0);
  for(let j=0;j<SAMPLES;j++)for(let k=0;k<SAMPLES;k++){
   const dx=(tx+(k+.5)/SAMPLES-p.tx)*scale,dy=(ty+(j+.5)/SAMPLES-p.ty)*scale;
   const x=Math.floor(p.sx+dx*cos-dy*sin),y=Math.floor(p.sy+dx*sin+dy*cos);
   if(x<0||y<0||x>=W||y>=H)continue;const i=y*W+x;if(!m[i])continue;fg++;
   const c=[px[i*3],px[i*3+1],px[i*3+2]];
   if(lum(...c)<52&&Math.max(...c)<95&&!(party&&c[2]>110)){dark++;continue}votes[near(c,pal)]++}
  if(fg/total<.46)continue;
  let color;
  // a la cara (la part de dalt) les ratlles són molt fines: es conserven amb menys cobertura
  const thin=!party&&ty<SIDE-FOOT-TALL*.55?.22:.29;
  if(dark/fg>=thin)color=INK;else{let best=0;for(let k=1;k<pal.length;k++)if(votes[k]>votes[best])best=k;color=pal[best];
   if((votes[5]+votes[6])/fg>=.34)color=pal[5];else if((votes[7]+votes[8])/fg>=.36)color=pal[votes[7]>=votes[8]?7:8]}
  out.set([...color,255],(ty*SIDE+tx)*4)}
 // tanca el contorn: el buit que toca pell passa a tinta (el confeti no es contorneja)
 const copy=Buffer.from(out);
 const skinAt=(x,y)=>{if(x<0||y<0||x>=SIDE||y>=SIDE)return false;const i=(y*SIDE+x)*4;if(!copy[i+3])return false;
  return SKIN.slice(0,4).some(c=>copy[i]===c[0]&&copy[i+1]===c[1]&&copy[i+2]===c[2])};
 for(let y=0;y<SIDE;y++)for(let x=0;x<SIDE;x++){if(copy[(y*SIDE+x)*4+3])continue;
  if(skinAt(x+1,y)||skinAt(x-1,y)||skinAt(x,y+1)||skinAt(x,y-1))out.set([...INK,255],(y*SIDE+x)*4)}
 // els foradets tancats dins del dibuix (soroll del vídeo entre els dits) es tapen amb tinta
 const seen=new Uint8Array(SIDE*SIDE);
 for(let i=0;i<SIDE*SIDE;i++){if(seen[i]||out[i*4+3])continue;const hole=[i];seen[i]=1;let open=false;
  for(let h=0;h<hole.length;h++){const q=hole[h],x=q%SIDE,y=q/SIDE|0;if(!x||!y||x===SIDE-1||y===SIDE-1)open=true;
   for(const[dx,dy]of[[1,0],[-1,0],[0,1],[0,-1]]){const X=x+dx,Y=y+dy;if(X<0||Y<0||X>=SIDE||Y>=SIDE)continue;const k=Y*SIDE+X;if(!seen[k]&&!out[k*4+3]){seen[k]=1;hole.push(k)}}}
  if(!open&&hole.length<=14)for(const q of hole)out.set([...INK,255],q*4)}
 return out}
const CRC=new Int32Array(256).map((_,n)=>{let c=n;for(let k=0;k<8;k++)c=c&1?0xedb88320^(c>>>1):c>>>1;return c});
function png(w,h,data){const chunk=(t,d)=>{const b=Buffer.concat([Buffer.from(t),d]);let c=-1;for(const v of b)c=CRC[(c^v)&255]^(c>>>8);const o=Buffer.alloc(b.length+8);o.writeUInt32BE(d.length,0);b.copy(o,4);o.writeUInt32BE((c^-1)>>>0,b.length+4);return o};
 const ih=Buffer.alloc(13);ih.writeUInt32BE(w,0);ih.writeUInt32BE(h,4);ih[8]=8;ih[9]=6;
 const raw=Buffer.alloc((w*4+1)*h);for(let y=0;y<h;y++)data.copy(raw,y*(w*4+1)+1,y*w*4,(y+1)*w*4);
 return Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),chunk('IHDR',ih),chunk('IDAT',zlib.deflateSync(raw,{level:9})),chunk('IEND',Buffer.alloc(0))])}
fs.mkdirSync(OUT,{recursive:true});
const made=new Map();
const put=(name,data)=>{fs.writeFileSync(path.join(OUT,name+'.png'),png(SIDE,SIDE,data));made.set(name,data)};
put('quiet',pixelate(81,'own'));put('parpelleig',pixelate(91,'own'));put('ajupit',pixelate(11,'own'));
[25,29,33,37,41,45,49,53].forEach((n,i)=>put('camina'+i,pixelate(n,'own')));
// volantina: una volta sencera cap avant a partir de la postura neta del salt, pujant i baixant
[[0,6],[72,17],[144,24],[216,17],[288,6]].forEach(([turn,lift],i)=>put('gir'+i,pixelate(55,'spin',{turn,lift})));
// el like entre confeti, tal com ix al vídeo
[64,66,68,69,71,72].forEach((n,i)=>put('like'+i,pixelate(n,'video',{party:true})));
// ---------- mostres per a ensenyar ----------
const ZOOM=4;
function canvas(w,h,bg){const b=Buffer.alloc(w*h*4);for(let i=0;i<w*h;i++)b.set(bg,i*4);return b}
function blit(dst,dw,dh,src,ox,oy,zoom,flip){for(let y=0;y<SIDE;y++)for(let x=0;x<SIDE;x++){const s=(y*SIDE+(flip?SIDE-1-x:x))*4;if(!src[s+3])continue;
 for(let j=0;j<zoom;j++)for(let i=0;i<zoom;i++){const X=ox+x*zoom+i,Y=oy+y*zoom+j;if(X>=0&&Y>=0&&X<dw&&Y<dh)src.copy(dst,(Y*dw+X)*4,s,s+4)}}}
const names=[...made.keys()],cols=6,cell=SIDE*3,sw=cols*cell,sh=Math.ceil(names.length/cols)*cell;
const sheet=canvas(sw,sh,[86,164,76,255]);names.forEach((n,k)=>blit(sheet,sw,sh,made.get(n),(k%cols)*cell,(k/cols|0)*cell,3,false));
fs.writeFileSync(path.join(OUT,'..','full.png'),png(sw,sh,sheet));
// escena animada com en joc (12 fotogrames per segon): quiet, camina a la dreta, volantina i like, camina a l'esquerra (espill), like
const GW=880,GH=SIDE*ZOOM,seq=[];let pos=40;
const add=(name,flip,step=0,times=1)=>{for(let t=0;t<times;t++){pos+=step;seq.push({name,flip,pos})}};
const stop=flip=>{[0,1,2,3,4].forEach(i=>add('gir'+i,flip,(flip?-1:1)*8));[0,1,2,3,4,5].forEach(i=>add('like'+i,flip,0,i===5?5:i>=3?2:1));add('quiet',flip,0,8);add('parpelleig',flip,0,2);add('quiet',flip,0,5)};
add('quiet',false,0,8);for(let r=0;r<3;r++)for(let w=0;w<8;w++)add('camina'+w,false,13);stop(false);
for(let r=0;r<3;r++)for(let w=0;w<8;w++)add('camina'+w,true,-13);stop(true);
const gif=path.join(OUT,'..','escena');fs.mkdirSync(gif,{recursive:true});
seq.forEach((s,i)=>{const b=canvas(GW,GH,[86,164,76,255]);blit(b,GW,GH,made.get(s.name),s.pos,0,ZOOM,s.flip);fs.writeFileSync(path.join(gif,String(i).padStart(3,'0')+'.png'),png(GW,GH,b))});
console.log('fotogrames',made.size,'llenç',SIDE,'escena',seq.length,'posicio final',pos);

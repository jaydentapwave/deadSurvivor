// Author at one texel per pixel. Rendering is independent of the Unity importer.
const fs=require('node:fs'),{PNG}=require('pngjs'),{cells}=require('../../art/direction/forest-grid-1228/catalog.cjs');
const out='output/verification/forest-pack-live/';
fs.mkdirSync(out,{recursive:true});
const src=fs.readFileSync(__dirname+'/../../art/direction/forest-trio-1228/view.html','utf8');
const keys='01234abcdeKLMNOPQRSTuvwxyABCDEFGHIJklmno';
const colors=src.split('const ramps=[')[1].split('].join')[0].match(/[a-f0-9]{6}/g);
const palette=Object.fromEntries(colors.map((s,i)=>[keys[i],Buffer.from(s,'hex')]));
// 01234 plum, abcde steel, KLMNO bark, PQRST hide, uvwxy leaf,
// ABCDE ember, FGHIJ ivory, klmno copper.
function draw(id,fn){
 const mask=['11','11','11'],w=mask[0].length*16,h=mask.length*16;
 const a=Array.from({length:h},()=>Array(w).fill('.'));
 const p=(x,y,k)=>{if(!palette[k]||x<0||x>=w||y<0||y>=h)throw Error(id+' '+x+' '+y+' '+k);a[y][x]=k};
 function stamp(x,y,s,flip=false){
  s.split('/').forEach((r,j)=>[...r].forEach((k,i)=>{if(k!=='.'){p(x+i,y+j,k);if(flip)p(w-1-x-i,y+j,k)}}));
 }
 function mirror(x,y,s){stamp(x,y,s,true)}
 function line(x,y,X,Y,k){
  const n=Math.max(Math.abs(x-X),Math.abs(y-Y),1);
  for(let i=0;i<=n;i++)p(Math.round(x+(X-x)*i/n),Math.round(y+(Y-y)*i/n),k);
 }
 function box(x,y,W,H,k){for(let j=0;j<H;j++)line(x,y+j,x+W-1,y+j,k)}
 fn({stamp,mirror,line,box,p});
 const img=new PNG({width:w,height:h});
 const at=(x,y)=>a[y]?.[x]??'.';
 const used=new Set();
 for(let y=0;y<h;y++)for(let x=0;x<w;x++){
  let k=at(x,y);
  if(k==='.'&&at(x,y-1)!=='.')k='0';
  if(k==='.'&&(at(x-1,y)!=='.'||at(x+1,y)!=='.'))k='1';
  if(k==='.'&&at(x,y+1)!=='.')k='2';
  if(k==='.')continue;
  if(mask[y>>4][x>>4]!=='1')throw Error(id+' spill at '+x+','+y);
  used.add((y>>4)*4+(x>>4));img.data.set([...palette[k],255],4*(y*w+x));
 }
 if(used.size!==cells(mask).length)throw Error(id+' empty cell');
 fs.writeFileSync(out+id+'.png',PNG.sync.write(img));
}
function pole(t,end,style='wood'){
 const {stamp,line}=t;
 for(let y=10;y<end-3;y++){
  const x=style==='fire'?Math.round(5.7+1.15*Math.sin(y*.34)):6;
  stamp(x,y,style==='black'?'dcb1':style==='fire'?['RMML','SLML','NMLK','RMML'][y%4]:'RMLK');
 }
 for(let y=end-21;y<end-9;y+=4)stamp(5,y,'STORM/RNMMQ/.LML/.MLL');
 stamp(5,end-5,'.SRM/ISTON/QMLML/.OSM/..N');
}
draw('banner',t=>{
 pole(t,46);
 // A hanging standard keeps the cloth in both columns below the crossbar.
 for(let y=12;y<=36;y++){
  const x=12+Math.round(Math.sin(y/5));
  const inset=Math.max(0,y-30);
  for(let k=0;k<15;k++){
   if(Math.abs(k-7)<inset)continue;
   t.p(x+k,y,k===0||k===14?'M':k===1||k===13?'R':k<5?'C':k<10?'B':'D');
  }
 }
 t.stamp(16,17,'...I/..IJI/.IJJJI/IJJJJJI/.IJJJI/..IJI/...I/...I/...I/...I');
 t.stamp(5,1,'..T/.ISI/.ONM/..R');
 t.box(9,5,20,7,'C');t.box(10,7,11,6,'B');t.box(17,6,8,7,'D');
 t.stamp(7,4,'STTTIISSSSSNNOOOTITTSNM/RRRMMNMMMLLLLNNNMMMQQPQ');
 t.stamp(10,6,'NDO....NR....DDON/MC....SII....DCN/NC...SJIIE...DCN/NC..SJJIIIT..DCN/NC...NIIIT...DBN/MC....SIT....CN/ONDOO..I...ONRQ/SRRRNSSSRSONL');
 t.stamp(4,4,'TOONOM/RMLNML/.SSRM/.QLNL/.RMLQ/ITONSN/.RQLM/.MQLM');
});

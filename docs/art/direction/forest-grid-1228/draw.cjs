// Author at one texel per pixel. Rendering is independent of the Unity importer.
const fs=require('node:fs'),{PNG}=require('pngjs'),{changes,cells}=require('./catalog.cjs');
const out='output/verification/forest-grid-1228/new/';
fs.mkdirSync(out,{recursive:true});
const src=fs.readFileSync(__dirname+'/../forest-trio-1228/view.html','utf8');
const keys='01234abcdeKLMNOPQRSTuvwxyABCDEFGHIJklmno';
const colors=src.split('const ramps=[')[1].split('].join')[0].match(/[a-f0-9]{6}/g);
const palette=Object.fromEntries(colors.map((s,i)=>[keys[i],Buffer.from(s,'hex')]));
// 01234 plum, abcde steel, KLMNO bark, PQRST hide, uvwxy leaf,
// ABCDE ember, FGHIJ ivory, klmno copper.
function draw(id,fn){
 const mask=changes[id],w=mask[0].length*16,h=mask.length*16;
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
draw('firestaff',t=>{
 pole(t,62,'fire');
 t.stamp(1,1,'.......N/......OE/.....NED...N/..R..DOD..NS/.OS.CEJED.SQ/.RM.DEJOEBNM/.QRCOJTECCMQ/.MNDEIOEDLON/..QMDODCLNS/..NQMBLQOSL/...SMSORL/...LQQNNQ/....ISTO/....NMLM');
 t.stamp(3,15,'..STSOM/.ONRML/CMQML/CBOQ/DB/C');
 t.stamp(9,20,'...xy/..xyw/.xxw/wv');
 t.stamp(4,27,'..RNML/.MONM/.NLML/SNM/MS/L');
});
draw('meteorstaff',t=>{
 pole(t,46,'black');
 t.stamp(1,1,'...I.....T/..Tc.....eS/.Sd..TI...dO/.Oc.OJEO..bN/SdcODmooEbcQ/TabCmoJmCcbN/SdcBCDmCBbcR/.SeacBBabcT/.NTdcbabcSO/..NRIeeISM/...QRONML/....RMLM/...TSTORM/....NOQM');
 t.stamp(3,15,'..decb/.STNNRM/.MQLLQ/MQ..RM/ML..QL/L....K');
});
draw('wand',t=>{
 pole(t,46);
 t.stamp(1,2,'.....TIO/...TTNNRSO/..TOQcdeQRO/.SRcdIIJebNT/.ObbeJIccbaR/TScdJIeeeebO/SQbceIIJecbN/.NaabcJIdcS/.RObeJIcbMO/..ORdeccQN/...RIORNQ/...LNTONL/....RMLK/...TSTONM');
 t.stamp(5,18,'..SSR/.SOOML/.NNQL/.LMM/.RML');
});
draw('quiver',({stamp,box,line})=>{
 stamp(1,1,'..I....x/..IH..xy..e/.TIH..xyw.de/.SIH.wywv.de/..SM.wxw.cd/..RM..R.cd/..ML..N.d/..ML..M.R/..LM..L.M');
 box(3,11,10,15,'L');box(4,12,6,13,'M');box(5,13,2,12,'N');
 for(let i=0;i<3;i++)line(3,20+i,12,14+i,'QSM'[i]);
 stamp(2,10,'STITSSSSNONM/RNMMLMNNMMML/.LKLLLKKLLL');
 stamp(3,24,'NRSSMMNRML/ONNTSONNNM/.MLRQMLMQ/.QNNMLMQ/..MLLLL');
});
draw('axe',t=>{
 pole(t,46);
 t.stamp(4,1,'.STTTN/.RMNMQ/.MLLLL');
 t.stamp(2,2,'..................cd..e/..TTSO...........deddcde/.SNNNMRSSSSSTTIIedddccce/TQMLMLNNNROOOORbbaaabcdde/RLMLKbcccdddbbaabbcccddee/.cbcdcccbbaaaabcbbcccdeII/..RMNNQLLLLLNNNccccddeIIJ/..OQSO..........ccddeIIJ/..RLML...........ddeIIJ/...ML...........deIIJJ/...............eIIJJ/.............cdeIJ/............bdIJ');
 t.stamp(4,4,'.TIINQ/.RRQML/.OMwMQ/.RMQLM/.QMLML/TISRNON/RLMLML');
});
draw('banner',t=>{
 pole(t,46);
 t.stamp(5,1,'..T/.ISI/.ONM/..R');
 t.box(9,5,20,7,'C');t.box(10,7,11,6,'B');t.box(17,6,8,7,'D');
 t.stamp(7,4,'STTTIISSSSSNNOOOTITTSNM/RRRMMNMMMLLLLNNNMMMQQPQ');
 t.stamp(10,6,'NDO....NR....DDON/MC....SII....DCN/NC...SJIIE...DCN/NC..SJJIIIT..DCN/NC...NIIIT...DBN/MC....SIT....CN/ONDOO..I...ONRQ/SRRRNSSSRSONL');
 t.stamp(4,4,'TOONOM/RMLNML/.SSRM/.QLNL/.RMLQ/ITONSN/.RQLM/.MQLM');
});
function vessel(t,lamp){
 const {mirror,line,box,stamp}=t;
 mirror(9,1,'....TTI/..SRQNN/.SMQ/NM/SL/RM/QQ');
 box(7,12,18,14,'Q');
 mirror(3,7,'........STION/......TNNRNMM/.....SINNMLLK/...STNNRQQMMQ/.TITIONSSSRON/RRMLMLLLLLLLL/.KMLL');
 if(lamp){
  box(8,14,16,11,'C');box(10,15,12,9,'D');box(12,16,8,8,'E');
  stamp(12,15,'.....J/....JJ/...TJT/..IJJI/.IJJJI/.TIJJIT/..IJIJ/...IT');
  mirror(5,13,'.QSNM/.RMLM/.QMLM/.QMLM/.RMLM/.RMLM/.QMLM/.RMLM/.QMLM/.RMLM/.QMLM/.NMLM');
 }else{
  mirror(2,11,'...TIITSSSONNN/..RRNRNMMLMLMQ/.QSTIIIISTONNN/RNMLNMLMLMLMML/.QNNMLLMMMNNSO/..LLMLLLKKLMLK');
  for(let j=0;j<9;j++){
   const start=5+Math.floor(j*j/18);
   line(start,17+j,31-start,17+j,'NRSRMMMLL'[j]);
   for(let x=start+1;x<30-start;x++)if((x+j)%5===0)t.p(x,17+j,'Q');
  }
  stamp(12,17,'..ITO/.SOxON/TOxywxN/RNwxvwM/.RMLMN/..RML');
 }
 mirror(5,25,'.STIONNRSSO/RNNMMLLMMLM/.QKLKLKLLKK/...STINROOM/..LNMMLQQLK');
}
draw('lantern',t=>vessel(t,true));draw('censer',t=>vessel(t,false));
function shirt({box,mirror,line,stamp},hues){
 const [shadow,dark,mid,lit,glint]=hues;
 for(let y=3;y<=14;y++){
  const edge=Math.max(3,15-2*(y-3));
  for(let x=edge;x<48-edge;x++){
   const u=Math.min(x,47-x);
   stamp(x,y,u<7?dark:u<14?mid:u<17?shadow:u<21?dark:mid);
  }
 }
 box(17,12,14,17,dark);box(19,12,9,16,mid);line(20,12,20,26,lit);
 mirror(3,2,'..........STOORSS/........ISHMMRNQQ/......SOORNQMLMQ/....TSNRQKL.SML/..STNMQL....NMQ/.ONMQ.......NML/.NM.........NML');
 mirror(3,11,'..SRS/...NRSOL/....QNMNSR/......LQMLL');
 stamp(16,1,'..RTSS....SSTR/..NMQK1111QLON/..RSMKLaaKLMNR/...RSMQ11QMSN/....RMNLLNMQ/.....LSRNRL/......LNRL');
 if(hues==='KLMNS'){
  line(24,9,24,28,'L');line(25,9,25,28,'S');
  for(let y=10;y<20;y+=4)stamp(21,y,'LQTNMQ/..ML');
 }else{
  mirror(17,7,'..TSL/..RSL/...SN/....NL/....RN/.....TQ/.....NS/......R');
  stamp(21,10,'..TS/.ONSO/ROxywM/.QwvN/..NL');
 }
 stamp(17,19,'RNSSNNTTSNNNMQ/MMLMSTQQOMMLLQ/LLMLNOwLNMMLLM/KLLLQNNNRLLKLK');
 mirror(17,27,'STRSSNM/MMLLLKL/.RRONR/');
}
draw('leather',t=>shirt(t,'KLMNS'));
draw('robe',t=>shirt(t,'abcde'));
draw('vestment',t=>shirt(t,'FGHIJ'));

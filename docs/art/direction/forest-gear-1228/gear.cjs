// Original pixel drawings. Each letter is one texel from the forest cast palette.
const fs=require('node:fs'),{PNG}=require('pngjs');
const root=__dirname, out=root+'/icons';
fs.mkdirSync(out,{recursive:true});
const src=fs.readFileSync(root+'/../forest-trio-1228/view.html','utf8');
const keys='01234abcdeKLMNOPQRSTuvwxyABCDEF GHIJklmno'.replace(' ','');
const colors=src.split('const ramps=[')[1].split('].join')[0].match(/[a-f0-9]{6}/g);
if(colors.length!==keys.length)throw Error('Palette');
const palette=Object.fromEntries(colors.map((s,i)=>[keys[i],Buffer.from(s,'hex')]));
// 01234 plum, abcde steel, KLMNO bark, PQRST hide, uvwxy leaf,
// ABCDE ember, FGHIJ ivory, klmno copper
function art(name,w,h,draw,icon=true){
 const layer=Array.from({length:h},()=>Array(w).fill('.'));
 const p=(x,y,k)=>{if(!palette[k])throw Error(k); if(x<0||x>=w||y<0||y>=h)throw Error(name+' '+x+','+y);layer[y][x]=k};
 const row=(x,y,s)=>[...s].forEach((k,i)=>{if(k!=='.')p(x+i,y,k)});
 const stamp=(x,y,s)=>s.trim().split('/').forEach((r,i)=>row(x,y+i,r));
 const mirror=(x,y,s)=>{stamp(x,y,s);s.trim().split('/').forEach((r,i)=>row(w-x-r.length,y+i,[...r].reverse().join('')))};
 const line=(x,y,X,Y,k)=>{const n=Math.max(Math.abs(X-x),Math.abs(Y-y),1);for(let i=0;i<=n;i++)p(Math.round(x+(X-x)*i/n),Math.round(y+(Y-y)*i/n),k)};
 draw({p,row,stamp,mirror,line});
 const im=new PNG({width:w,height:h});
 const get=(x,y)=>layer[y]?.[x]??'.';
 const data=icon&&name==='firestaff'?require('../forest-grid-1228/before.json').firestaff:icon&&JSON.parse(fs.readFileSync('Assets/Game/03.Resources/Resources/Data/Item/'+name+'.json'));
 const taken=new Set();
 for(let y=0;y<h;y++)for(let x=0;x<w;x++){
   let k=get(x,y);
   if(k==='.' && get(x,y-1)!=='.')k='0';
   else if(k==='.' && (get(x-1,y)!=='.'||get(x+1,y)!=='.'))k='1';
   else if(k==='.' && get(x,y+1)!=='.')k='2';
   if(k==='.')continue;
   // Warm the leather and wood where they catch the light.
   if(name!=='relic' && k==='N') k='S';
   if(name==='sword'&&y===5&&x>22&&x<31&&k==='I') k='e';
   if(name==='sword'&&x<16&&(k==='R'||k==='O')) k='S';
   const cell=(x>>4)+','+(y>>4);
   if(icon&&!data.shape.some(a=>a.x===(x>>4)&&a.y===(y>>4)))throw Error(name+' exceeds '+cell);
   taken.add(cell);
   im.data.set([...palette[k],255],4*(y*w+x));
 }
 if(icon&&taken.size!==data.shape.length)throw Error('Empty cell');
 fs.writeFileSync((icon?out:root+'/held')+'/'+name+'.png',PNG.sync.write(im));
 console.log(name,w,h,taken.size);
}
art('sword',48,16,({line,p,stamp,row})=>{
 // Polished fuller, cold edge, warm reflection on the bevel.
 line(15,5,37,5,'I');line(15,6,41,6,'e');line(15,7,44,7,'d');
 line(15,8,44,8,'c');line(15,9,41,9,'b');line(15,10,37,10,'d');
 row(36,5,'ee');row(37,6,'IIIIe');row(41,7,'eeIIJ');row(41,8,'ddde');row(37,9,'cccde');
 row(16,6,'ddeeIJJeeeeeII');row(16,7,'bcdddeeddddeeddddddc');row(17,8,'babbcccccccccccc');row(15,10,'HeeeIIeeeeeeedddc');
 stamp(2,6,'.SIQNNMNNMNN/ITRLMLNMMNML/RNQLMLMLLMLL/.QPLKLLKLLKL');
 stamp(11,1,'..ST/..OQ/..NM/.TSL/.ONQMS/RTLQOQ/NTywMQ/MRwvLK/.MNNQL/..MLMN/..MQ/...NQ/...OR');
 stamp(1,6,'.ON/TNM/NvQ/.ML');p(14,7,'x');
});
art('shortbow',48,16,({line,row,mirror,stamp})=>{
 line(3,12,44,12,'H');
 mirror(1,2,'..............STIINRR/...........NOTRRNMMML/.........TRNMMLLLK/.......TRNMLKK/......SOMLK/.....ONML/....RNMK/...RNMK/..SOML/.TNNL/ONLK/NM');
 stamp(19,2,'OSRQRQRQTO/NMLNMLNMLN/MLKMLKMLLM');
 mirror(1,5,'............QN/...........Nx/..........wv/.........xw/.........u');
 mirror(1,9,'..ST/.TQ/SN/RL');
 row(22,12,'GIIH');
});
function crown({stamp,p}){
 stamp(1,1,'.......N/......OE/.....NED...N/..R..DOD..NS/.ON.CEJED.SQ/.RM.DEJOEBNM/.QRCOJTECCMQ/.MNDEIOEDLON/..QMDODCLNS/..NQMBLQOSL/...SMNSORL/...LQQNNQ/....INTR/....RMLM');
 p(8,6,'J');
}
art('firestaff',32,48,t=>{
 const {stamp,line,row}=t;
 stamp(5,14,'..MLM/..NSML/.RMLK/.SMQ/.NQL/..NML/..MNM/...RNM/...QSM/..TNNL/..NMK/.SML/.NMQ/.MNL/..MNM/...NML/...RNL/...QSM/...NML/..RML/..TNM/..RML/.MNL/.QML/.RNL/..QML/..SNNM/...LQNNMMML/.....LMMNNSRRRQQQNM/........KLLMMNRSSSNNMMNN/...........KLQQMLLLMNNSTO/..................KLLLMM');
 stamp(12,35,'..xw..x/..yw.wx/..wxvw/..vww...S/..QNNRRSN/.QMNLNMLL/..NLMLK');
 stamp(5,14,'.STOOR/.RNLML/MRQNM/LLKM/OM/N');
 stamp(3,18,'M/CM/DC/MC/.D/.C');
 crown(t);
});
art('relic',48,32,({mirror,stamp,line})=>{
 mirror(2,2,'TT...............OTR/.IIST...........TNRN/.STJIITSRR....RNSQML/..NTHIIJITSNRSNMLOON/...RSGHHIIHNRSQLNTS/...ISTGHHGQONMQNSR/....NSITHHNNQLNM/.....QIITHRSLQO/......MSIHINMQR/.......RTIHTNS/........LNSINM/..........QTN/...........M');
 stamp(16,5,'......TJIT/....TTONNOST/...ONRQxxwNRO/..NNQxyJyxwLNR/..ORMwyxyxwLMS/..TOLvxxwwvLOS/..QNNLvwwuLMNR/...RNONLLMNON/....LMSITNML/.....QNSNR/......NOM');
 stamp(18,16,'....TTOR/....RMLM/....RNMQ/...ORNMNS/...MQQNML/....RLMQ/....RMLQ/...NONMMR/..SOIITNSR/..NNMwvvML/...QNRNRQ/....QONM/.....SN');
});
function mail({mirror,stamp,p,row}){
 // Flared short sleeves, open collar and linked rows under a leather baldric.
 for(let y=3;y<=28;y++){
   const left=y<6?13-(y-3)*2:y<10?7-(y-6):y<13?4:17;
   for(let x=left;x<48-left;x++){
    const u=Math.min(x,47-x),phase=(x+(y%4<2?0:2))%4;
    const steel=u<9||u===17||u===18||x>27||y>25?'ccbabbbc':u<15||x>24?'ddcbccbc':'eedcccbc';
    p(x,y,steel[(y%2)*4+phase]);
   }
 }
 mirror(3,2,'...........NSTTO/........NSSTQMNM/......RTOONLRQSL/....TSONMLLNMOML/...SNRQKLLLMRNMQ/..TMQK.....MOOML/.SNM.......NNNML/.MQ.......RNOML/..........NMLL/.H.......MLL/ITIG.....MLL/QNNRSH..QLL/.LLLNNQRQL');
 stamp(17,1,'.TII......IIT/.SNMK0000KMNS/.NRQL1111LQRN/..TNRQaaQRNT/..QSNMMMMNSQ/...LQRSSRRQ/....KLNNLK');
 stamp(17,8,'SRM/NONM/.RNML/..RSON/..LRONL/...MSNOQ/....MRTSM/.....MQONM/......LNOSL/.......MSTN/........MNNM/.........LNOQ/..........MNS/...........LM');
 stamp(17,20,'RNNNNOTTSNNNMQ/NMLMSTQQOMMLLQ/MLLLNOwLNMMLLM/KLLLQNNNRLLKLK');
 row(17,28,'ddeeccddcbbccd');row(17,29,'ccdbbcbbcbbaab');
}
art('chainmail',48,32,mail);
const held=root+'/held';
fs.mkdirSync(held,{recursive:true});
// Same design in hand, snapped to the cast's own pixel grid.
function turn(name,w,h,deg,x,y,u,v,scale=1,source=out){
 const im=PNG.sync.read(fs.readFileSync(source+'/'+name+'.png')),dst=new PNG({width:w,height:h});
 const c=Math.cos(deg*Math.PI/180)/scale,s=Math.sin(deg*Math.PI/180)/scale;
 for(let j=0;j<h;j++)for(let i=0;i<w;i++){
   const X=Math.round(x+(i-u)*c+(j-v)*s),Y=Math.round(y+(j-v)*c-(i-u)*s);
   if(X>=0&&Y>=0&&X<im.width&&Y<im.height){
     const k=4*(Y*im.width+X);
     dst.data.set(im.data.subarray(k,k+4),4*(j*w+i));
   }
 }
 fs.writeFileSync(held+'/'+name+'.png',PNG.sync.write(dst));
}
turn('sword',52,35,-27,8,7,10,23);
turn('shortbow',44,52,120,24,3,24,26,.88);
art('firestaff',20,64,t=>{
 const {stamp,line,row}=t;
 line(9,12,9,60,'L');line(10,12,10,60,'M');line(11,12,11,60,'L');
 stamp(8,12,'..QMLN/..RNLQ/.NOMM/.NSL/.RLL/.QML/MNML/MQNL/QMML/.MNL/.MNL/.NNL');
 stamp(8,24,'.STO/.RNM/.MMM/.NMN/.LMQ/.NML/.NML/.RML/.NNL/.RMQ/.NNL/.RML/.NML/.QQM/.NQL/.MQM/.RML/.NML/.QML/.MLL/.NSO/.QNN/.NML/.SNN/.RML/.QML/.NML');
 stamp(8,56,'.RML/.SSR/.MNL/.MQL/.SOM/.MQ');
 stamp(5,14,'.TITOR/.RNRLM/NQNNNM/.C..LM/.DC/.CD/CB/DB/C');
 stamp(12,17,'..y/xxy/yw/v');
 crown(t);
},false);
// Tip the crown away from the face. Keep the grip on the same pixel.
turn('firestaff',42,68,18,10,44,16,46,1,held);
turn('relic',36,26,0,24,21,18,16,.74);
art('chainmail',30,23,({stamp,row,p})=>{
 for(let y=4;y<20;y++)for(let x=6;x<=22;x++){
  const s=x<10||x>18?'cbabbbac':'decbdccc';
  p(x,y,s[(x+2*((y>>1)%2))%4+4*(y%2)]);
 }
 stamp(16,2,'..RN/...QNL/....MLTR/.....SNMO/.....NMMQL/......OdcMQ/......ONccb/......bccc/......MNM');
 stamp(1,1,'.....TIII/....INRNOO/..ISQNNMML/.STNeeddcM/.NRdebccbcN/SRedbcccbcM/TNcccbababL/NcbbabcbacL/QNNRNNMMML/.MLNMLLLK');
 stamp(10,2,'RSS......R/.MNSSRRNSM/..MNQQQML/..LLNNLL');
 stamp(10,5,'NMQ/ONML/RSNN/LOOML/.MRNNL/..MSOM/..LQNSN/...LQNOM/....LNNSL/.....LNRRL/......MNON/.......MMNL');
 stamp(6,14,'ONMNMMNQSRNSOQNNM/MLMQLMLNRIITTMMQL/LLKKMLMQOwvRNLLKL/KKLLLLLMQNNNMLLKK');
 stamp(6,19,'bcdbcddccccbcaabb/.cbbbbcacbabbbab');
},false);

// Each path divides a source portrait into two independently wearable layers.
// Coordinates are in the original 1774 x 887 sheets. The pivot is under the chin.
const cuts = [
 // sheet, left, right, pivot, silhouette seam, iris boxes, color of primary fabric
 [0,30,478,330,484,[[209,475],[250,475],[270,469],[311,483],[351,487],[389,475],[398,461]],[[298,398,326,438],[375,393,395,433]],175],
 [0,480,890,741,479,[[640,474],[667,473],[694,476],[743,481],[796,476]],[[726,400,752,435],[801,396,820,428]],225],
 [0,899,1317,1152,480,[[1062,548],[1073,510],[1105,478],[1151,482],[1215,476],[1232,496]],[[1125,408,1156,434],[1210,404,1231,429]],259],
 [0,1331,1750,1587,490,[[1442,459],[1498,458],[1530,469],[1578,490],[1631,489],[1674,474]],[],348],
 [1,50,430,318,478,[[225,483],[272,475],[324,480],[367,477]],[],351],
 [1,481,876,711,481,[[624,485],[663,479],[723,481],[782,479]],[[765,397,791,431]],215],
 [1,880,1310,1161,481,[[1079,534],[1096,498],[1117,480],[1155,482],[1216,481]],[[1131,414,1163,437],[1214,408,1236,437]],257],
 [1,1332,1745,1582,478,[[1444,456],[1497,458],[1534,472],[1577,477],[1616,482],[1662,474]],[[1540,402,1571,421],[1625,395,1647,415]],98],
 [2,10,468,333,466,[[172,567],[193,560],[222,548],[235,524],[256,520],[257,493],[284,485],[291,466],[307,463],[340,466],[391,464]],[[314,389,344,430],[393,386,410,425]],262],
 [2,470,882,741,466,[[578,539],[641,524],[665,510],[682,478],[700,465],[737,467],[788,466],[794,506]],[[710,390,741,430],[793,388,812,425]],189],
 [2,887,1305,1160,466,[[1040,580],[1083,552],[1074,535],[1083,513],[1105,496],[1118,477],[1138,465],[1210,465],[1234,502]],[[1132,390,1165,430],[1216,388,1239,425]],30],
 [2,1313,1740,1583,466,[[1504,514],[1545,470],[1565,465],[1602,466],[1650,467],[1664,500]],[[1552,390,1582,430],[1637,388,1658,425]],278],
 [3,482,896,735,474,[[604,464],[653,460],[713,472],[750,474],[786,468],[800,448]],[],218],
 [3,943,1297,1140,475,[[1082,466],[1120,470],[1158,475],[1203,475],[1214,450]],[],23],
 [3,1370,1722,1547,474,[[1452,468],[1498,462],[1527,474],[1591,474],[1625,451]],[],276]
];
const names = ['전령','근위병','학자','선장','수행자','정비사','무인','악사','달술사','꽃지기','길잡이','무녀'];
const clothes = ['초록 망토','근위 갑옷','학자의 도포','선장 코트','수행자의 법복','정비복','흑빛 무복','악사의 더블릿','달빛 로브','꽃잎 드레스','살구색 코트','백은 예복','설원 방한복','공방 앞치마','왕실 제복'];
const tones = [1,.8,1,.89,.72,.96,1,.98,1,1,1,1,1,1,1];
const size=600, px=348, py=355;
const canvas=(w=size,h=size)=>Object.assign(document.createElement('canvas'),{width:w,height:h});
const ctx=c=>c.getContext('2d',{willReadFrequently:true});
const raw=[], cache=new Map();
const hairLines=[
 [[214,427],[239,416],[251,446],[271,449],[272,397],[290,379],[313,344],[320,399],[339,390],[357,364],[368,323],[385,334],[406,372]],
 [[604,388],[650,369],[687,371],[687,315],[743,330],[810,314]],
 [[1026,426],[1051,415],[1062,424],[1084,442],[1096,396],[1125,365],[1135,322],[1165,322],[1175,355],[1177,397],[1201,389],[1218,366],[1227,363],[1247,385]],
 [[1448,408],[1498,399],[1515,290],[1591,280],[1654,292]],
 [],[[585,421],[642,418],[672,357],[724,380],[753,346],[799,338]],
 [[1000,394],[1076,417],[1100,384],[1155,376],[1183,353],[1249,316]],
 [[1449,432],[1515,400],[1548,302],[1608,339],[1647,313]],
 [[287,408],[303,381],[350,379],[395,366],[415,371]],
 [[685,406],[708,381],[773,374],[821,375]],
 [[1111,418],[1124,375],[1165,396],[1215,361],[1250,370]],
 [[1524,417],[1536,380],[1600,385],[1653,353],[1669,369]]
];
function boundary(points,x) {
 for(let i=1;i<points.length;i++){
   const [u,v]=points[i], [a,b]=points[i-1];
   if(x<=u) return x<a?b:b+(v-b)*(x-a)/(u-a);
 }
 return points.at(-1)[1];
}
function hue(r,g,b){
 const hi=Math.max(r,g,b),d=hi-Math.min(r,g,b);
 return d===0?-1:((hi===r?(g-b)/d:hi===g?2+(b-r)/d:4+(r-g)/d)*60+360)%360;
}
const inBox=(x,y,box)=>x>=box[0]&&x<=box[2]&&y>=box[1]&&y<=box[3];
function isHair(i,x,y,h,r,g,b) {
 if(i===4)return false;
 if(i===5 && (y<288 || (y<348 && x<668)))return false;
 if(i===3 && y>=418 && b>=g-18 && !inBox(x,y,[1577,429,1648,453])) return true;
 const line=hairLines[i];
 const inFace=x>=line[0][0]&&x<=line.at(-1)[0]&&y>=boundary(line,x);
 if(i===0){
   if(y<325)return true;
   if(x>=203&&x<=413&&y>=325){
    if(x<274&&y<420)return true;
    if(x>=238&&x<=276&&y<=444)return true;
    if(x>313&&x<368&&y<387&&r-g>80)return true;
    if(x<213||x>405)return true;
    if(y>415||inFace)return false;
   }
   return !inFace;
 }
 if(i===8||i===9||i===10){
   if(i===8&&inBox(x,y,[193,307,248,371]))return false;
   if(i===9&&inBox(x,y,[580,285,640,361])&&b>r)return false;
   if(i===10&&inBox(x,y,[920,299,1060,415])&&r>b)return false;
 }
 if(inFace)return false;
 
 if(i===5)return h>=16 && h<63;
 if(i===7)return h>310||h<10;
 if(i===9)return h>295||h<14;
 if(i===10)return h>145&&h<227;
 if(i===2)return !(x<1050&&y>461&&g>r);
 return b>=r-9 || Math.max(r,g,b)-Math.min(r,g,b)<22;
}
// Hands and bare arms share warm hues with leather, so constrain the skin shader spatially.
const exposed=[
 [[250,557,290,594],[400,465,441,508]],
 [[670,553,712,593],[794,545,825,582]],
 [[1141,519,1187,557]],
 [[1485,544,1522,582],[1637,546,1661,578]],
 [[249,480,354,562],[253,623,363,650]],
 [[615,516,659,554],[763,519,801,558]],
 [[1086,536,1126,571],[1197,532,1229,574]],
 [[1578,520,1629,561]],
 [[238,543,273,571],[384,509,411,547],[262,601,375,623]],
 [[643,541,677,569],[786,542,810,569],[675,598,772,621],[697,487,724,510]],
 [[1080,540,1112,565],[1205,508,1239,553],[1094,601,1206,623]],
 [[1496,542,1528,568],[1629,509,1659,549],[1519,600,1624,621]],
 [],
 [[1035,544,1079,594],[1205,455,1263,527]],
 [[1452,562,1493,594],[1625,455,1674,503]]
];
function cut(img,i) {
 const [,l,r,ax,ay,seam,eyes,fabric]=cuts[i];
 const c=canvas(r-l,540), pen=ctx(c);
 pen.drawImage(img,l,146,r-l,540,0,0,r-l,540);
 const pixels=pen.getImageData(0,0,r-l,540).data;
 const head=ctx(canvas()).createImageData(size,size), body=ctx(canvas()).createImageData(size,size);
 const masks=[new Uint8Array(size*size),new Uint8Array(size*size)];
 for(let x=l;x<r;x++){
  const edge=boundary(seam,x);
  for(let y=146;y<686;y++){
   const src=((y-146)*(r-l)+x-l)*4;
   let R=pixels[src],G=pixels[src+1],B=pixels[src+2];
   // Backdrop and contact shadow are blue-green. Preserve cool highlights and dark hair.
   if(R<27&&G<56&&B<66&&G>R+6&&B>G-4&&B<G+21 || R<14&&G<33&&B<43)continue;
   const isHead=y<edge, dst=(y-ay+py)*size+x-ax+px;
   const dest=(isHead?head:body).data, mask=masks[isHead?0:1];
   const H=hue(R,G,B), chroma=Math.max(R,G,B)-Math.min(R,G,B);
   if(isHead){
    if(eyes.some(box=>inBox(x,y,box))&&chroma>26&&Math.max(R,G,B)>74)mask[dst]=2;
    else if(i<12&&isHair(i,x,y,H,R,G,B))mask[dst]=1;
   }else{
    const zone=exposed[i].some(box=>inBox(x,y,box)) || (Math.abs(x-ax)<15&&y<ay+14);
    const skin=zone&&H>=0&&H<37&&R>110&&R-G>10&&B>44&&G>B-8;
    const delta=Math.abs(H-fabric);
    if(skin || (zone&&[10,13].includes(i)&&R>140&&H<36&&H>=0))mask[dst]=4;
    else if(Math.min(delta,360-delta)<(i===13?13:34)&&chroma>16)mask[dst]=3;
   }
   dest[4*dst]=R;dest[4*dst+1]=G;dest[4*dst+2]=B;dest[4*dst+3]=255;
  }
 }
 // Thin detached scraps at the jaw can belong to the donor hair. Keep connected clothing.
 const a=body.data, seen=new Uint8Array(size*size);
 for(let j=0;j<seen.length;j++){
  if(!a[j*4+3]||seen[j])continue;
  const group=[j];seen[j]=1;
  for(let k=0;k<group.length;k++){
   const v=group[k];
   for(const off of [-1,1,-size,size]){
    const n=v+off;
    if(!seen[n]&&a[n*4+3]){group.push(n);seen[n]=1}
   }
  }
  if(group.length<1250)for(const n of group)a[n*4+3]=0;
 }
 raw.push([{data:head,mask:masks[0]},{data:body,mask:masks[1]}]);
}
const dyes=['','#403349','#975036','#d45153','#f5b946','#63b66f','#42bdaa','#4484d7','#9865d0','#f089ad','#dfdae8'];
const colors=['원래 색','먹빛','밤색','산호','황금','연두','비취','파랑','보라','장미','은백'];
const pigments=dyes.map(d=>d&&[1,3,5].map(k=>parseInt(d.slice(k,k+2),16)));
function layer(i,part,hair,eye,tone) {
 const key=[i,part,hair,eye,tone].join('/');
 if(cache.has(key))return cache.get(key);
 const c=canvas(), pen=ctx(c),{data,mask}=raw[i][part], out=pen.createImageData(size,size);
 const p=out.data;p.set(data.data);
 for(let k=0;k<mask.length;k++){
  const m=mask[k], j=k*4;
  if(!m)continue;
  if(m===4){
   const shift=tone/tones[i];
   for(let a=0;a<3;a++)p[j+a]*=Math.pow(shift,1+.43*a);
   continue;
  }
  const dye=pigments[m===2?eye:hair];if(!dye)continue;
  const t=(p[j]*.28+p[j+1]*.52+p[j+2]*.20)/255;
  const mean=(part ? .44 : [.46,.22,.67,.76,.5,.70,.26,.37,.5,.69,.61,.76][i]);
  const v=Math.max(0,Math.min(1,t<mean?t*.55/mean:.55+(t-mean)*.45/(1-mean)));
  for(let a=0;a<3;a++){
   const base=dye[a], z=v<.55?base*(.12+.88*v/.55):base+(255-base)*(v-.55)/.45;
   p[j+a]=z*.94+p[j+a]*.06;
  }
 }
 pen.putImageData(out,0,0);
 if(cache.size>45)cache.delete(cache.keys().next().value);
 cache.set(key,c);return c;
}
function assemble(s){
 const c=canvas(),pen=ctx(c);
 pen.fillStyle=['#d8906f','#af6252','#e6a47d','#ce7b5d','#955339','#db8465','#e49876','#db866b'][s.who]||'#e89573';
 pen.fillRect(px-14,py-9,27,25);
 pen.drawImage(layer(s.suit,1,s.fabric,0,tones[s.who]),0,0);
 pen.drawImage(layer(s.who,0,s.hair,s.eye,1),0,0);
 return c;
}

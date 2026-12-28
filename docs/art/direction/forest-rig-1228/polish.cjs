// Post-bake corrections at native resolution. Never change the silhouette of the
// head or paint over a visible sleeve. Keep the untouched rig output for comparison.
function polish(img,points,name,idx,pal,key){
 if((name==='hit'&&(idx===0||idx===5))||(name==='down'&&idx===0)||(name==='rise'&&idx===7))return;
 if((name==='idle'&&(idx===0||idx===1||idx===7))||(name==='attack'&&(idx===0||idx===11)))return;
 const {width:w,height:h,data:d}=img,solid=i=>d[i*4+3]===255;
 const at=(x,y)=>Math.round(y)*w+Math.round(x);
 const cut=Math.round(points.head[1]-12),big=key==='porter';
 const shadow=pal.P;
 function inlay(pos,ox,oy,rows){
  for(const [j,row] of rows.entries())for(let i=0;i<row.length;i++){
   const pix=at(pos[0]+ox+i,pos[1]+oy+j);
   if(row[i]!=='.'&&!solid(pix))d.writeUInt32BE(pal[row[i]],4*pix);
  }
 }
 for(const side of ['boot','rearBoot']){
  if(name==='walk'){
   inlay(points[side],-4,-7,['..PPP1P..','.P12221P.','P1227721P','P1222221P','P1111UU1P','PAABBGGAP','.AZaDCCZ.','.PZBGGAP.']);
  }
 }
 if(name==='attack'&&idx>=3&&idx<=8){
  inlay(points.torso,big?-15:-12,big?-23:-21,
   ['...PPPAAA..','..PABGHBAP.','.PAGHSDGBAP','PAGDDDCGBAP','PBGGGCBBAP.','PAAGCCBBAP.','PAAAGGBAP..','PAABBBAP...']);
 }
 // The pack's concealed side faces the viewer as the shoulder turns.
 // Break up its broad flat shade with the stitched edge of the leather strap.
 if(name==='attack'&&idx>=4&&idx<=7){
  const [px,py]=points.pack;
  for(let row=4;row<18;row++){
   for(let col=0;col<5;col++){
    const i=at(px+(big?1:0)+col,py+row);
    const color=d.readUInt32BE(i*4);
    if(color===pal[big?'G':'5']||color===pal[big?'B':'6']){
     const seam=(row%5===0?'BHDGB':'BGaGB')[col];
     d.writeUInt32BE(pal[seam],i*4);
    }
   }
  }
  if(idx===5||idx===6){
   inlay(points.hand,0,-4,big?
    ['.AAZAAA.','ABDbHbBA','AbbDbbaA','AbbbbaBA','ABaaBaBA','.AAAAAA.']:
    ['....AZA.','...ABbBA','..ABccBA','ABHcccBA','ABcccHBA','ABHbbBA.','.AZBBA..']);
   inlay(points.shin,-2,-3,['1112222221','1227777221','1222772211','112222111P']);
  }
 }
 if(name==='attack'&&idx>=5&&idx<=7){
  if(key==='guide')inlay(points.hand,2,-4,['....AAAAA','..AAHccBA','AAHccBAA.','AHcBAA...','AAA......']);
  if(key==='gatherer'||key==='sol'){
   const palm=['..AA..','..AcBA','.ABcBA','ABJcBA','ABccBA','ABcBA.','AAA...'];
   inlay(points.hand,1,-7,palm);
   if(key==='gatherer')inlay(points.rearHand,0,-7,palm);
  }
 }
 if(key==='gatherer'&&name==='walk')d.fill(0,4*w*82);
 if(name==='down'||name==='rise'){
  d.fill(0,4*w*82);
  const fall=name==='rise'?7-idx:idx;
  if(fall>=4){
   inlay(points.shin,-5,-4,['..1111111..','.122772221.','12277332221','12222222221','111UUUU1111','.PPPPPPPPP.']);
  }
 }
 // Flood from the margin. Close enclosed joint pinholes below the hairline
 // using nearby original inks. Preserve open gaps between the limbs.
 const seen=new Set([0]),queue=[0];
 const near=[1,-1,w,-w];
 for(const i of queue)for(const step of near){
  const j=i+step;
  if(j<0||j>=w*h||solid(j)||seen.has(j))continue;
  seen.add(j);queue.push(j);
 }
 const fill=[];
 for(let i=w*cut;i<w*h;i++)if(!seen.has(i)&&!solid(i)){
  const n=near.map(k=>i+k).find(solid);
  fill.push([i,n===undefined?shadow:d.readUInt32BE(4*n)]);
 }
 for(const [i,c] of fill)d.writeUInt32BE(c,4*i);
 // Restore a single dark contour on the underside of exposed, rotated
 // limbs. Keep the upper-left light and the head and pack untouched.
 if(name!=='idle')for(let y=Math.round(points.upper[1])-1;y<82;y++)for(let x=1;x<w-1;x++){
  const i=y*w+x;
  if(!solid(i)||solid(i+w)&&solid(i+1))continue;
  if(y<points.torso[1]&&x<points.pack[0]+3)continue;
  const rgb=d.readUInt32BE(i*4);
  if((rgb>>>24)>64||((rgb>>>16)&255)>64)
   d.writeUInt32BE((rgb>>>24)>((rgb>>>8)&255)?pal.A:pal['1'],4*i);
 }
 // Isolated single texels from rotating outline corners are sampling artifacts.
 const connected=new Set(),groups=[];
 for(let i=0;i<w*h;i++)if(solid(i)&&!connected.has(i)){
  const group=[i];connected.add(i);
  for(const j of group)for(const step of [...near,w+1,w-1,-w+1,-w-1]){
   const k=j+step;
   if(solid(k)&&!connected.has(k)){connected.add(k);group.push(k)}
  }
  groups.push(group);
 }
 for(const g of groups)if(g.length<=3)for(const i of g)d.writeUInt32BE(0,4*i);
}
module.exports=polish;

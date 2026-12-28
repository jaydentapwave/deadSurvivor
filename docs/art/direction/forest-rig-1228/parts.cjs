// Source-pixel landmarks. Near side is the viewer's left in the resting pose.
// The row ranges follow the visible sleeve edges, including the dark cuff.
const actors = {
 porter:{
  pivots:[[26,54],[27,33],[12,31],[20,37],[16,46],[15,51],[37,38],[41,46],[44,51],
          [22,54],[14,61],[11,68],[32,54],[38,61],[39,68]],
  head:[0,0,49,0,49,32,39,32,38,31,33,31,28,29,21,28,15,24,0,22],
  pack:[0,22,14,22,18,28,14,38,11,53,0,53],
  near:[33, [16,22],[15,22],[14,23],[14,23],[14,23],[13,23],[13,23],[13,23],[12,23],[11,23],[10,22],[10,22],[10,22],[10,22],[10,22],[11,21],[11,20],[11,19],[11,19],[10,20],[10,20],[10,19],[10,18],[11,18],[14,17]],
  far:[37,[39,41],[38,42],[38,42],[38,42],[37,43],[37,44],[36,45],[36,46],[36,46],[36,46],[36,46],[37,47],[38,47],[39,48],[40,49],[41,49],[41,49],[41,49],[42,48],[43,47]],
  waist:[0,51,13,51,20,53,26,54,30,57,37,54,42,52,49,52,49,75,0,75],
  split:28,eyes:[34,22,3], pants:'12737',coat:'ABGHD',cloth:'12373',skin:'ZBabD'
 },
 courier:{
  pivots:[[21,49],[22,29],[11,27],[17,33],[12,41],[10,47],[29,34],[33,42],[36,47],
          [18,50],[11,56],[7,64],[26,50],[29,56],[31,64]],
  head:[0,0,42,0,42,30,29,30,24,29,20,27,16,26,15,22,0,22],
  pack:[0,22,15,22,15,27,13,32,8,47,0,47],
  near:[30,[14,18],[13,19],[12,20],[11,20],[11,20],[10,20],[9,20],[8,19],[7,19],[6,18],[6,18],[6,17],[7,17],[7,16],[7,14],[7,14],[7,12],[6,12],[5,13],[5,13],[5,13],[5,13],[6,12]],
  far:[36,[30,33],[29,34],[29,35],[28,36],[28,36],[28,36],[28,35],[28,36],[28,37],[30,38],[31,39],[32,40],[33,40],[33,40],[33,40],[34,40],[35,39]],
  waist:[0,46,10,46,16,51,22,53,27,52,31,50,41,49,41,72,0,72],
  split:21,eyes:[25,21,2],pants:'15237',coat:'15678',cloth:'16788',skin:'ZBIcb'
 }
};
const joints=['torso','head','pack','upper','cuff','hand','rearUpper','rearCuff','rearHand','thigh','shin','boot','rearThigh','rearShin','rearBoot'];
const parents=['root','torso','torso','torso','upper','cuff','torso','rearUpper','rearCuff','root','thigh','shin','root','rearThigh','rearShin'];
const order=['rearBoot','rearShin','rearThigh','rearHand','rearCuff','rearUpper','pack','boot','shin','thigh','torso','upper','cuff','hand','head'];
function inside(x,y,path){
 let hit=false;
 for(let i=0,j=path.length-2;i<path.length;j=i,i+=2){
  const a=path[i+1],b=path[j+1];
  if((y<a)!=(y<b)&&x<(path[j]-path[i])*(y-a)/(b-a)+path[i])hit=!hit;
 }
 return hit;
}
function split(key,img,palette,PNG){
 const a=actors[key],{width:w,height:h}=img;
 const masks={},parts={};
 for(const n of order)parts[n]=new PNG({width:w,height:h});
 for(let y=0;y<h;y++)for(let x=0;x<w;x++){
  const i=y*w+x;
  if(!img.data[i*4+3])continue;
  const within=p=>inside(x+.5,y+.5,p);
  function arm(rows){const r=rows[1+y-rows[0]];return Array.isArray(r)&&x>=r[0]&&x<r[1]}
  let n='torso';
  if(within(a.head))n='head';
  else if(arm(a.near))n=y>=a.pivots[5][1]-2?'hand':y>=a.pivots[4][1]-3?'cuff':'upper';
  else if(arm(a.far))n=y>=a.pivots[8][1]-2?'rearHand':y>=a.pivots[7][1]-3?'rearCuff':'rearUpper';
  else if(within(a.pack))n='pack';
  else if(within(a.waist)){
   const base=x<a.split?9:12;
   n=joints[base+(y>=a.pivots[base+2][1]-2?2:y>=a.pivots[base+1][1]?1:0)];
  }
  masks[i]=n;img.data.copy(parts[n].data,4*i,4*i,4*i+4);
 }
 // Paint hidden material only where it was covered by a later slot in setup.
 // Light runs along the leading seam. Do not overwrite any visible source pixels.
 function under(n,cx,cy,rx,ry,pal){
  for(let y=cy-ry;y<=cy+ry;y++)for(let x=cx-rx;x<=cx+rx;x++){
   if(x<0||x>=w||y<0||y>=h)continue;
   const i=y*w+x;
   if(order.indexOf(masks[i])<=order.indexOf(n))continue;
   const u=(x-cx)/rx,v=(y-cy)/ry,d=Math.hypot(u,v);
   if(d>1)continue;
   // Keep garment seams attached to the hidden side panel when the arm swings.
   if(a.style&&(n==='torso'||n==='pack')&&d<.82){
    const rib=(x+Math.floor((y-sy)/3)-sx+48)%6;
    const inks=n==='pack'?'ABGHaB':key==='guide'?'FLMNHG':key==='sol'?'PU1231':'ZBGaHG';
    const seam=y===ty-7?'A':y===ty-6?'G':inks[rib];
    parts[n].data.writeUInt32BE(palette[seam],4*i);
    continue;
   }
   const color=palette[pal[d>.82?0:u<-.48?3:u<-.21?4:u<.26?2:1]];
   parts[n].data.writeUInt32BE(color,4*i);
  }
 }
 const big=key==='porter',r=big?6:5;
 const [tx,ty]=a.pivots[0], [sx,sy]=a.pivots[3];
 under('pack',sx-6,sy,6,13,a.coat);
 under('torso',sx+4,sy+6,r+1,12,a.coat);
 under('torso',tx-3,ty-4,r+1,7,a.coat);
 under('torso',tx,sy-4,8,5,a.coat);
 for(const rear of [false,true]){
  const j=rear?6:3,l=rear?12:9;
  const [[x,y],[ex,ey],[wx,wy]]=a.pivots.slice(j);
  const [[hx,hy],[kx,ky],[ax,ay]]=a.pivots.slice(l);
  under(joints[l],hx,hy+2,r+3,8,a.pants);
  under('torso',tx,ty+1,r+2,5,a.pants);
  under(joints[l+1],kx,ky+1,r+1,5,a.pants);
  under(joints[l+2],ax,ay-2,r-1,6,'PAGBD');
  under(joints[l+1],ax,ay-3,r-1,5,a.pants);
  if(rear)under(joints[j],x,y+2,r,8,a.cloth);
  under(joints[j],ex,ey-2,r,5,a.cloth);
  under(joints[j+1],wx,wy-1,r-1,5,a.skin);
 }
 const blink=new PNG({width:w,height:h});parts.head.data.copy(blink.data);
 const [ex,ey,rad]=a.eyes;
 for(let dx=-rad;dx<=rad;dx++)for(let dy=-2;dy<=2;dy++){
  const i=((ey+dy)*w+ex+dx)*4;
  if(blink.data[i+3])blink.data.writeUInt32BE(palette[dy===(Math.abs(dx)<rad?1:0)?'1':big?'b':'c'],i);
 }
 parts.blink=blink;
 return parts;
}
module.exports={actors,split,joints,parents,order};

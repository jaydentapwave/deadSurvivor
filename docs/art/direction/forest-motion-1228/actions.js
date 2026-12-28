// Full-body pixel cels, 96x88. Coordinates below follow the four original 48 PPU drawings.
// Each cel is drawn at native resolution, with a common ground line. No runtime bones or image interpolation.
const roster = [
 {key:'porter',eye:[34,22], head:[0,0,49,0,49,31,34,31,28,29,19,28,14,23,0,22],
  pack:[0,23,14,23,16,32,10,51,0,52],coat:[19,29,36,29,39,40,36,47,40,54,31,57,24,55,20,55,22,45,21,35],
  waist:54,back:18,front:33,boot:66,feet:[10,39],arm:[19,39,37,41],sleeve:'PU2378',pant:'P12738',skin:'PZGabH',thick:5, cuff:'PU2WHa'},
 {key:'guide',eye:[30,22],head:[0,0,45,0,45,32,38,32,37,29,31,31,25,31,20,30,14,27,0,22],
  pack:[0,27,15,27,20,30,10,50,0,49], coat:[19,28,31,29,34,37,32,44,37,54,25,56,21,54,19,55,20,46,22,40],
  hair:[10,22,20,25,18,35,12,42,10,46,10,56,4,56,3,48,6,44,7,35],
  waist:52,back:17,front:30,boot:62,feet:[10,34],arm:[20,37,32,38],sleeve:'PZ4XJd',pant:'PZBGaD',skin:'AZGbcJ',thick:4, cuff:'PZBHWX'},
 {key:'gatherer',eye:[30,23],head:[0,0,46,0,46,29,36,29,30,31,23,31,16,30,10,30,7,25,0,20],
  pack:[0,23,9,24,16,30,9,48,0,49],coat:[19,28,31,28,34,44,35,51,39,55,36,60,12,60,5,55,18,51,20,45,19,38],
  waist:54,back:16,front:29,boot:60,feet:[8,34],arm:[18,35,32,37],sleeve:'AZBGaH',pant:'PZGaHI',skin:'AZGbcJ',thick:4,cuff:'AZGHIJ'},
 {key:'courier',eye:[25,21],head:[10,0,41,0,41,29,35,29,29,31,23,30,17,28,12,24,10,20],
  hair:[0,4,15,4,12,15,9,20,0,22], pack:[0,23,11,20,18,29,7,43,0,46],
  coat:[14,27,29,29,32,38,30,43,32,51,24,54,13,52,13,46,16,39,17,35],
  waist:51,back:13,front:26,boot:61,feet:[6,33],arm:[15,35,28,37],sleeve:'P16789',pant:'P12673',skin:'AZGbcJ',thick:4,cuff:'PZ2WXJ'}
];
const palette='241f2b 38303c 574754 776371 a48c89 302b39 394052 515b69 76818b afb5b5 39262d 604034 8b5639 b77948 e4aa66 41352c 705038 a87852 d59f70 f6cc95 342f27 514d30 79723e a19955 d1c47c 362934 613530 914b30 c37342 eeaa5f 463c43 79685f aa9280 d9bea0 ffe7bb 593535 945646 cb815a efae7d ffdaa2'.split(' ');
const ink=Object.fromEntries(palette.map((hex,i)=>['0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcd'[i],parseInt(hex,16)]));
const W=96,H=88,ground=82,round=Math.round;
function inside(x,y,path){
 let hit=false;
 for(let i=0,j=path.length-2;i<path.length;j=i,i+=2){
  const a=path[i+1],b=path[j+1];
  if((y<a)!=(y<b)&&x<(path[j]-path[i])*(y-a)/(b-a)+path[i])hit=!hit;
 }
 return hit;
}
function cel(ref,id,frame){
 const d=roster[id],w=ref.width,h=ref.height,cx=Math.floor(w/2),out=new ImageData(W,H);
 function dot(x,y,color){
  x=round(x)+48-cx;y=round(y)+ground-h;
  if(x<1||x>=W-1||y<1||y>=H-1)throw Error([d.key,frame,x,y]);
  const p=4*(x+y*W),rgb=typeof color==='string'?ink[color]:color;
  if(rgb===undefined)throw Error('missing ink');
  out.data.set([rgb>>16,(rgb>>8)&255,rgb&255,255],p);
 }
 function stamp(path,dx=0,dy=0){
  for(let y=0;y<h;y++)for(let x=0;x<w;x++){
   const p=(x+w*y)*4,c=ref.data;
   if(c[p+3]&&(!path||inside(x+.5,y+.5,path)))dot(x+dx,y+dy,(c[p]<<16)|(c[p+1]<<8)|c[p+2]);
  }
 }
 function fill(x,y,rx,ry,k){
  for(let a=-ry;a<=ry;a++)for(let b=-rx;b<=rx;b++)if(a*a/(ry*ry)+b*b/(rx*rx)<=1.04)dot(x+b,y+a,k);
 }
 // Paint stepped bands of light and shadow, a narrow reflected edge and a broken seam.
 function stroke(x,y,u,v,r,s,colors,dark=false){
  const len=Math.hypot(u-x,v-y)||1;
  for(let j=Math.floor(Math.min(y,v)-r-s);j<=Math.max(y,v)+r+s;j++)
   for(let i=Math.floor(Math.min(x,u)-r-s);i<=Math.max(x,u)+r+s;i++){
    const t=Math.max(0,Math.min(1,((i-x)*(u-x)+(j-y)*(v-y))/(len*len)));
    const a=i-x-t*(u-x),b=j-y-t*(v-y),rad=r+(s-r)*t;
    const dist=Math.hypot(a,b);
    if(dist>rad)continue;
    const k=(-.68*a-.78*b)/rad;
    let n=dist>rad-1.15?0:k<-.58?1:k<-.1?2:k<.39?3:4;
    if(n>0&&t>.24&&t<.37&&k<.4)n--;
    if(n===4&&t<.19)n=5;
    dot(i,j,colors[dark&&n>2?n-1:n]);
   }
 }
 function face(x,y,blink){
  stamp(d.head,x,y);
  if(blink){
   const [ex,ey]=d.eye;
   fill(ex+x,ey+y,3,3,d.skin[4]);
   for(let j=-3;j<=3;j++)dot(ex+x+j,ey+y+(Math.abs(j)<2?1:0),'1');
  }
 }
 // First row: breath, weight settling into the heels and a brief blink.
 if(frame<8){
  const b=[0,0,-1,-1,-2,-1,-1,0][frame];
  stamp([0,d.waist-4,w,d.waist-4,w,h,0,h]);
  stamp([0,0,w,0,w,d.waist+1,0,d.waist+1],0,b);
  if(frame===6)face(0,b,true);
  return out;
 }
 // Per-cel drawing notes: belt displacement, head lead, hands relative to shoulder,
 // sole positions relative to midline, height of lifted foot, and secondary travel.
 let bx=0,by=0,hx=0,hy=0,near,far,heel=d.feet[0]-cx,toe=d.feet[1]-cx,lift=0,otherLift=0,lag=0,blink=false,open=false;
 if(frame<16){
  const f=frame-8,k=(f+4)%8;
  const feet=[15,8,0,-8,-15,-13,-3,9],air=[0,0,0,0,0,5,8,4];
  const fists=[[13,12],[8,15],[1,16],[-6,15],[-12,10],[-10,12],[0,15],[10,11]];
  heel=feet[f];toe=feet[k];lift=air[f];otherLift=air[k];
  by=[1,2,0,-2,1,2,0,-2][f];bx=1;hx=2;hy=by>0?-1:0;
  near=fists[k];far=fists[f];lag=[-1,-1,0,1,-1,-1,0,1][f];
 }else if(frame<24){
  const f=frame-16;
  // Shoulder check, pointing cast, two-hand release, messenger's palm strike.
  const poses=[
   [[-3,13],[-9,9],[-11,5],[0,3],[27,0],[25,2],[14,7],[2,13]],
   [[0,14],[3,9],[8,5],[12,0],[25,-4],[24,-3],[16,3],[5,11]],
   [[0,13],[8,8],[10,2],[8,-5],[21,-7],[20,-6],[16,0],[7,9]],
   [[-4,13],[-10,9],[-11,3],[-5,1],[22,-2],[19,1],[9,6],[-1,12]]];
  const reaches=[
   [[7,12],[7,6],[7,1],[6,-3],[7,3],[8,4],[8,8],[6,12]],
   [[6,12],[4,8],[1,3],[0,0],[-6,7],[-4,9],[1,12],[5,13]],
   [[6,10],[4,6],[1,2],[1,-6],[12,-9],[11,-9],[10,-2],[6,8]],
   [[5,10],[9,5],[12,0],[9,0],[-7,9],[-5,10],[0,12],[5,12]]];
  near=poses[id][f];far=reaches[id][f];open=f>=4&&f<=6&&id!==0;
  bx=[0,-2,-4,-3,6,6,3,1][f];by=[1,2,4,3,0,1,2,1][f];
  hx=[0,-1,-1,1,4,3,2,1][f];hy=[0,0,1,0,0,0,0,0][f];
  toe+=[0,0,0,2,5,5,3,1][f];lag=[0,1,2,0,-3,-2,0,1][f];
 }else{
  const f=frame-24;
  bx=[-4,-5,-3,-1,-3,-2,0,1][f];by=[0,2,2,0,2,6,11,14][f];
  hx=[-3,-3,-1,0,-2,1,4,6][f];hy=[-1,0,0,0,0,1,3,5][f];
  near=[[-6,10],[-7,6],[1,11],[0,14],[-5,10],[-1,13],[6,13],[10,13]][f];
  far=[[11,4],[9,3],[8,8],[6,11],[8,6],[8,10],[9,12],[7,13]][f];
  blink=f<2||f>=5;lag=[3,1,-1,0,1,0,-2,-3][f];
  if(f>=5){heel=-12;toe=10;}
 }
 const [sx,sy,fx,fy]=d.arm;
 function leg(side,offset,raise){
  const x=(side?d.back:d.front)+bx,y=d.waist+by-1;
  const bootX=cx+offset,bootY=d.boot-raise+2;
  const kneeX=round((x+bootX)/2)+2+(raise>2?4:0)+(frame>=29?5:0);
  const kneeY=frame>=30?h-(id===0?7:6):round((y+bootY)/2);
  const r=d.thick+Number(id===0);
  stroke(kneeX,kneeY,bootX,bootY,r,r-1,d.pant,!side);
  stroke(x,y,kneeX,kneeY,r+1,r,d.pant,!side);
  if(frame>=30&&side)stroke(kneeX,kneeY,bootX,h-(id===0?6:5),r-1,r-1,d.pant);
  const shoe=d.feet[side?0:1],a=shoe-(id===0?7:6),b=shoe+(id===0?9:id===2?7:8);
  stamp([a,d.boot,b,d.boot,b,h,a,h],bootX-d.feet[side?0:1],-raise);
 }
 function arm(side,pose){
  const x=bx+(side?sx:fx),y=by+(side?sy:fy);
  const tx=x+pose[0],ty=y+pose[1];
  const elbowX=round((x+tx)/2)+(pose[0]>15?-1:side?-3:0);
  const elbowY=round((y+ty)/2)+(pose[1]<8?4:1);
  const r=side?d.thick:d.thick-1;
  stroke(x,y,elbowX,elbowY,r+1,r,d.sleeve,!side);
  stroke(elbowX,elbowY,tx,ty,r-1,r-1,d.skin,!side);
  fill(x-1,y-2,r-2,1,d.sleeve[4]);
  const cuffX=round((elbowX*3+tx)/4),cuffY=round((elbowY*3+ty)/4);
  stroke(elbowX,elbowY,cuffX,cuffY,r,r,d.cuff,!side);
  const hand=d.skin;
  fill(tx,ty,r+1,r,hand[0]);
  fill(tx,ty-1,r,r-1,hand[2]);
  fill(tx,ty-1,r-1,r-2,hand[side?4:3]);
  fill(tx-1,ty-2,1,1,hand[5]);
  if(open && (side||id===2)){
   const dy=id===2?-4:id===1?-2:-5,dx=id===1?6:id===2?4:0;
   stroke(tx,ty,tx+dx,ty+dy,3,id===1?1:2,hand);
  }
 }
 if(id===2 && by>7)by=8;
 if(id===1 && by>12)by=12;
 leg(false,toe,otherLift);
 arm(false,far);
 leg(true,heel,lift);
 stroke(d.back+bx,d.waist+by-4,d.front+bx,d.waist+by-4,5,5,d.pant);
 // Bridge the pack and collar with the visible leather shoulder straps.
 stroke(bx+sx-7+lag,by+sy-4,bx+sx,by+sy+5,6,7,'AZBGaH');
 stamp(d.pack,bx+Math.max(-1,lag),by+round(lag/2));
 stroke(bx+sx-4,by+sy-7,bx+sx+7,by+sy-9,4,5,'AZGaHI');
 stroke(bx+sx+5+hx,by+sy-10+hy,bx+sx+6,by+sy-4,6,6,'PZBGBG');
 stroke(sx+bx,sy+by,fx+bx-4,fy+by,7,7,'AZBGaH');
 stamp(d.coat,bx,by);
 if(id===2)stamp([7,53,37,53,39,58,32,60,16,60,5,57],bx,by);
 arm(true,near);
 if(id===0){
  stroke(bx+sx-3,by+sy-3,bx+sx+1,by+sy-4,2,3,'AZaDHI');
 }
 if(d.hair)stamp(d.hair,bx+round(hx/2)+Math.max(-1,lag),by+hy);
 face(bx+hx,by+hy,blink);
 return out;
}
function atlas(ref,id){
 const sheet=document.createElement('canvas');sheet.width=W*8;sheet.height=H*4;
 for(let f=0;f<32;f++)sheet.getContext('2d').putImageData(cel(ref,id,f),f%8*W,Math.floor(f/8)*H);
 return sheet;
}

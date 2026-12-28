// All coordinates are in actor texels. Shapes are scan converted at the same
// resolution as the actors. There is no bloom pass or additive compositing.
const {sin,cos,PI,abs,max,min,round}=Math, sat=x=>max(0,min(1,x));
const mix=(a,b,q)=>a+(b-a)*q, ease=x=>1-(1-sat(x))**2;
const sand='#c5915c', ink='#67423c', pearl='#fff3cc',bone='#f5cb87',steel='#9bb7bf';
function poly(c,color,pts){
 const ys=pts.map(v=>v[1]);
 c.fillStyle=color;
 for(let y=Math.floor(min(...ys));y<=max(...ys);y++){
  const line=y+.5,xs=[];
  for(let i=0;i<pts.length;i++){
   const [x1,y1]=pts[i],[x2,y2]=pts[(i+1)%pts.length];
   if((y1<=line)!==(y2<=line))xs.push(x1+(line-y1)*(x2-x1)/(y2-y1));
  }
  xs.sort((a,b)=>a-b);
  for(let j=0;j+1<xs.length;j+=2)c.fillRect(round(xs[j]),y,round(xs[j+1])-round(xs[j]),1);
 }
}
function sliver(c,x,y,dx,dy,w,color){
 const len=Math.hypot(dx,dy)||1,a=dy/len*w,b=-dx/len*w;
 poly(c,color,[[x,y],[x+dx*.49+a,y+dy*.49+b],[x+dx,y+dy],[x+dx*.46-a,y+dy*.46-b]]);
}
function blade(c,curve,start,end,width,base,light){
 const shape=(thick,off,fill)=>{
  let l=[],r=[];
  for(let i=0;i<=24;i++){
   const s=i/24,t=mix(start,end,s),[x,y]=curve(t),[u,v]=curve(t+.001);
   const h=Math.hypot(u-x,v-y)||1,nx=(y-v)/h,ny=(u-x)/h;
   const w=thick*sin(PI*s)**.72;
   l.push([x+nx*(off+w),y+ny*(off+w)]);
   r.push([x+nx*(off-w),y+ny*(off-w)]);
  }
  poly(c,fill,l.concat(r.reverse()));
 };
 shape(width,0,base);shape(width*.55,-width*.35,light);
 shape(width*.22,-width*.54,pearl);
}
function sparks(c,x,y,t,directions,life=156,cold=false){
 if(t<0||t>life)return;
 const q=t/life;
 directions.forEach(([vx,vy],i)=>{
  const size=1-q,l=(.23+.12*(i%2))*size;
  const f=.06+ease(q)*.9;
  const sx=x+vx*f,sy=y+vy*f+q*q*9;
  if(q>.72){
   c.fillStyle=cold?steel:bone;c.fillRect(round(sx),round(sy),1,1);
  }else sliver(c,sx,sy,vx*l,vy*l,max(.6,size*1.65),i%2?pearl:cold?steel:bone);
 });
}
function sword(c,t){
 if(t>=-50&&t<108){
  const head=sat((t+50)/81),tail=sat((t-7)/101);
  const curve=u=>[-29+61*u,23-49*u+12*u*(1-u)];
  const w=3.6*(1-sat(t/120));
  blade(c,curve,tail,head,w,'#a67145',bone);
  if(t>0&&t<68)blade(c,u=>[-21+50*u,24-38*u],tail,head,.86,sand,pearl);
 }
 sparks(c,2,-1,t,[[14,-3],[-6,-16],[-12,3],[9,10]],137);
}
function axe(c,t){
 if(t>=-95&&t<112){
  const h=sat((t+95)/127)**1.6,a=sat((t-5)/106);
  const curve=u=>[-36+47*u+37*u*(1-u),-40+57*u];
  blade(c,curve,a,h,5.7*(1-a),'#885338','#e4a35d');
  if(t<45)blade(c,u=>[curve(u)[0]+5,curve(u)[1]-2],a,h*.8,1.1,'#b58353',bone);
 }
 sparks(c,1,0,t,[[20,-10],[10,-17],[19,4],[-14,8]],179);
 debris(c,2,19,t-14,3,false);
}
function spear(c,t){
 if(t>=-49&&t<104){
  const h=sat((t+49)/71),l=sat((t-10)/94),x=mix(-46,25,l),end=mix(-46,27,h);
  if(end>x){
   sliver(c,x,2,end-x,-4,2.3,steel);
   sliver(c,x+2,1,end-x-2,-4,1.15,pearl);
   if(end-x>18)poly(c,'#dce1cd',[[end-13,-5],[end,-2],[end-14,2],[end-10,-2]]);
  }
 }
 sparks(c,6,-1,t,[[15,8],[23,-10],[16,-3]],122,true);
}
function debris(c,x,y,t,n,rock){
 if(t<0||t>261)return;
 const bits=[[-19,-14],[21,-10],[13,-20],[-29,-7],[31,-6],[-11,-22]];
 bits.slice(0,n).forEach(([vx,vy],i)=>{
  const u=t/(176+i%3*36);
  if(u>=1)return;
  const px=round(x+vx*ease(u)),py=round(y+vy*4*u*(1-u)+i%3*2);
  const r=(rock?3:2)*(1-u*.75);
  poly(c,ink,[[px-r,py-1],[px+1,py-r],[px+r,py+1],[px-1,py+r]]);
  c.fillStyle=rock?'#c5b897':sand;c.fillRect(px-1,py-1,2,1);
 });
}
function mace(c,t){
 if(t>=-58&&t<55){
  const h=sat((t+58)/80);
  sliver(c,-4,-26+26*h,3,14*h,3.6,'#b59677');
  sliver(c,-4,-26+26*h,3,11*h,1.6,pearl);
 }
 if(t<0||t>266)return;
 const u=sat(t/193);
 for(const s of [-1,1]){
  const x=s*(5+25*ease(u));
  c.save();c.globalAlpha*=.74*(1-u);
  poly(c,'#997456',[[0,20],[x*.8,13],[x,14],[x*1.4,19],[x,21],[0,21]]);
  sliver(c,x*.24,17,x,2,1.9,'#dfbd88');c.restore();
 }
 if(t<75){
  sliver(c,-15,13,30,-5,2,pearl);
  sliver(c,0,2,1,14,2,bone);
 }
 debris(c,0,18,t,6,true);
 if(t<200){
  c.save();c.globalAlpha*=.68*(1-u);
  for(let i=0;i<6;i++){
   const x=(i%2?1:-1)*(8+ease(u)*(14+3*i)),y=round(18-7*u-i%3*2);
   const r=(i%3+2)*(1-u*.55);
   poly(c,i%3?sand:'#c8af88',[[x-r,y+1],[x-r,y-r*.62],[x,y-r],[x+r,y-1],[x+r,y+2]]);
  }
  c.restore();
 }
}
function shortbow(c,t,dx,dy){
 if(t>=-259&&t<36){
  const q=sat((t+259)/259);
  const x=round(dx*(1-q)),y=round(dy*(1-q)-sin(q*PI)*15);
  const a=Math.atan2(-dy-15*PI*cos(q*PI),-dx);
  const at=(u,v)=>[x+u*cos(a)-v*sin(a),y+u*sin(a)+v*cos(a)];
  const draw=(col,pts)=>poly(c,col,pts.map(([a,b])=>at(a,b)));
  draw('#57372a',[[-32,-1],[-5,-1],[0,0],[-5,2],[-32,2]]);
  draw('#ecc381',[[-30,-1],[-5,-1],[-5,0],[-30,0]]);
  draw('#8eaeb8',[[-8,-3],[1,0],[-8,3],[-6,0]]);
  draw('#fcebc2',[[-8,-3],[1,0],[-6,0]]);
  draw('#dfd8ad',[[-35,-4],[-28,-4],[-24,0],[-31,0]]);
  draw('#ac6948',[[-35,4],[-29,4],[-24,1],[-31,1]]);
 }
 sparks(c,0,0,t,[[4,-11],[-11,-9],[-10,7]],118);
}
function ember(c,t){
 if(t<0||t>=350)return;
 // Three overlapping flame tongues rise from the ground, then break apart.
 for(const [x,delay,h,w,d] of [[-10,30,24,8,-1],[9,52,21,8,1],[-1,0,37,10,1]]){
  const q=(t-delay)/242;
  if(q<0||q>=1)continue;
  const a=ease(q*3)*(1-q*q),r=w*sin(PI*q)**.54,base=18-8*q**4,top=base-h*a;
  const tilt=d*(6+sin(q*7)*4);
  const body=[[x-r,base-3],[x-r*.9,top+9*a],[x-r*.34,top+14*a],[x+tilt,top],[x+r*.48,top+12*a],[x+r,top+17*a],[x+r*.73,base-1],[x,base]];
  poly(c,'#a94730',body);
  poly(c,'#e78532',body.map(([u,v])=>[x+(u-x)*.79,base+(v-base)*.78]));
  poly(c,'#ffdb7d',[[x-r*.48,base-2],[x+tilt*.21,base-h*a*.46],[x+r*.47,base-2]]);
 }
 for(let i=0;i<7;i++){
  const u=(t-i*13)/246;
  if(u<=0||u>=1)continue;
  const px=round((i%2?1:-1)*(4+i*2)+3*sin(i+u*6)),py=round(8-u*(29+i*3));
  c.fillStyle=i%2?'#ed9844':'#ffe2a3';c.fillRect(px,py,2,round(3-2*u));
 }
}
const marks=[sword,axe,spear,mace,shortbow,ember];

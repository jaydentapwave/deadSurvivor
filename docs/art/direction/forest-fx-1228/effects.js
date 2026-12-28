// Positions are in actor texels. One texel spans two pixels on the battle plate.
const PI=Math.PI, tau=2*PI, {sin,cos,sqrt,pow,max,min,abs,floor}=Math;
const clamp=x=>min(1,max(x,0)), lerp=(a,b,u)=>a+(b-a)*u, out=u=>1-(1-u)**3;
function noise(i){let n=sin(i*37.17+194.9)*4386.17;return n-floor(n)}
const inks=[
 ['#96382b','#df6425','#ffa938','#ffde79','#fffaCE','#b29b38'],
 ['#134872','#0d939c','#27dcc5','#8df5d7','#ecfff2','#729fe6'],
 ['#492563','#874abe','#ce7dfb','#ffb8f5','#fff4ff','#8798fa']
];
function surface(w,h){const c=document.createElement('canvas');c.width=w;c.height=h;return c}
const layer=surface(720,240),fx=layer.getContext('2d',{willReadFrequently:true});
let p,k,back;
function shape(vertices,color,alpha=1){
 if(alpha<=0)return;
 fx.globalAlpha=clamp(alpha);fx.fillStyle=color;fx.beginPath();
 vertices.forEach(([x,y],i)=>i?fx.lineTo(x,y):fx.moveTo(x,y));
 fx.closePath();fx.fill();
}
function fog(x,y,w,h,c,a){
 if(w<.1||h<.1||a<=0)return;
 back.save();back.translate(x,y);back.scale(w,h);
 const g=back.createRadialGradient(0,0,0,0,0,1);
 g.addColorStop(0,c);g.addColorStop(.38,c+'91');g.addColorStop(1,c+'00');
 back.fillStyle=g;back.globalCompositeOperation='lighter';back.globalAlpha=clamp(a);
 back.fillRect(-1,-1,2,2);back.restore();
}
// Each ribbon is sampled along its own tangent, including its tapered rim.
function stroke(path,width,color,alpha=1,offset=0,n=30){
 if(alpha<=0)return;
 let left=[],right=[];
 for(let i=0;i<=n;i++){
  const u=i/n,[x,y]=path(u),[x1,y1]=path(u+.001);
  const d=Math.hypot(x1-x,y1-y)||1,dx=(y-y1)/d,dy=(x1-x)/d;
  const b=typeof width==='function'?width(u):width*pow(max(0,sin(u*PI)),.72);
  left.push([x+dx*(offset+b),y+dy*(offset+b)]);
  right.push([x+dx*(offset-b),y+dy*(offset-b)]);
 }
 shape(left.concat(right.reverse()),color,alpha);
}
function beam(path,w,a=1){
 stroke(path,w*1.42,p[0],a*.62,1.4);
 stroke(path,w*1.15,p[1],a*.96);
 stroke(path,w*.87,p[2],a,-w*.15);
 stroke(path,w*.54,p[3],a,-w*.35);
 stroke(path,w*.29,p[4],a,-w*.46);
}
function shard(x,y,r,w,angle,color,a=1){
 let u=cos(angle),v=sin(angle);
 shape([[x+r*u,y+r*v],[x-w*v,y+w*u],[x-r*u,y-r*v],[x+w*v,y-w*u]],color,a);
}
function glint(x,y,r,a=1,angle=0){
 if(r<.4||a<.03)return;
 shard(x,y,r,1+r*.15,angle,p[2],a);
 shard(x,y,r*1.24,1+r*.12,angle+PI/2,p[3],a);
 shard(x,y,r*.58,.65+r*.09,angle,p[4],a);
 shard(x,y,r*.7,.65+r*.09,angle+PI/2,p[4],a);
}
function mote(x,y,r,angle,a,kind=k){
 if(r<.7||a<=0)return;
 const u=cos(angle),v=sin(angle);
 const at=(j,h)=>[x+r*(j*u-h*v),y+r*(j*v+h*u)];
 const face=(pts,c,f=1)=>shape(pts.map(z=>at(...z)),c,a*f);
 if(kind===0){ // Folded leaves, dark lower blade and a broken vein
  face([[-1,.1],[-.6,-.32],[.05,-.52],[.55,-.32],[1,-.41],[.62,.21],[.23,.41],[-.47,.37]],p[1]);
  face([[-1,.1],[-.6,-.32],[.05,-.52],[1,-.41],[.14,.01]],p[3]);
  face([[-.82,.07],[.35,-.17],[1,-.41],[.05,.2]],p[2]);
  if(r>4)face([[-1.26,.24],[-.69,-.03],[.74,-.22],[-.3,.07]],p[4]);
 }else if(kind===1){ // Globules pulled into spray
  face([[-1,0],[.14,-.45],[.64,-.44],[1,0],[.69,.41],[.26,.5]],p[1]);
  face([[-.93,0],[.26,-.43],[.77,-.29],[.68,.12],[.27,.23]],p[3]);
  face([[.13,-.3],[.53,-.49],[.84,-.21],[.52,-.16]],p[4]);
 }else{
  face([[-1,0],[-.13,-.42],[1,0],[.15,.43]],p[1]);
  face([[-1,0],[-.13,-.42],[1,0],[.1,0]],p[3]);
  face([[.1,0],[1,0],[.15,.43]],p[5]);
  face([[.1,0],[-.13,-.42],[1,0]],p[4]);
 }
}
function ellipse(x,y,r,h,start,sweep,w,c,a){
 stroke(u=>[x+r*cos(start+sweep*u),y+h*sin(start+sweep*u)],w,c,a,0,44)
}
function diamond(x,y,w,h,b,a){
 const verts=[[x+w,y],[x,y+h],[x-w,y],[x,y-h]];
 verts.forEach(([xx,yy],i)=>{
  let [x2,y2]=verts[(i+1)%4];
  stroke(t=>[lerp(xx,x2,t),lerp(yy,y2,t)],()=>b,p[3],a,0,3);
 });
}
const sx=230, sy=151, tx=444, ty=166, ground=184;
function cast(q){
 const f=sin(PI*clamp(q/1.26)),v=clamp(q);
 fog(sx,sy,34,32,p[2],f*.42);fog(sx-7,ground,42,8,p[1],f*.31);
 for(let i=0;i<10;i++){
  const b=tau*i/10+q*(k===1?2.5:.78),r=(1-v)*(24+noise(i)*24)+5;
  let x=sx+cos(b)*r,y=sy+sin(b)*r*.79;
  if(i%2)mote(x,y,3.5*f,b+1,f);else glint(x,y,3.7*f,f)
 }
 if(k===2)diamond(sx,sy,8*f,17*f,1,f);
 if(k===1)ellipse(sx,sy,16*f,13*f,q*6,4.8,2,p[3],f);
 glint(sx,sy,9*f+4*v*f,f);
}
// The three flights share both endpoints but follow different paths.
function flight(q){
 const head=clamp(q),tail=clamp(q-([.53,.68,.41][k]));
 const path=(t,j=0)=>{
  let h=sin(PI*t);
  if(k===0)return [lerp(sx,tx,t),lerp(sy,ty,t)-h*(38+j*12*sin(t*7+.4))];
  if(k===1)return [lerp(sx,tx,t),lerp(sy,ty,t)-h*16+h*sin(t*8+j*2)*9];
  return [lerp(sx,tx,t),lerp(sy,ty,t)-h*7-j*h*19];
 };
 const [x,y]=path(head),a=clamp(1-(q-1)*5.4);
 if(!a)return;
 fog(x,ground,58,9,p[1],.31*a);fog(x,y,45,28,p[2],.45*a);
 for(let j of [-1,1,0]){
  let end=max(tail,head-(j?(.045+(k===2?.08:0)):0));
  let track=u=>path(lerp(tail,end,u),j);
  if(!j||k===1)beam(track,j?1.94:k===2?2.1:3.5,a*(j?.84:1));
  else stroke(track,k===0?1.18:1,p[3],a*.94);
  if(j&&k===2)mote(...path(end,j),8,.1,a);
 }
 for(let i=0;i<26;i++){
  let t=q-(i+.5)/39;if(t<0||t>=1)continue;
  const drift=(q-t)*2,[xx,yy]=path(t);
  let yy2=yy+drift*(noise(3*i)-.42)*36+drift**2*7;
  let b=clamp(1-drift*.72)*a;
  if(i%4===1)mote(xx,yy2,6*b,drift*4+i,b);
  else if(i%7===0)glint(xx,yy2,5*b,b);
  else shard(xx,yy2,2.8*b,1.3,0,p[2+i%3],b);
 }
 if(q>1)return;
 if(k===0){
  for(let j of [1,-1])mote(x-9,y+j*3,13,j*.38,a);
  mote(x+1,y,15,.04,1);
 }else if(k===1){
  for(let j of [1,-1])beam(u=>[x-32+u*42,y+j*(sin(u*PI)*9-3)],2.2,a);
  mote(x,y,12,0,1);
 }else{
  diamond(x-3,y,21,11,1,.8);mote(x,y,15,0,1);
 }
 glint(x+3,y,k===2?9:6);
}
function slash(q){
 const e=out(clamp(q)),a=clamp(1.53-q*1.72)*clamp(q*11);
 let start=-2.7+e*2.06,span=.2+3.35*sin(PI*.86*e);
 if(k===0){
  const curve=(u,j)=>[tx-23+cos(start+u*span)*(54-8*j),ty-8+sin(start+u*span)*(45-j*7)];
  beam(u=>curve(u,0),6,a);stroke(u=>curve(u,1),1.3,p[3],a);
  for(let j=0;j<9;j++)mote(...curve(j/9,noise(j)*4-2),5+j%3,j+q*4,a);
 }else if(k===1){
  for(let j=0;j<3;j++){
   let z=clamp(q*1.9-.09*j);
   let path=u=>[tx-70+u*z*142+j*6,ty+19+j*8-(u*z)**2*83-j*7*u];
   beam(path,4.7-j*.84,a);stroke(u=>[path(u)[0],path(u)[1]+6],1,p[3],a);
  }
 }else{
  for(let j of [-1,1]){
   let z=clamp(q*2.6-(j+1)*.15);
   const l=u=>[tx-61+u*z*122,ty+j*(34-82*u*z)];
   beam(l,4,a);mote(...l(1),12,-j*.7,a);
  }
  diamond(tx,ty,28,37,.88,a*.54);
 }
 fog(tx,ty,57,39,p[2],.27*a)
}
function field(q){
 const r=82*out(clamp(q*1.55)),a=clamp(q*6)*clamp((1-q)*3.4),y=ground-2;
 fog(tx,y,r*1.23,r*.34,p[1],.26*a);
 for(let j=0;j<3;j++){
  let b=q*3+j*tau/3;
  ellipse(tx,y,r,r*.27,b,1.93,1.3,p[2],a);
  ellipse(tx,y,r*.93,r*.25,b,1.76,.77,p[3],a);
 }
 if(k===2)diamond(tx,y,r*1.13,r*.33,1.4,a);
 for(let j=0;j<12;j++){
  let b=j*tau/12+(k===2?0:q*2),x=tx+r*cos(b),yy=y+r*.27*sin(b);
  if(k===2)glint(x,yy,5,a);else mote(x,yy,5,b+.7,a);
 }
 if(q<.38)return;
 const t=clamp((q-.38)*1.91),f=clamp((1-t)*4.3)*a;
 for(let j=0;j<6;j++){
  const sign=j%2?1:-1,n=floor(j/2),dx=sign*(27+n*21);
  const z=clamp(1.22*t-noise(j+4)*.19),rise=out(z),base=y-1+sin(j*4)*8;
  const h=(44+noise(j)*45)*rise;
  const xx=tx+dx;
  if(z<=0)continue;
  if(k===2){
   const v=dx*.31*rise;
   const height=h*(1-.56*z**4),w=(10-4*z)*clamp(z*9);
   const origin=xx+v*z,tip=[origin+v,base-height];
   let pts=[[origin-w,base],[origin-w+v*.57,base-height*.58],tip,[origin+w+v*.43,base-height*.43],[origin+w,base]];
   fog(origin,base-8,26,29,p[1],.49*f*rise);
   shape(pts,p[0],f*.81);
   shape([pts[0],pts[1],tip,[origin+2,base]],p[1],f*.9);
   shape([pts[1],tip,[origin+2,base-height*.25]],p[3],f);
   shape([tip,pts[3],[origin+2,base-height*.25]],p[5],f);
   stroke(u=>[lerp(tip[0],pts[1][0],u),lerp(tip[1],pts[1][1],u)],1.5,p[4],f);
   glint(...tip,4*f,f*rise);
   if(z>.46)mote(tip[0]+v*.55,tip[1]-(z-.46)*72,7,sign*1.94,f);
  }else if(k===1){
   // Two waves break inward, their crests travel faster than their roots.
   const u0=clamp(z**3),size=(.9+.14*n);
   const path=(u,d=0)=>{
    const b=lerp(u0,1,u)*rise;
    return [tx+sign*(17+n*11+size*48*sin(PI*b*.89)+d*b),base-h*size*(.93*sin(b*2.17)+.13*b)];
   };
   fog(...path(.64),24,22,p[2],f*.19);
   beam(path,(4.4-n*.9)*rise,f);
   stroke(u=>path(u,7),1.1,p[3],f);
   for(let m=0;m<4;m++){
    const [x,y0]=path(.86+noise(m+j)*.14);
    const ang=-2+noise(m+j*3)*1.4;
    mote(x+sign*(m-2)*6*z,y0-(7+m*7)*sin(z*PI),4.3-m*.54,ang,f);
   }
  }else{
   const path=u=>{
    let v=lerp(z**2,1,u);
    return [tx+dx*.53+sign*(v*v*30+(n-1)*v*26)*rise,base-h*(1.7*v-.7*v*v)];
   };
   stroke(path,1.35,p[2],f);stroke(path,.68,p[4],f);
   for(let m=0;m<5;m++){
    const [x,y0]=path(1-m*.18);
    const r=sin(z*PI)*m*6;
    mote(x+cos(m*3+j)*r,y0+sin(m*3+j)*r,8.2-m*1.28,j*2+z*3+m,f);
   }
  }
 }
}
function burst(t){
 if(t<0||t>1)return;
 const a=clamp(1-t*4.5),h=out(clamp(t*5));
 fog(tx,ty,65,51,p[2],a*.56);
 fog(tx+5,ground,90,15,p[2],.35*(1-t)**2);
 for(let j=0;j<2;j++){
  let r=25+out(t)*(50+j*15);
  ellipse(tx+6,ground,r,r*.18,.15+j*PI,2.5,1.65,p[3],.88*clamp(1-t*2.3));
 }
 for(let i=0;i<8;i++){
  let b=i*2.4-.4,r=(.35+noise(i)*.65)*(15+34*h),x=tx+r*cos(b),y=ty+r*sin(b)*.85;
  if(i%3===1)continue;
  stroke(u=>[lerp(tx,x,u),lerp(ty,y,u)],u=>2.9*(1-u)**1.8,p[i%2+2],.86*a);
  stroke(u=>[lerp(tx,x,u),lerp(ty,y,u)],u=>2.25*(1-u),p[4],a);
 }
 if(k===0){
  for(let i=0;i<6;i++){
   const dir=i*tau/6-.8;
   stroke(u=>[tx+cos(dir+u*.48)*u*63*h,ty+sin(dir+u*.48)*u*48*h],2.4,p[2],a);
  }
 }else if(k===1){
  for(let i=0;i<3;i++){
   const b=i*tau/3+t*6,r=out(t)*44+12;
   beam(u=>[tx+r*cos(b+1.74*u),ty+r*.82*sin(b+1.74*u)],2.25,clamp(1-t*3.7));
  }
 }else{
  diamond(tx,ty,12+h*23,15+h*26,1.1,a);
  diamond(tx,ty,5+h*22,10+h*22,.8,a);
 }
 // Independent lifetimes, gravity and a damped bounce on the road.
 for(let i=0;i<25;i++){
  const u=t/(.36+noise(i+42)*.64);
  if(u>=1)continue;
  const b=i*2.4,v=25+noise(i+10)*87,l=clamp(3.7*(1-u));
  let x=tx+(cos(b)+.35)*v*(1-(1-u)**2),y=ty+(sin(b)-.46)*v*u*2.3+145*u*u;
  const floorY=ground+noise(i+54)*13-5;
  if(y>floorY)y=floorY-abs(sin((y-floorY)/15))*8*(1-u);
  if(i%4===0||i%9===0)mote(x,y,(3.4+noise(i+6)*5.3)*l,b+u*(k===2?1.2:6.3),l);
  else if(i%3===0)glint(x,y,(2+noise(i)*5)*l,l);
  else shard(x,y,1.7+5*(1-u)**3,1.25,b,p[2+i%3],l);
 }
 if(a>0)glint(tx,ty,14*a+4,a,-.18);
}
const DURATION=1830,IMPACT=955,RELEASE=485;
function effect(ctx,style,attack,ms){
 p=inks[style];k=style;back=ctx;
 fx.clearRect(0,0,720,240);
 if(ms>=120&&ms<RELEASE+88)cast((ms-120)/(RELEASE-120));
 const q=(ms-RELEASE)/(IMPACT-RELEASE);
 if(attack===0&&q>=0&&q<1.19)flight(q);
 if(attack===1&&q>=0&&q<1){
  stroke(u=>[sx+u*(tx-sx)*q,sy-12*sin(u*PI)+u*(ty-sy)],.92,p[2],sin(q*PI)*.82);
  glint(lerp(sx,tx,q),lerp(sy,ty,q),5,sin(q*PI));
 }
 if(attack===1&&q>.64&&q<1.55)slash(q-.64);
 if(attack===2&&q>=0&&q<2)field(q/2);
 if(ms>=IMPACT)burst((ms-IMPACT)/830);
 // Snap vector coverage to texels while retaining the alpha of intentional fades.
 if(ms>=120){
  const pixels=fx.getImageData(150,0,490,240),data=pixels.data;
  for(let i=3;i<data.length;i+=4){
   const a=data[i];if(a>0&&a<255)data[i]=a<56?0:a>172?255:Math.round(a/32)*32;
  }
  fx.putImageData(pixels,150,0);
  ctx.drawImage(layer,0,0);
 }
}

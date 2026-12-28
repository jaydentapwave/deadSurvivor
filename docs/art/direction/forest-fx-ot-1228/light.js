// V2. All timings here are preview timings. World light and the emissive layer
// are evaluated separately so the leading edge can disappear before the embers.
const halos=surface(360,120), hc=halos.getContext('2d');
const heat=[
 ['#993425','#f54e0c','#ff9520','#ffda77','#fffde0','#e37b3a'],
 ['#164978','#0879b5','#14dbc7','#8affec','#f1ffff','#90d6ff'],
 ['#532574','#9c33d9','#eb75ff','#ffc9ff','#fff5ff','#949aff']
];
const peak=(t,w)=>Math.exp(-((t/w)**2));
function floorLight(x,r,intensity,y=ground){
 if(intensity<.002)return;
 fog(x,y,r,r*.29,p[1],intensity*.65);
 fog(x,y,r*.79,r*.095,p[2],intensity*.55);
 for(let i=0;i<8;i++){
  const dx=(noise(i+48)-.5)*1.13*r,dy=(noise(i+13)-.42)*r*.25;
  fog(x+dx,y+dy,4+noise(14+i)*r*.23,.6+noise(83+i)*1.4,p[3],intensity*.29);
 }
}
function edge(path,w,a=1){
 if(a<.01||w<=0)return;
 stroke(path,w*2.25,p[1],a*.43);
 stroke(path,w*1.25,p[2],a*.97);
 stroke(path,w*.73,p[3],a,-w*.16);
 stroke(path,w*.38,p[4],a,-w*.22);
}
function pointLight(x,y,r,a){
 if(r<.1||a<.01)return;
 fog(x,y,r*2.8,r*2.45,p[1],a*.52);
 fog(x,y,r*1.4,r*1.16,p[2],a*.72);
 fog(x,y,r*.7,r*.7,p[4],a);
}
function launch(t,kind){
 const a=clamp((t-145)/320)*clamp((630-t)/145);
 if(a<=0)return;
 const flash=peak(t-482,57);
 floorLight(211,48,a*.83);
 for(let i=0;i<22;i++){
  const u=(i*.617+t*.0021)%1,rad=(1-u)*36+2;
  const b=i*2.43+t*.0023;
  let x=sx+rad*cos(b),y=sy+rad*sin(b)*.84;
  let f=sin(u*PI)*a;
  shard(x,y,1.1+2*f,.8+f*.42,b,p[i%3+2],f);
  if(i%7===0)glint(x,y,3*f,f);
 }
 if(kind!==1){
  for(let i=0;i<2;i++){
   let w=15*a+12*flash,b=i*PI+t*.01;
   stroke(u=>[sx+w*cos(b+u*2.42),sy+w*sin(b+u*2.42)],.85,p[2],a*.85);
  }
 }
 pointLight(sx,sy,13,a);
 glint(sx,sy,4*a+7*flash,a);
 shard(sx,sy,42*flash,1.1,.02,p[4],flash);
}
// A luminous head sheds discrete particles into the air it crossed.
function dart(q){
 if(q<0||q>1.58)return;
 const path=u=>{
  const v=clamp(u);
  const arch=[23,13,6][k];
  return [lerp(sx,tx,v),lerp(sy,ty,v)-arch*sin(v*PI)+(k===1?4*sin(v*tau):0)];
 };
 const lead=clamp(q),[x,y]=path(lead),fade=clamp(1-(q-1)*10);
 const angle=Math.atan2(y-path(lead-.014)[1],x-path(lead-.014)[0]);
 floorLight(x,78,fade*.48);
 for(let i=0;i<62;i++){
  const v=(i+.25)/62,t=(q-v)/(.23+noise(i+7)*.35);
  if(t<0||t>=1)continue;
  const [xx,yy]=path(v),a=(1-t)**1.45,dy=(noise(i+49)-.54)*(9+31*t);
  const px=xx+9*t,py=yy+dy-t*6;
  shard(px,py,1+noise(i)*3.4*a,.62+noise(88+i),angle,p[2+i%3],a);
  if(i%7===0)mote(px,py,4.6*a,i+t*3,a);
  if(i%11===0)glint(px,py,4*a,a);
 }
 if(!fade)return;
 const trail=(u,j=0)=>{
  let v=lerp(max(0,q-.53),lead,u),[xx,yy]=path(v);
  return [xx,yy+j*(1-u)*(k===1?11:6)*sin(8*u-5*q)];
 };
 edge(u=>trail(u),2.25,fade);
 for(let j of [-1,1]){
  if(k===2)stroke(u=>[trail(u)[0],trail(u)[1]+j*6],.55,p[3],fade*.67);
  else stroke(u=>trail(u,j),k===1?1.25:.78,p[3],fade*.94);
 }
 pointLight(x,y,10,fade*.8);
 shard(x-3,y,14,4,angle,p[3],fade);
 shard(x,y,12,2.7,angle,p[4],fade);
 if(k===0){
  for(let sign of [-1,1])mote(x-15,y+7*sign,8,angle-sign*.5,fade);
 }
 if(k===1)ellipse(x-1,y,8,6,q*8,4.2,1,p[3],fade);
 if(k===2){diamond(x-3,y,18,10,.72,fade);glint(x,y,9,fade,.03)}
}
function cut(dt){
 // The traveling blade reaches the front of the target on the hit frame.
 if(dt < -444||dt>240)return;
 const v=clamp((dt+447)/340);
 const path=u=>[lerp(sx,tx-46,u),sy-26*sin(u*PI)+u*6];
 const wind=sin(PI*v);
 if(wind>.01){
  const [x,y]=path(v);
  stroke(u=>path(v*(.32+.68*u)),.84,p[3],wind*.93);
  glint(x,y,4.6*wind,wind);
  for(let i=0;i<15;i++){
   const t=v-i*.034;if(t<0)continue;
   const [xx,yy]=path(t);
   shard(xx,yy+sin(i*2)*i*.6,1.3,.92,.2,p[3],wind*(1-i/15));
  }
 }
 const dirs=k===0?[1]:k===1?[-1, -1]:[1,-1];
 dirs.forEach((d,j)=>{
  const t=dt-j*(k===2?46:28);
  const head=clamp((t+106)/174),tail=clamp((t+18)/192);
  const energy=clamp((t+110)/55)*clamp((168-t)/139);
  if(energy<=.005)return;
  const path=u=>{
   const b=lerp(tail,head,u);
   return [tx+(b-.61)*200,ty+(b-.61)*d*(k===2?65:42)+
     (k===2?0:d*(sin(PI*b)-.93)*21)-j*12];
  };
  const [x,y]=path(1);
  fog(x,y,41,19,p[1],energy*.4);
  edge(path,(j?1.62:3.15),energy);
  stroke(u=>[path(u)[0],path(u)[1]-d*(6+sin(PI*u)*4)],.52,p[3],.81*energy);
  floorLight(x,74,.48*energy);
  for(let i=0;i<16;i++){
   const [xx,yy]=path(noise(i)),l=energy*noise(98+i);
   shard(xx,yy+(noise(i+54)-.5)*15,2+l*6,.82,d*.18,p[3],l);
  }
 });
}
function surge(dt){
 if(dt< -470||dt>490)return;
 const a=clamp((dt+470)/240)*clamp((490-dt)/348);
 const u=clamp(1+dt/465);
 floorLight(tx+12,130,a*(.43+.50*peak(dt,163)));
 for(let i=0;i<48;i++){
  const n=noise(i),b=noise(i+863)*tau,v=(u+n)%1;
  const w=(1-v)*84+14;
  const x=tx+12+w*cos(b),y=ground+w*.2*sin(b)-v*(25+noise(i+93)*58);
  const f=sin(v*PI)*a*(1-clamp((dt+25)/189));
  if(i%6===0)glint(x,y,4.1*f,f);else shard(x,y,1+f*1.4,.94,-1.18,p[3+i%2],f);
 }
 for(let i=0;i<3;i++){
  const b=tau*i/3+u*2.65;
  ellipse(tx+12,ground,80*u,13*u,b,1.82,.75,p[3],a*(1-clamp((dt+60)/200)));
 }
 // Independent waves leave the central silhouette visible.
 for(let j of [0,1,2,3,4,5,6,7,8,9]){
  const n=floor(j/2),sign=j%2?1:-1,t=dt-32*n+45;
  if(t<0)continue;
  const rise=out(clamp(t/147)),life=clamp(t/46)*clamp((276-t)/176);
  if(life<.01)continue;
  const x=tx+21+sign*(n*16+18),y=ground+(j%3-1)*4;
  const h=(51+noise(j+3)*53-n*4)*rise;
  const bent=(k===0?.28:k===1?.62:.08)*sign;
  const path=u=>[x+bent*u*u*h+(k===1?sign*9*sin(u*PI):0),y-h*u];
  const [xx,yy]=path(1);
  fog(x,y-9,32,24,p[1],life*.34);
  edge(path,(k===1?3.35:2.2)*life,life);
  if(k===2){
   const r=11*life;
   shape([[x-r,y],[xx,yy],[x+r*.6,y-h*.4],[x+r,y]],p[1],life*.76);
   shape([[x-r,y],[xx,yy],[x-1,y]],p[3],life*.8);
   stroke(path,1.5,p[4],life);
  }
  for(let m=0;m<7;m++){
   const f=noise(j*62+m+36),z=life*(.3+.7*f);
   const [px,py]=path(.55+.45*f);
   const x2=px+(noise(22+j*102+m)-.5)*24;
   if(m%3===0)mote(x2,py,5.9*z,-PI*.5+sign*(.45+t*.005),z);
   else shard(x2,py,5*z,.68,-PI*.5+bent,p[3],z);
  }
 }
}
function contact(dt,attack){
 if(dt<0||dt>815)return;
 const x=tx,y=ty-3,burst=peak(dt-22,43);
 const lift=clamp(dt/47),ring=clamp((233-dt)/233);
 pointLight(x,y,18*burst+7*ring,burst*.74);
 floorLight(x+7,96,peak(dt-44,90)*.7);
 if(dt<220){
  const r=18+out(clamp(dt/213))*58;
  for(let i of [0,1]){
   const start=i*PI+lift*.27;
   ellipse(x+4,ground,r,r*.15,start,2.5,1.12,p[3],ring*.79);
  }
  shard(x,y,8+65*burst,1.1,0,p[4],burst);
  shard(x,y,6+23*burst,1.48,-1.25,p[4],burst);
  glint(x,y,12*burst,burst);
 }
 const count=attack===2?62:42;
 for(let i=0;i<count;i++){
  const seed=noise(i+1111);
  const age=dt-22*noise(i+65);
  const t=age/(188+seed*546);
  if(t<=0||t>=1)continue;
  const dir=i%4===0?-1:1;
  const dx=dir*(20+noise(i+166)*91),dy=20+noise(i+182)*111;
  const progress=1-(1-t)**2;
  const px=x+dx*progress,py=y-dy*progress+(dy+23)*t*t;
  const alpha=clamp((1-t)*1.65);
  const tilt=Math.atan2((dy+23)*t-dy*(1-t),dx*(1-t));
  if(i%9===2)mote(px,py,4.6*alpha,tilt+t*3,alpha*.88);
  else if(i%13===4)glint(px,py,4.1*alpha,alpha);
  else{
   const len=.83+noise(i+18)*8.6*peak(age,108);
   shard(px,py,len+1.6,1.53,tilt,p[1],alpha*.69);
   shard(px,py,len,1.02,tilt,p[3+(i%2)],alpha);
  }
  if(i%4===1)fog(px,py,5,5,p[2],alpha*.36);
 }
}
// A soft low-resolution light pass underneath the crisp half-size sprite layer.
function illuminate(ctx,style,type,ms){
 p=heat[style];k=style;back=ctx;
 const dt=ms-IMPACT;
 if(ms<145||dt>815)return;
 fx.clearRect(0,0,720,240);
 launch(ms,type);
 if(type===0)dart((ms-RELEASE)/(IMPACT-RELEASE));
 if(type===1)cut(dt);
 if(type===2)surge(dt);
 contact(dt,type);
 hc.clearRect(0,0,360,120);hc.drawImage(layer,0,0,360,120);
 ctx.save();ctx.setTransform(1,0,0,1,0,0);
 ctx.imageSmoothingEnabled=true;ctx.globalCompositeOperation='lighter';
 ctx.filter='blur(8px)';ctx.globalAlpha=type===2?.48:.67;ctx.drawImage(halos,0,0,1440,480);
 ctx.restore();
 ctx.save();ctx.globalCompositeOperation='screen';ctx.drawImage(layer,0,0);ctx.restore();
 // Let the hit reaction show through the back row of erupting light.
 if(type===2&&dt>25&&dt<340){
  const f=dt<180?20+floor(dt/45):floor(ms/300)%4;
  const step=dt<220?sin(PI*sqrt(dt/220))*5:0;
  ctx.save();ctx.globalAlpha=.76*clamp((dt-25)/87)*clamp((340-dt)/105);
  ctx.drawImage(images.marten,f%8*128,floor(f/8)*80,128,80,Math.round(472+step)-64,ground-74,128,80);
  ctx.restore();
 }
}

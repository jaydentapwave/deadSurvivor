// Only the attacking pair holds its pose. Particles continue through the hit.
const attacks=[
 // local hold (ms), knockback, lift, recovery (ms), direction, accent
 [44,10,4,226,-.73,'#f3b14f'],
 [72,14,6,298,.96,'#ff9547'],
 [34,13,2,209,-.05,'#a3d9ef'],
 [78,11,8,321,1.31,'#ffc364'],
 [28,7,2,174,.28,'#eace95'],
 [42,8,6,266,-1.23,'#ff7633']
];
function motionTime(id,age){
 if(!strong||age<0)return age;
 const hold=attacks[id][0],u=max(0,age-hold);
 // Freeze at the contact pose, then return the stolen time during recovery.
 return u+hold*smooth((u-85)/292);
}
function push(id,age){
 if(age<=0)return [0,0];
 const [hold,dist,height,life]=attacks[id],u=sat((age-hold)/life);
 const x=u<.27?ease(u/.27):1-smooth((u-.27)/.73);
 const skip=sat((u-(id===3?.09:0))/.52);
 return [dist*x,height*4*skip*(1-skip)];
}
const lit=bitmap(128,80),lc=lit.getContext('2d');
// Only the struck silhouette changes colour. Keep the ground and all other
// characters at their original exposure, including during simultaneous hits.
function showEnemy(v){
 const {foe,ex,y,ef,age,id}=v;
 const [hold]=attacks[id];
 const w=128,h=80,x=ef%8*w,row=Math.floor(ef/8)*h;
 const t=age-hold;
 const hue=id>=6?attacks[id][5]:id===2?'#cceaff':id===5?'#ffa958':'#ffde9e';
 const intensity=age<0?0:.56*(1-sat((t+hold*.4)/65));
 const lean=.065*sin(PI*sat(t/139));
 g.save();g.translate(ex,y);
 g.save();g.scale(1,.177);
 const shadow=g.createRadialGradient(0,0,0,0,0,41);
 shadow.addColorStop(0,'#150e17ee');shadow.addColorStop(.51,'#28161ca2');shadow.addColorStop(1,'#24171a00');
 g.fillStyle=shadow;g.fillRect(-45,-45,90,90);g.restore();
 g.translate(0,-round(v.lift));g.rotate(lean);
 if(intensity>0){
  lc.clearRect(0,0,w,h);lc.drawImage(actors[foe],x,row,w,h,0,0,w,h);
  lc.save();lc.globalCompositeOperation='source-atop';lc.globalAlpha=intensity;lc.fillStyle=hue;lc.fillRect(0,0,w,h);lc.restore();
  g.drawImage(lit,-w/2,6-h);
 }else g.drawImage(actors[foe],x,row,w,h,-w/2,6-h,w,h);
 g.restore();
}
function ray(c,x,y,r,b,w,col){
 sliver(c,x,y,r*cos(b),r*sin(b),w,col);
}
function edgeMark(c,id,age){
 const fall=sat((age-36)/115),life=1-fall;
 if(life<=0)return;
 const h=.63+.37*ease(age/37);
 let line;
 if(id===0)line=u=>[-40+86*u,29-67*u+19*u*(1-u)];
 if(id===1)line=u=>[-42+65*u+27*u*(1-u),-52+73*u];
 if(id===2)line=u=>[-40+91*u,2-6*u];
 if(line){
  const width=[4.9,6.6,2.7][id]*life;
  const base=id===2?'#467697':'#b76434';
  const bright=attacks[id][5];
  blade(c,line,fall*.82,h,width,base,bright);
  blade(c,u=>[line(u)[0],line(u)[1]-1],fall*.82,h,width*.52,pearl,'#ffffef');
  if(id!==2&&age<98){
   const side=id===0?8:-8;
   blade(c,u=>[line(u)[0]+side,line(u)[1]+3],.16+fall*.3,min(.82,h),1.13*life,bright,pearl);
  }
 }else if(id===3){
  const r=48*ease(age/92);
  for(let sign of [-1,1]){
   blade(c,u=>[sign*(3+u*r),16-6*sin(PI*u)],.05,1,2.45*life,sand,bone);
   ray(c,sign*r*.6,14,16,sign>0?-.53:-2.6,1.65*life,pearl);
  }
 }
}
function fragments(c,v){
 const {id,age}=v;
 const [hold,,,life,b,accent]=attacks[id];
 if(age<0||age>life+45)return;
 const force=[1,1.17,.81,1.17,.65,.88,1.28,0,.86,.91,.6,.76,.85,.82,.99,1.24][id];
 const side=id>=12&&id<=14?'#4d5083':id===2?'#588699':'#b45d30';
 const shock=1-sat((age-hold*.66)/84);
 const isHeavy=id===3||id===1||id===6||id===15;
 const originY=id===3?8:id===5?6:0;
 c.save();c.translate(v.cx,v.cy);
 edgeMark(c,id,age);
 c.translate(0,originY);
 // A broken-edged impact instead of a second weapon silhouette.
 if(shock>0){
  const factor=(.82+.18*ease(age/32))*force*shock;
  const points=Array.from({length:14},(_,i)=>{
   const r=[23,6,15,7,21,5,16,7,24,5,13,6,17,4][i]*factor;
   const theta=b+i*PI/7;
   return [r*cos(theta),r*sin(theta)];
  });
  poly(c,side,points.map(([x,y])=>[x+1,y+1]));
  poly(c,accent,points);poly(c,'#fff7cf',points.map(([x,y])=>[x*.78,y*.78]));
 }
 const count=id===4?6:isHeavy?12:9;
 for(let i=0;i<count;i++){
  const q=(age-6*(i%4))/(life*(.72+.09*(i%4)));
  if(q<0||q>=1)continue;
  const t=1-(1-q)**3;
  const theta=[-1.33,-.85,-.39,.11,-2.33,-2.8,.53,2.32,-1.76,-.58,2.94,-2.03][i]+(id===2?.26:id===5?-.36:0);
  const reach=force*[38,54,31,46,35,28,31,24,45,61,44,49][i];
  const r=7+t*reach;
  const x=cos(theta)*r;
  const y=min(17-originY,sin(theta)*r+(isHeavy?37:24)*q*q);
  const l=(1-q)**2*force*(i%2?16:11)+1;
  if(q<.52){
   ray(c,x,y,l,theta,1.9*(1-q),side);
   ray(c,x,y-1,l,theta,1.47*(1-q),i%2?pearl:accent);
  }else{
   c.fillStyle=i%2?accent:bone;c.fillRect(round(x),round(y),q>.79?1:2,2);
  }
 }
 c.restore();
 if(isHeavy){
  c.save();c.translate(v.cx,v.y-18);
  debris(c,4,18,age-hold*.41,5,id===3);
  c.restore();
 }
}
function landing(c,v){
 const age=v.age-attacks[v.id][0];
 if(age<25||age>264)return;
 const t=(age-25)/239;
 const x=v.ex+11;
 c.save();
 c.globalAlpha=.8*(1-t);
 for(let j=0;j<4;j++){
  const a=x+ease(t)*(10+j*7),y=v.y-1-(j%3+1)*sin(PI*t)*3;
  const r=(4+j%2*2)*(1-t*.7);
  poly(c,'#bf996a',[[a-r,y],[a-1,y-r],[a+r,y-1],[a+r*.6,y+2],[a-r*.8,y+2]]);
  c.fillStyle='#ead1a6';c.fillRect(round(a-2),round(y-r+1),round(r),1);
 }
 c.restore();
}

// Additional poses use the same grip/contact convention and actor-pixel grid.
// Order matches the fixed preview indices checked against weapon_basics in pack.
profiles.push(
 [16,56,12,1,.79],[4,28,22,11,1.1],[13,32,13,32,.79],
 [16,27,16,1,1.12],[16,41,16,3,.9],[8,27,8,1,1],
 [16,16,16,16,.94],[8,26,8,7,1.14],[16,16,16,16,1],[8,57,8,6,.82],
 [16,16,16,16,1.07],[8,16,8,16,1.07],[16,16,16,16,1.03],[16,24,16,24,.91]
);
const blessing=[0,0,0,1,0,'#91edbe'];
attacks.push(
 [86,17,6,330,.72,'#ffc474'],blessing,[42,11,3,225,.53,'#ffda98'],
 [49,13,2,232,.19,'#bee1e1'],[22,6,1,145,.24,'#ffca72'],[31,9,3,201,-.25,'#9ddbee'],
 [45,9,5,258,-.57,'#bdb8ff'],[38,8,3,216,.39,'#98e7ff'],
 [53,10,7,257,1.52,'#adbcff'],[84,15,9,335,1.07,'#ff8a44'],
 blessing,blessing,blessing,blessing
);
captions.push('묵직한 사선 베기','금빛 축복','높은 포물선','직선 관통','두 발 연사','회전 투척',
 '별빛 파열','연쇄 번개','낙뢰와 돌풍','운석 낙하','날개 축복','생명의 물방울','회복의 향','치유의 화음');
const leadTime=[103,103,103,103,259,103,132,124,245,118,108,212,202,82,131,239,186,183,185,153];
const heals=id=>stats[id].group===3;
const chains=id=>stats[id].mode==='chain';
const peak=id=>heals(id)?122:attacks[id][0]*.72;
function launcher(v){
 const id=v.id,long=id===8;
 const x=v.home+(long?51:id===9?66:71),y=v.y-(long?56:38);
 return {x,y,angle:Math.atan2(v.cy-y-(long?PI*20:0),v.cx-x)*180/PI,scale:long?.96:id===9?1.15:1};
}
function equipmentPose(v,a){
 const {id,t,cx:X,cy:Y,home:H,y:F}=v;
 const at=(x,y,angle=0,scale=1)=>({x,y,angle,scale});
 const lift=at(H+54,F-113,-68,.91);
 if(id===6){
  // Preserve velocity through the cleave, then stop the blade at the ground.
  const cut=u=>at(X+39*u+8*u*u,Y+66*u+12*u*u,32+81*u,1.03);
  if(t< -132)return path([[-508,a],[-294,at(H+44,F-121,-104,.93)],[-132,cut(-1)]],t);
  if(t<=29)return cut(t/132);
  return path([[29,cut(29/132)],[104,at(X+12,F-5,54,1.02)],[271,at(X+8,F-59,-7)],[378,at(H+54,F-128,-70,.82)],[492,a]],t);
 }
 if(id>=8&&id<=10){
  const b=launcher(v),r=-leadTime[id];
  const prepare=at(b.x-7,b.y-8,b.angle-7,b.scale);
  const recoil=at(b.x-(id===9?13:6),b.y-4,b.angle-10,b.scale);
  const pose=path([[-540,a],[-426,at(H+48,F-87,id===8?-16:-41,.91)],
   [r-92,prepare],[r,b],[r+37,recoil],[r+99,b],
   ...(id===10?[[32,b],[62,recoil],[125,b]]:[]),
   [226,at(H+60,F-71,id===8?0:-36,.97)],
   [313,at(H+46,F-116,id===8?4:-70,.84)],[438,a]],t);
  // Keep the stock in front of the caster through the two recoil poses.
  if(id!==8){
   const length=id===9?31:45;
   const stockX=pose.x-length*pose.scale*cos(angle(pose.angle));
   pose.x+=max(0,H+27-stockX)*smooth((pose.y-F+109)/22);
  }
  return pose;
 }
 if(id===11){
  // The dagger itself spins around its centre. Its point arrives first.
  const spin=u=>{
   const tilt=8-360*(1-u),theta=angle(tilt);
   return at(mix(H+39,X-13*cos(angle(8)),u)+13*cos(theta),
    mix(F-90,Y-13*sin(angle(8)),u)-14*sin(PI*u)+13*sin(theta),tilt);
  };
  if(t< -212)return path([[-462,a],[-298,at(H+30,F-110,-139)],[-212,spin(0)]],t);
  if(t<=0)return spin((t+212)/212);
  return path([[0,spin(1)],[66,at(X+7,Y,8)],[164,at(X-22,Y-14,-29)],
   [312,at(H+56,F-93,-83)],[436,a]],t);
 }
 if(id===12)return path([[-477,a],[-320,at(H+33,F-121,-32,1.13)],[-202,at(H+53,F-72,23,1.1)],
   [-133,at(H+44,F-85,-13,.85)],[133,at(H+48,F-91,6)],[384,a]],t);
 if(id===13)return path([[-391,a],[-200,at(H+39,F-106,-112,1.19)],[-65,at(H+80,F-59,-9,1.2)],
   [0,at(H+81,F-54,-3,1.2)],[105,at(H+64,F-70,-46,1.14)],[235,at(H+48,F-114,-62,1.08)],[391,a]],t);
 if(id===14)return path([[-476,a],[-276,at(H+49,F-90,-24)],[-130,at(H+58,F-119,8,1.14)],
   [56,at(H+57,F-103,16,1.09)],[255,at(H+39,F-91,-8,.95)],[416,a]],t);
 if(id===15)return path([[-487,a],[-265,at(H+42,F-133,-92,1.02)],[-92,at(H+77,F-78,-26)],
   [0,at(H+83,F-54,-12)],[114,at(H+77,F-63,-23)],[324,lift],[477,a]],t);
 // Support items lift clear of the caster. The hammer strikes a seal overhead.
 if(id===7)return path([[-452,a],[-193,at(H-21,F-128,-124,1.12)],[-124,at(H-28,F-125,-128,1.18)],
   [0,at(H-48,F-75,-211,1.18)],[64,at(H-48,F-75,-211,1.18)],[260,at(H-30,F-106,-95)],[455,a]],t);
 if(id===16)return path([[-425,a],[-247,at(H-34,F-88,0,.93)],[-102,at(H-41,F-120,0,1.21)],
   [107,at(H-41,F-114,0,1.09)],[403,a]],t);
 if(id===17)return path([[-423,a],[-240,at(H-36,F-109,-12,1.22)],[-183,at(H-42,F-102,-63,1.27)],
   [0,at(H-44,F-97,-81,1.21)],[224,at(H-35,F-99,3,1.08)],[405,a]],t);
 if(id===18)return path([[-478,a],[-287,at(H+33,F-95,-23)],[-181,at(H,F-91,3)],
   [-31,at(H-40,F-99,29,1.14)],[151,at(H,F-92,-4)],[269,at(H+24,F-95,-17)],[462,a]],t);
 return path([[-424,a],[-251,at(H-41,F-105,-18,.98)],[-152,at(H-41,F-96,10,1.04)],
  [-67,at(H-39,F-99,-6,1.01)],[8,at(H-40,F-100,6,1.03)],[190,at(H-40,F-103,-3,.97)],[421,a]],t);
}

function drawLongbow(c,art,t){
 const knot=2-12*(t< -245?smooth((t+422)/177):1-smooth((t+245)/22));
 c.drawImage(art,0,0,16,10,0,0,16,10);
 c.drawImage(art,0,54,16,10,0,54,16,10);
 c.drawImage(art,4,10,12,44,4,10,12,44);
 c.strokeStyle='#e6c891';c.lineWidth=1;c.beginPath();
 c.moveTo(2,3);c.lineTo(knot,32);c.lineTo(2,61);c.stroke();
 if(t< -245)missile(c,knot+38,32,0,38);
}
function missile(c,x,y,r,len){
 c.save();c.translate(round(x),round(y));c.rotate(r);
 c.fillStyle='#412f30';c.fillRect(-len,-1,len-2,3);
 c.fillStyle=bone;c.fillRect(-len,-1,len-3,1);
 poly(c,'#70362c',[[-len-2,-4],[-len+6,-3],[-len+10,0],[-len+6,3],[-len-2,4],[-len,0]]);
 poly(c,'#cc7943',[[-len,-3],[-len+6,-2],[-len+9,0],[-len+2,0]]);
 poly(c,'#374350',[[-10,-4],[1,0],[-10,4],[-8,0]]);
 poly(c,'#d6e9dc',[[-9,-3],[0,0],[-7,1]]);c.restore();
}
function glint(c,x,y,size,color,rotation=0){
 for(let i=0;i<4;i++){
  const a=rotation+i*PI/2;
  ray(c,x,y,size,a,size*.19,color);ray(c,x,y,size*.68,a,size*.12,pearl);
 }
 c.fillStyle=pearl;c.fillRect(round(x)-1,round(y)-1,3,3);
}
function ripple(c,x,y,r,h,col,width=1.5){
 for(let sign of [-1,1]){
  blade(c,u=>[x+r*cos(PI*u),y+sign*h*sin(PI*u)],0,1,width,col,pearl);
 }
}
function bolts(c,v,offset){
 const {id,cx,cy}=v,t=v.age-offset,r=leadTime[id],long=id===8;
 if(t< -r||t>=0)return;
 const b=launcher(v),tilt=angle(b.angle),q=1+t/r;
 const x=b.x+(long?15:0)*cos(tilt),y=b.y+(long?15:0)*sin(tilt);
 const dx=cx-x,dy=cy-y+(offset?-4:0),h=long?20:0;
 const curve=u=>[x+dx*u,y+dy*u-h*sin(PI*u)];
 if(!hiddenFx)blade(c,curve,max(0,q-.63),q,1.4,steel,pearl);
 missile(c,...curve(q),Math.atan2(dy-h*PI*cos(PI*q),dx),long?38:id===9?26:21);
}
function fork(c,x,y,X,Y,t,span,col){
 const dx=X-x,dy=Y-y,len=Math.hypot(dx,dy)||1;
 const u=sat(1+t/span),power=1-sat(t/127);
 if(!u||!power)return;
 const points=[[x,y]];
 for(let i=1;i<=7;i++){
  const s=i/7;
  const noise=i===7?0:(i%2?-1:1)*(3+3*sin(i*3+Math.floor(t/37)*3));
  points.push([x+u*(dx*s-dy/len*noise),y+u*(dy*s+dx/len*noise)]);
 }
 for(let i=1;i<points.length;i++){
  const [ax,ay]=points[i-1],[bx,by]=points[i];
  const line=s=>[mix(ax,bx,s),mix(ay,by,s)];
  blade(c,line,-.19,1.19,2.9*power,'#505785',col);
  blade(c,line,-.09,1.09,1.1*power,col,'#ffffed');
  if(i===4)ray(c,bx,by,13*power,Math.atan2(dy,dx)-.9,1.3,col);
 }
}
function spell(c,v){
 const {id,cx:X,cy:Y,age:t,home:H,y:F}=v;
 const color=attacks[id][5],u=sat(1+t/leadTime[id]);
 if(id===12&&t>=-202&&t<0){
  const streak=s=>[mix(H+53,X,s),mix(F-72,Y,s)-13*sin(PI*s)];
  if(!hiddenFx)blade(c,streak,max(0,u-.58),u,4,'#574683','#b2abff');
  glint(c,...streak(u),13,color,PI*u);return;
 }
 if(id===15&&t>=-239&&t<0){
  const q=u*(.42+.58*u),x=X+47*(1-q),y=Y-112*(1-q);
  c.save();c.translate(x,y);
  if(!hiddenFx){
   for(let i=-1;i<=1;i++){
    ray(c,i*5,0,(i?27:49)*ease(q*4),-1.17+i*.14,5.7,'#e4692b');
    ray(c,i*4,0,(i?21:36)*ease(q*4),-1.17+i*.14,3.8,'#ffcf60');
   }
  }
  c.rotate(q*4);
  poly(c,'#713429',[[-10,-2],[-6,-10],[6,-9],[12,0],[6,10],[-6,9]]);
  poly(c,'#c5572f',[[-8,-1],[-5,-9],[6,-7],[10,0],[3,4],[-4,6]]);
  poly(c,'#ffe898',[[-6,0],[-2,-8],[4,-7],[5,-2],[0,2]]);
  c.restore();return;
 }
 if(hiddenFx)return;
 if(id===12&&t>=0&&t<225){
  for(let i=0;i<5;i++){
   const r=13+ease(t/200)*28,a=PI*.4*i-.95;
   glint(c,X+r*cos(a),Y+r*sin(a)*.72,10*(1-t/225),color,a);
  }
 }else if(id===13||id===14){
  const tome=id===14;
  const pos=flightPose(v,id,v.slot,v.list.length,time/period);
  if(t< -leadTime[id]&&t> -302)glint(c,pos.x,pos.y,12*ease((t+302)/152),color);
  if(tome&&t>=-171&&t<207){
   const q=sat((t+171)/378);
   for(let i=0;i<3;i++){
    const a=PI*(q*3+i*.67);
    blade(c,s=>[X+(28+10*s)*cos(a+3*s),Y-7-22*i+7*sin(a+3*s)+18*(s-.5)],
     0,1,2.4*sin(PI*q),'#748aa6','#c1e8e2');
   }
  }
  fork(c,tome?X+16:pos.x,tome?F-119:pos.y,X,Y,t,leadTime[id],color);
  if(v.echo)fork(c,X,Y,v.echo.cx,v.echo.cy,t-114,91,color);
 }else if(id===15&&t>=0&&t<211){
  const r=52*ease(t/131);
  ripple(c,X,F-1,r,r*.22,color,3*(1-t/211));
  for(let i=-2;i<=2;i++)ray(c,X+i*11,Y+8,(24+15*cos(4*i))*(1-t/211),-1.57+i*.4,4*(1-t/211),color);
 }
}
function armoryFX(c,v){
 const {id,age:t,cx:X,cy:Y}=v;
 if(heals(id)){if(!hiddenFx)restoreFX(c,v);return}
 if(id>=8&&id<=10){bolts(c,v,0);if(id===10)bolts(c,v,140)}
 if(id>=12)spell(c,v);
 if(hiddenFx)return;
 if(id===6&&t>=-90&&t<160){
  const end=t<0?.63*(1+t/100):.63+.37*ease(t/46),start=sat(t/185);
  for(let i=0;i<2;i++){
   const curve=s=>[X-59+89*s+63*s*(1-s)-i*8-11,Y-61+91*s+i*5];
   blade(c,curve,start,end,(i?1.8:7)*(1-sat(t/160)),'#b35d38','#ffd585');
  }
 }
 if(id===11&&t>=-172&&t<0){
  const p=flightPose(v,id,v.slot,v.list.length,time/period),a=angle(p.angle);
  blade(c,u=>[p.x-13*cos(a)+14*cos(a-2*u),p.y-13*sin(a)+14*sin(a-2*u)],0,1,1.7,steel,pearl);
 }
 if(t>=0&&t<138&&[8,9,10,11].includes(id)){
  const a=id===8?.87:id===11?-.39:.23;
  ray(c,X-12*cos(a),Y-12*sin(a),47*(1-t/138),a,2.3,pearl);
 }
 if(id===10&&t>=140)fragments(c,{...v,age:t-140,cy:Y-4});
 if(v.echo&&v.echo.age>=0)fragments(c,v.echo);
 if(!strong&&t>=0)sparks(c,X,Y,t,[[22,-16],[29,4],[-9,-16]],156,id>=12);
}

// In solo review, add a practice ally or a secondary target only as needed.
// Keep them present for the entire loadout so they don't blink between turns.
function targets(team){
 const lead=team[0];
 if(!party){
  if(lead.list.some(heals))actor('guide',lead.home-87,lead.y-9,Math.floor(time/260)%5,false);
  if(lead.list.some(chains)){
   const age=chains(lead.id)?lead.age-114:-1000;
   const [dx,lift]=strong?push(lead.id,age):[0,0];
   const y=lead.y-28,x=lead.home+198;
   const extra={id:lead.id,age,foe:'toad',y,ex:x+round(dx),lift,
    ef:age>=0&&age<180?20+Math.floor(age/45):Math.floor(time/300)%4,cx:x-12,cy:y-17};
   if(strong&&age>=0)showEnemy(extra);else actor(extra.foe,extra.ex,y,extra.ef,true);
   if(chains(lead.id))lead.echo=extra;
  }
 }
 for(const v of team){
  if(party&&v.list.some(chains)){
   const next=team[(v.index+1)%team.length];
   // Use a nearby enemy in the back rank, leaving the other pairs' poses alone.
   const x=min(906,v.home+159),y=v.y-57;
   const echo={id:v.id,age:chains(v.id)?v.age-114:-1000,cx:x-12,cy:y-16,y};
   if(chains(v.id))v.echo=echo;
   const [dx,lift]=strong?push(v.id,echo.age):[0,0];
   const extra={...echo,foe:next.foe,ex:round(x+dx),lift,ef:echo.age>=0&&echo.age<180?20:0};
   if(strong)showEnemy(extra);else actor(extra.foe,extra.ex,y,extra.ef,true);
  }
  if(!heals(v.id))continue;
  const ally=party?team[v.index===0?1:v.index-1]:{hx:v.home-87,y:v.y-9};
  v.friends=stats[v.id].mode==='healArea'?[v,ally]:[party?v:ally];
 }
}
function restoreFX(c,v){
 const {id,age:t,home:H,y:F}=v;
 if(t< -315||t>535)return;
 const col=({7:'#ffcf56',16:'#a8ec91',17:'#6cddec',18:'#7cd9ac',19:'#f8c888'})[id];
 const pos=flightPose(v,id,v.slot,v.list.length,time/period);
 const r=leadTime[id];
 if(id===7&&t<171){
  const size=1-sat(t/171);
  ripple(c,H-48,F-73,18+ease(t/135)*17,5,col,2*size);
  if(t>=0)glint(c,H-48,F-76,21*size,col);
 }else if(id===16&&t<96){
  for(const sign of [-1,1])for(let i=0;i<3;i++){
   const q=1-sat(t/96);
   ray(c,pos.x+sign*12,pos.y-2+i*3,(24-i*4)*q,sign>0?-.7+i*.23:PI+.7-i*.23,2,col);
  }
 }else if(id===18){
  for(let i=0;i<3;i++){
   const q=((t+315+i*96)%305)/305;
   blade(c,s=>[pos.x+9*sin(s*5+q*7+i)-12*q,pos.y-10-33*q-16*s],0,1,
    2.1*(1-q)*(1-sat(t/330)),'#79a895','#c9e3cf');
  }
 }else if(id===19&&t>=-166&&t<152){
  const q=(t+166)/318;
  for(let i=0;i<3;i++)blade(c,s=>[pos.x+8+i*5+12*q+6*sin(s*PI),pos.y-16+32*s],
    0,1,1.65*(1-q),col,pearl);
 }
 v.friends.forEach(({hx:x,y},j)=>{
  const start=id===17?[H-55,F-105]:id===7?[H-48,F-75]:[H-40,F-97];
  const age=t-j*46,q=sat(1+age/r);
  const line=s=>[mix(start[0],x+(start[0]>x?26:-26),s),mix(start[1],y-39,s)-(id===17?4:22)*sin(PI*s)];
  if(q>0&&age<0&&id!==7){
   blade(c,line,max(0,q-.75),q,id===17?3.1:1.9,col,pearl);
   const [px,py]=line(q);
   if(id===17)poly(c,'#a6f2f6',[[px,py-9],[px+4,py],[px,py+5],[px-4,py]]);
   else if(id===19){
    c.fillStyle=col;c.fillRect(round(px),round(py)-9,2,10);c.fillRect(round(px)-4,round(py),6,4);
    c.fillRect(round(px)+2,round(py)-8,4,3);
   }else glint(c,px,py,7,col);
  }
  if(age<0||age>=474)return;
  const f=1-sat((age-102)/372),rise=ease(age/457);
  const radius=(14+23*ease(age/220))*(id===18?1.27:1);
  c.save();c.globalAlpha=f;
  ripple(c,x,y-1,radius,radius*.23,col,2.4);
  if(id===17||id===18)ripple(c,x,y-2,radius*.78,radius*.16,'#62cba8',1.4);
  for(let i=0;i<7;i++){
   const a=i*2.39,px=x+(i%2?-1:1)*(27+4*cos(a+rise*2)),py=y-5-((rise*48+i*17)%56);
   if(i%3&&id===19){
    c.fillStyle=col;c.fillRect(round(px)-2,round(py)-1,4,3);c.fillRect(round(px)+1,round(py)-7,1,7);
    c.fillRect(round(px)+2,round(py)-7,3,2);
   }else if(i%3&&id===17){
    const size=3+sin(a);
    poly(c,col,[[px-size,py],[px,py-size*2],[px+size,py],[px,py+size]]);
    c.fillStyle=pearl;c.fillRect(round(px)-1,round(py)-2,1,2);
   }else if(i%3&&id===16){
    const sign=i%2?-1:1;
    ray(c,px,py,12,sign>0?-.91:-2.24,2.3,col);
    ray(c,px,py,9,sign>0?-.41:-2.73,1.6,pearl);
   }else if(i%3)glint(c,px,py,3+2*sin(i+rise*PI),col);
   else{
    const k=i===0&&strong?3:2;
    for(let s=0;s<=1;s++){
     c.fillStyle=s?'#e4ffce':'#308361';
     c.fillRect(round(px)-2*k,round(py)-k+s-1,5*k,k+2-2*s);
     c.fillRect(round(px)-k-1+s,round(py)-3*k,2+k-2*s,5*k);
    }
   }
  }
  if(strong&&age<270){
   const h=1-sat(age/270);
   for(const i of [-1,1])ray(c,x+i*23,y-6,44*h,-PI/2,2.5*h,col);
  }
  c.restore();
 });
}

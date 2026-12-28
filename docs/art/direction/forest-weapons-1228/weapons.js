// Track the damaging point, not the texture centre. Local +x goes from grip to tip.
const profiles=[
 // grip x/y, contact x/y, displayed scale at rest
 [8,41,8,2,.91], [5,27,27,16,1.05], [8,57,8,1,.82],
 [8,41,8,9,.96], [12,24,12,24,.9], [8,56,8,7,.81]
];
const smooth=u=>sat(u)**2*(3-2*sat(u));
const angle=(deg)=>deg*PI/180;
function blendKey(a,b,t){
 const u=smooth(t);
 return {x:mix(a.x,b.x,u),y:mix(a.y,b.y,u),angle:mix(a.angle,b.angle,u),scale:mix(a.scale,b.scale,u)};
}
function path(keys,t){
 let i=1;while(i<keys.length-1&&keys[i][0]<t)i++;
 let [t0,a]=keys[i-1],[t1,b]=keys[i];
 return blendKey(a,b,(t-t0)/(t1-t0));
}
function orbit(v,id,j,count,clock){
 const lane=j-(count-1)*.5,phi=clock*PI*2+j*2+v.index*.93;
 // The resting weapons part slightly as the selected one moves forward.
 const evade=j===v.slot?0:smooth((v.t+504)/230)*smooth((506-v.t)/211);
 const x=v.home+lane*(count===2?50:42)+4+2*cos(phi)+evade*(heals(v.id)?(j<v.slot?41:12):-(j>v.slot?37:10));
 const y=v.y-106+Math.abs(lane)*5+2.1*sin(phi);
 const [gx,gy,tx,ty,z]=profiles[id];
 const tilt=gx===tx&&gy===ty?2:-67+lane*15;
 const scale=z*(party&&v.index ? .89 : 1);
 const axis=angle(tilt+sin(phi)*3.6);
 const len=Math.hypot(tx-gx,ty-gy)*scale*.5;
 return {x:x+cos(axis)*len,y:y+sin(axis)*len,angle:tilt+sin(phi)*3.6,scale};
}
function bowAim(v){
 const x=v.home+56,y=v.y-49;
 // Match the tangent of the leading end of the arrow at release.
 const tilt=Math.atan2(v.cy-y-15*PI,v.cx-x);
 return {x,y,angle:tilt*180/PI,scale:1};
}
function arrowFrom(v){
 const a=bowAim(v);
 return [a.x+16*cos(angle(a.angle)),a.y+16*sin(angle(a.angle))];
}
function flightPose(v,id,j,n,clock){
 const a=orbit(v,id,j,n,clock);
 if(j!==v.slot)return a;
 const t=v.t, X=v.cx,Y=v.cy,H=v.home,F=v.y;
 if(t< -540||t>=493)return a;
 if(id>=6)return equipmentPose(v,a);
 const at=(x,y,angle,scale=1)=>({x,y,angle,scale});
 const high=at(H+59,F-115,-62,.87);
 if(id===4){
  const shot=bowAim(v);
  return path([[-540,a],[-426,at(H+46,F-101,-10,.88)],[-353,at(shot.x-4,shot.y-5,-10)],[-259,shot],
    [-216,at(shot.x+4,shot.y+1,shot.angle+5)],[-90,shot],[155,highBow()],[366,a]],t);
  function highBow(){return at(H+55,F-91,6,.95)}
 }
 if(id===5)return path([[-392,a],[-228,at(H+34,F-120,-80,.93)],
  [-86,at(H+71,F-94,-57,.97)],[0,at(H+87,F-44,-5,1)],
  [64,at(H+86,F-43,-3,1)],[185,at(H+83,F-69,-34,.93)],[367,high],[468,a]],t);
 if(id===2)return path([[-442,a],[-300,high],[-200,at(H+88,F-65,-18,.93)],
  [-104,at(H+88,Y-2,-2,.94)],[0,at(X,Y,0,1.04)],
  [40,at(X+11,Y,0,1.04)],[102,at(X+5,Y-1,-1)],
  [206,at(H+89,Y-8,-5,.94)],[325,high],[454,a]],t);
 if(id===0){
  // The sword passes through the target on the upstroke.
  if(t>=-86&&t<=87){
   const u=t/87;
   return at(X+u*26-6*u*u,Y-26*u-14*u*u,-10-54*u,1.06);
  }
  const first=at(X-32,Y+12,44,1.06),last=at(X+20,Y-40,-64,1.06);
  return t<0?path([[-419,a],[-296,high],[-225,at(H+65,F-59,-38,.95)],
   [-135,at(H+69,F-21,12)],[-86,first]],t):
   path([[87,last],[173,at(X+13,Y-51,-73,1.02)],[316,high],[470,a]],t);
 }
 // A top-heavy axe and mace have different follow-through and recovery arcs.
 const heavy=id===3;
 if(t>=-115&&t<=0){
  const u=(t+115)/115;
  return at(X-(heavy?9:32)*(1-u)+12*sin(PI*u),Y-(heavy?74:62)*(1-u*u),-60+u*(heavy?110:95),1.08);
 }
 if(t<0)return path([[-434,a],[-253,at(H+45,F-117,-106,.98)],
   [-115,at(X-(heavy?9:32),Y-(heavy?74:62),-60,1.08)]],t);
 return path([[0,at(X,Y,heavy?50:35,1.08)],
   [42,at(X+7,Y+(heavy?14:11),heavy?64:52,1.08)],
   [112,at(X+5,Y+7,49,1.04)],
   [240,at(X-3,F-64,-15)],[346,high],[493,a]],t);
}
function drawWeapon(c,v,id,j,n,clock){
 const b=flightPose(v,id,j,n,clock);
 const [gx,gy,tx,ty]=profiles[id];
 const art=actors[stats[id].id],r=angle(b.angle)-Math.atan2(ty-gy,tx-gx);
 c.save();c.imageSmoothingEnabled=false;
 c.translate(round(b.x),round(b.y));c.rotate(r);c.scale(b.scale,b.scale);
 c.translate(-tx,-ty);
 if(id===8&&j===v.slot&&v.t>=-422&&v.t< -223)drawLongbow(c,art,v.t);
 else if(id===4&&j===v.slot&&v.t>=-420&&v.t< -240){
  // Move the string independently of the wood. Re-use only the bow limbs.
  const pull=v.t< -259?smooth((v.t+420)/161):1-smooth((v.t+259)/19);
  const knot=2-9*pull;
  c.drawImage(art,0,0,16,8,0,0,16,8);
  c.drawImage(art,0,40,16,8,0,40,16,8);
  c.drawImage(art,4,8,12,32,4,8,12,32);
  c.strokeStyle='#e2c995';c.lineWidth=1;c.beginPath();
  c.moveTo(2,5);c.lineTo(knot,24);c.lineTo(2,43);c.stroke();
  if(v.t< -259){
   c.fillStyle='#553824';c.fillRect(knot,23,33,3);
   c.fillStyle='#e0b681';c.fillRect(knot,23,34,1);
   poly(c,'#d9e2d3',[[knot+26,21],[knot+35,24],[knot+26,27]]);
   poly(c,'#bf7450',[[knot-2,20],[knot+6,21],[knot+10,24],[knot,24]]);
  }
 }else c.drawImage(art,0,0);
 c.restore();
}
function drawImpact(c,v){
 const {id,t,cx,cy}=v;
 if(id!==4&&t<0)return;
 c.save();c.translate(cx,cy);
 const [ax,ay]=arrowFrom(v);
 if(id===4)shortbow(c,t,ax-cx,ay-cy);
 else if(id===5)ember(c,t);
 else{
  // Keep the projectile-free melee cues local to the blade, after contact.
  const age=[16,13,8,8][id];
  marks[id](c,t+age);
 }
 c.restore();
}

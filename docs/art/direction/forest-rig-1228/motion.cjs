const {joints,parents}=require('./parts.cjs');
const rad=Math.PI/180;
const rotate=([x,y],a)=>[x*Math.cos(a*rad)+y*Math.sin(a*rad),y*Math.cos(a*rad)-x*Math.sin(a*rad)];
const add=([x,y],[u,v])=>[x+u,y+v], sub=([x,y],[u,v])=>[x-u,y-v];
const angle=([x,y])=>Math.atan2(-y,x)/rad;
const wrap=a=>((a+540)%360)-180;
const round=n=>Math.round(n*1e4)/1e4;
const clips={
 idle:[250,250,240,240,240,240,90,450],
 walk:Array(12).fill(40),
 attack:[50,55,45,32,33,76,51,52,56,55,45,50]
};
const fullClips={...clips,hit:[22,27,32,34,35,30],down:[45,45,50,50,55,60,65,90],rise:[45,40,40,35,35,30,30,25]};
const recoil=[
 [0,0,0,0,0,0,0,0,0,0],[-3,0,19,55,37,13,34,-1,1,0],
 [-5,1,38,88,60,17,55,-2,2,1],[-4,2,29,71,51,12,38,-1,1,1],
 [-1,1,11,32,21,5,19,0,-1,0],[0,0,0,0,0,0,0,0,0,0]
];
// x, y, shoulder rotation, forearm rotation, hand, rear upper, rear lower,
// head lead, pack lag, shoulder follow. Angles are absolute offsets in degrees.
const attack=[
 [0,0,0,0,0,0,0,0,0,0],
 [-1,1,-13,19,9,9,20,-1,0,0],
 [-3,3,-28,45,30,16,52,-1,1,-1],
 [-2,3,-7,73,54,12,62,0,2,0],
 [1,1,46,100,74,-3,49,1,0,2],
 [5,0,99,103,90,-14,25,2,-2,5],
 [5,1,97,101,86,-10,20,2,-1,5],
 [4,1,82,105,82,-12,22,2,0,4],
 [2,2,49,92,64,2,32,1,1,2],
 [1,1,19,63,35,5,24,0,1,1],
 [0,1,1,27,10,3,8,0,0,0],
 [0,0,0,0,0,0,0,0,0,0]
];
// Transfer weight before lowering the hips. Lead the recovery with the
// supporting hand. Each style has separate hip, head and pack timing.
const falls={
 porter:{times:[0,.04,.16,.37,.66,.96,1,.94],x:3,depth:13,bow:22,lean:5,pack:12,
         arm:[15,6,4],rear:[16,39],knee:'near'},
 point:{times:[0,.12,.36,.68,.98,.89,1,1],x:-4,depth:14,bow:-9,lean:-3,pack:-9,
        arm:[-17,-10,-23],rear:[35,65],knee:'far'},
 cast:{times:[0,.04,.13,.23,.54,.74,.96,1],x:0,depth:8,bow:17,lean:2,pack:3,
       arm:[38,109,94],rear:[-23,-25],knee:'both'},
 courier:{times:[0,.14,.41,.79,1,.85,.9,.92],x:6,depth:14,bow:29,lean:6,pack:14,
          arm:[47,26,41],rear:[26,9],knee:'near'},
 palm:{times:[0,.03,.16,.45,.76,.93,.97,.95],x:-2,depth:13,bow:11,lean:1,pack:-4,
       arm:[48,129,112],rear:[14,4],knee:'far'}
};
function animate(a,clip,f){
 const p=a.pivots,w={},walking=clip==='walk',strike=clip==='attack',big=p[0][0]>23;
 let params=attack[0];
 if(clip==='idle'){
  const breath=[0,0,-1,-1,-2,-1,-1,0][f];
  params=[0,breath,0,-breath*2,0,0,0,0,0,0];
 }
 const folding=clip==='down'||clip==='rise',fall=clip==='rise'?7-f:f;
 if(clip==='hit')params=recoil[f];
 const style=falls[a.style||(big?'porter':'courier')];
 const drop=folding?style.times[fall]:0;
 const following=folding?style.times[Math.max(0,fall-1)]:0;
 if(folding){
  const guard=[0,.3,.55,.46,.25,.08,0,0][fall];
  const [upper,lower,hand]=style.arm,[far,fore]=style.rear;
  params=[round(style.x*drop-guard*3),Math.round(style.depth*drop),
   upper*drop+guard*16,lower*drop+guard*55,hand*drop+guard*45,
   far*drop+guard*20,fore*drop+guard*45,Math.round(style.lean*drop),
   Math.round(-style.x*(drop-following)),0];
 }
 if(strike){
  params=[...attack[f]];
  const lift=[0,.18,.4,.65,.86,1,1,.95,.72,.44,.16,0][f];
  if(a.style==='point'){
   params[2]+=lift*9; params[3]-=lift*4; params[4]+=lift*15;
   params[5]-=lift*8; params[6]-=lift*12; params[9]*=.8;
  }else if(a.style==='cast'){
   params[2]+=lift*14;params[3]+=lift*9;params[4]+=lift*10;
   params[5]=lift*45;params[6]=lift*75;params[9]*=.53;
   params[0]=Math.round(params[0]*.6);params[1]-=Math.round(lift*2);
  }else if(a.style==='palm'){
   params[2]-=lift*6;params[3]+=lift*10;params[4]+=lift*26;
   params[5]+=lift*12;params[9]*=.75;
  }
 }
 if(walking){
  const swing=Math.cos(f*Math.PI/6);
  params=[0,[0,1,1,0,-1,-1][f%6],25*swing+6,34*swing+18,24*swing+12,-22*swing-4,-24*swing+3,1,0,0];
 }
 const [dx,dy,u,v,hand,back,fore,lead,lag,reach]=params;
 function set(i,point,deg=0){w[joints[i]]={point,deg}}
 function link(i,deg){set(i,add(w[joints[i-1]].point,rotate(sub(p[i],p[i-1]),w[joints[i-1]].deg)),deg)}
 set(0,add(p[0],[dx,dy]),-style.bow*drop*.36);
 set(1,add(p[1],[dx+lead,dy+(walking&&f%6===1?-1:0)+Math.round(following*2)]),-style.bow*following);
 set(2,add(p[2],[dx+lag,dy+(walking?[0,-1,0,1,1,0][f%6]:clip==='idle'&&f===4?1:0)]),-style.pack*following);
 set(3,add(p[3],[dx+reach*1.35,dy+Math.round(reach*.18)]),u);
 link(4,v);link(5,hand);
 set(6,add(p[6],[dx-Math.round(reach*.33),dy]),back);
 link(7,fore);link(8,fore*.6);
 for(const j of [9,12]){
  const rear=j===12;
  const hip=add(p[j],[walking?(rear?-3:3):Math.round(dx*.55),Math.max(-1,Math.round(dy*.6))]);
  let foot=p[j+2],knee=p[j+1];
  if(walking){
   const g=(f+(rear?6:0))%12;
   // Shared contact line, 3 px/frame on the ground. The raised shoe passes
   // behind the other leg and travels forward only after the toe leaves.
   const center=a.center??(big?25:19);
   foot=[center+[9,6,3,0,-3,-6,-9,-10,-7,-1,5,9][g],
         foot[1]+(rear&&a.style==='palm'?1:0)-[0,0,0,0,0,0,0,2,5,6,4,2][g]];
  }
  if(folding){
   const t=drop;
   const planted=style.knee==='both'||(rear?style.knee==='far':style.knee==='near');
   hip[1]=p[j][1]+Math.round(dy*.83);
   const floor=p[j+2][1]+(a.style==='cast'?6:7);
   const target=[planted?p[j][0]+Math.round(dx*.5):p[j+2][0]+2,floor-(planted?5:11)];
   knee=knee.map((val,i)=>Math.round(val+(target[i]-val)*t));
   if(planted)foot=[foot[0]+Math.round((rear?-3:2)*t),foot[1]];
   else foot=[foot[0]+Math.round((rear?3:-2)*t),foot[1]];
  }
  if(walking||strike||clip==='hit'){
   const diff=sub(foot,hip),d=Math.hypot(...diff),len=Math.hypot(...sub(p[j+1],p[j])),lower=Math.hypot(...sub(p[j+2],p[j+1]));
   const t=Math.min(.64,Math.max(.42,(len*len-lower*lower+d*d)/(2*d*d)));
   const bend=walking?Math.min(4,Math.sqrt(Math.max(0,len*len-t*t*d))*.78):0;
   knee=walking?[hip[0]+diff[0]*t+bend*diff[1]/d,hip[1]+diff[1]*t-bend*diff[0]/d]:
    add(knee,[Math.round(dx*(rear?.48:.27)+dy*.5),Math.round(dy*.4)]);
  }
  set(j,hip,wrap(angle(sub(knee,hip))-angle(sub(p[j+1],p[j]))));
  set(j+1,knee,wrap(angle(sub(foot,knee))-angle(sub(p[j+2],p[j+1]))));
  set(j+2,foot);
 }
 return w;
}
function skeleton(a,img,timing=clips){
 const root=[Math.floor(img.width/2),img.height];
 const bones=[{name:'root'}],animations={};
 for(const [i,name] of joints.entries()){
  const parent=parents[i], [x,y]=sub(a.pivots[i],a.pivots[joints.indexOf(parent)]||root);
  bones.push({name,parent,x,y:-y});
 }
 for(const [clip,durations] of Object.entries(timing)){
  const tracks={},slots={},animation={bones:tracks,slots};
  let time=0;
  for(let f=0;f<=durations.length;f++){
   const pose=animate(a,clip,clip==='down'||clip==='rise'?Math.min(f,durations.length-1):f%durations.length);
   for(const {name,parent,x,y} of bones.slice(1)){
    const b=pose[name],par=pose[parent]||{point:root,deg:0};
    const [rx,ry]=rotate(sub(b.point,par.point),-par.deg);
    const t=tracks[name]??={translate:[],rotate:[]};
    t.translate.push({time,x:round(rx-x),y:round(-ry-y)});
    t.rotate.push({time,value:round(wrap(b.deg-par.deg))});
   }
   time=round(time+(durations[f]||0)/1000);
  }
  if(clip==='idle')slots.head={attachment:[{time:0,name:'head'},{time:1.46,name:'blink'},{time:1.55,name:'head'}]};
  if(['down','rise','hit'].includes(clip)){
   const [start,stop]=clip==='down'?[.14,1]:clip==='rise'?[0,.16]:[.022,.115];
   slots.head={attachment:[{time:0,name:'head'},...(start===0?[]:[{time:start,name:'blink'}]) ]};
   if(start===0)slots.head.attachment[0].name='blink';
   if(stop<time)slots.head.attachment.push({time:stop,name:'head'});
  }
  animations[clip]=animation;
 }
 return {bones,animations};
}
module.exports={skeleton,clips,fullClips};

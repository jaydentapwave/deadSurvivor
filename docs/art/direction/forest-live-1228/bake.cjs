// Local creature rigs. The artwork faces left. Each leg has a planted toe,
// a release phase and a passing pose. Only the rendered cels go into Unity.
const fs=require('fs'),path=require('path'),assert=require('node:assert/strict');
const work=path.resolve('output/verification/forest-live-1228');
const {PNG}=require(path.resolve('output/verification/forest-rig-1228/node_modules/pngjs'));
const art='Assets/Game/03.Resources/Art/AIGenerated/Resources/Art';
const W=128,H=80,ground=74;
const rigs={
 // neck x, secondary joint [x,y], leg root row, sole [x,phase], stride, lift, strike
 marten:  [22,[49,26],34,[[7,0],[20,4],[37,4],[54,0]],6,4,10],
 mantis:  [25,[47,35],39,[[15,0],[46,4],[64,0]],4,4,8],
 toad:    [31,[49,26],31,[[14,0],[35,0],[59,0]],2,2,5],
 pangolin:[25,[78,30],34,[[14,0],[34,4],[52,4],[67,0]],3,2,7],
 rail:    [31,[45,27],41,[[19,0],[61,4]],9,7,11],
 ant:     [23,[34,19],25,[[15,0],[24,4],[37,0],[49,4]],2,3,7]
};
const clamp=t=>Math.min(1,Math.max(0,t));
function smooth(t){t=clamp(t);return t*t*(3-2*t)}
const TAU=Math.PI*2;
function render(key,ref,f){
 const {width:w,height:h}=ref,[neck,[tailX,tailY],hip,legs,stride,lift,reach]=rigs[key];
 const walk=f>=4&&f<12, attack=f>=12&&f<20, hit=f>=20&&f<24,dead=f>=24;
 const phase=(f-4)*TAU/8;
 const breath=f<4?[0,1,2,1][f]:0;
 const recoil=hit?[.55,1,.6,.2][f-20]:0;

 const charge=attack?[.35,.78,1,0,0,0,0,0][f-12]:0;
 const strike=attack?[0,0,0,1,.92,.63,.31,.09][f-12]:0;
 const bounce=walk?(key==='toad'?[0,0,4,9,11,7,2,0][f-4]:[0,1,2,1][f%4]):0;
 const lag=walk?Math.sin(phase):breath*.34+(charge-strike)*.8-recoil;

 const center=Math.floor(w/2);
 const cel=new PNG({width:W,height:H});
 // Evaluate joint offsets in source pixels. Evaluate the leg nearest the
 // sample so opposing limbs retain separate contact phases.
 function skin(x,y){
  const top=clamp((h-1-y)/(h-hip)),head=1-smooth((x-neck+5)/13);
  const tail=smooth((x-tailX+4)/10);
  let vx=0,vy=top*(-breath+3*charge+recoil);
  vx+=top*(charge*3-strike*reach+5*recoil);
  vy+=head*top*(2*charge-strike*2-recoil*4);
  if(walk)vy-=key==='toad'?bounce:bounce*top;
  if(key==='marten'){
   const t=smooth((tailY-y)/20)*smooth((x-37)/9);
   vx+=t*(6*lag);vy+=t*(2*lag);
   vy+=head*top*(walk?Math.cos(phase)*1.6:0);
  }else if(key==='mantis'){
   const claw=(1-smooth((x-25)/10))*smooth((y-15)/12)*(1-smooth((y-37)/8));
   const sw=walk?Math.cos(phase):0;
   vx+=claw*(charge*4-strike*7+sw*2);
   vy+=claw*(-charge*7+strike*3-sw*3);
   vy-=tail*(2*lag+strike*2);
  }else if(key==='toad'){
   // Compress the haunches before takeoff. Extend the reed on release.
   vx-=(1-smooth(x/24))*strike*7;
   vy+=top*(walk?[2,4,0,-1,0,0,0,3][f-4]:0);
   vx+=tail*(charge*3-strike*2);
  }else if(key==='pangolin'){
   vy+=tail*top*(4*lag-2*strike);
   vy+=head*top*(charge*3-strike*3);
  }else if(key==='rail'){
   const wing=tail*smooth((hip-y)/12);
   vy-=wing*(4*lag+4*strike);vx+=wing*3*charge;
   vy+=head*(3*charge+strike*3+(walk?Math.cos(phase)*1.5:0));
  }else{
   const sac=tail*smooth((hip-y)/8);
   vx+=sac*(x-43)*(.09*breath+.24*charge);
   vy+=sac*(y-14)*(.09*breath+.24*charge)-sac*lag*2;
   vx+=head*smooth((12-y)/9)*lag*3;
  }
  if(walk&&y>hip&&key!=='toad'){
   const weight=smooth((y-hip)/(h-hip-2));
   let mix=legs[0][1]/4;
   for(let k=1;k<legs.length;k++){
    const gap=legs[k][0]-legs[k-1][0];
    mix+=(legs[k][1]-legs[k-1][1])/4*smooth((x-legs[k-1][0])/gap);
   }
   const j=f-4,lifts=[0,0,0,0,0,.6,1,.6];
   vx+=weight*stride*[-1,-.5,0,.5,1,.5,0,-.5][j]*(1-2*mix);
   vy-=weight*lift*(lifts[j]*(1-mix)+lifts[(j+4)%8]*mix);
  }
  return [vx,vy];
 }
 // Inverse skinning followed by nearest sampling preserves the project palette.
 const ox=64-center,oy=ground-h;
 if(dead)require('./falls.cjs')(key,ref,cel,f-24);
 else for(let j=1;j<ground;j++)for(let i=1;i<W-1;i++){
  const u=i-ox,v=j-oy;
  let x=u,y=v;
  for(let pass=0;pass<5;pass++){
   const [dx,dy]=skin(x,y);
   x=.25*x+.75*(u-dx);y=.25*y+.75*(v-dy);
  }
  x=Math.round(x);y=Math.round(y);
  if(x<0||x>=w||y<0||y>=h)continue;
  const pixel=ref.data.readUInt32BE(4*(x+y*w));
  if(pixel&255)cel.data.writeUInt32BE(pixel,4*(i+j*W));
 }
 // Reject orphaned outline flecks. Larger detached features require new anchors.
 const data=cel.data,seen=new Set(),solid=i=>data[4*i+3]===255;
 for(let i=0;i<W*H;i++)if(solid(i)&&!seen.has(i)){
  const q=[i];seen.add(i);
  for(const v of q)for(const d of [1,-1,W,-W,W-1,W+1,1-W,-1-W]){
   if(solid(v+d)&&!seen.has(v+d)){seen.add(v+d);q.push(v+d)}
  }
  if(f!==0&&q.length<=3)for(const v of q)data.writeUInt32BE(0,v*4);
 }
 // Restore narrow pinholes inside the ink. Keep open space between legs.
 if(f&&f!==24){
  const visited=new Set();
  for(let i=0;i<W*H;i++)if(!solid(i)&&!visited.has(i)){
   let border=false;const q=[i];visited.add(i);
   for(const p of q){
    if(p<W||p>=W*(H-1)||p%W===0||p%W===W-1){border=true;continue}
    for(const d of [1,-1,W,-W])if(!solid(p+d)&&!visited.has(p+d)){
     visited.add(p+d);q.push(p+d);
    }
   }
   // Preserve the hollow between the sickles. The inner rim of the claw
   // needs one more row of ink as the forelimb extends.
   if(!border&&dead&&(key==='ant'||key==='mantis')){
    // A bent claw reveals its inner surface. Leave the antennae and larger
    // negative spaces clear, shade the folded joints from the upper rim.
    const body=key==='mantis'&&Math.min(...q.map(p=>Math.floor(p/W)))>36;
    if(body||key==='ant'){
     const rim=q.filter(p=>solid(p-W)||solid(p-1)||solid(p+1));
     for(const p of rim)data.writeUInt32BE(0x39262dff,4*p);
     if(body)for(const p of q)if(!solid(p))data.writeUInt32BE(0x604034ff,4*p);
    }
   }
   if(!border&&key==='mantis'&&q.length>32){
    for(const p of q.filter(p=>solid(p-W)||solid(p-1))){
     data.writeUInt32BE(0x39262dff,p*4);
    }
   }
   if(!border&&q.length<=(key==='marten'?14:6))for(const p of q){
    const n=[-W,1,-1,W].find(d=>solid(p+d));
    if(n)data.writeUInt32BE(data.readUInt32BE(4*(p+n)),4*p);
   }
  }
 }
 if(f&&f!==24){
  // Reconnect the planted toe to the baseline after raster rounding. The
  // toad's ballistic interval is deliberately airborne.
  if(walk&&key!=='toad'){
   const row=ground-1;
   if(!data.subarray(4*row*W,4*(row+1)*W).some((v,i)=>i%4===3&&v)){
    for(let p=row*W;p<(row+1)*W;p++)if(solid(p-W))data.writeUInt32BE(0x241f2bff,p*4);
   }
  }
  // Broken dark contour on the shadow side keeps the lower edge legible
  // against the sunlit road, leaving the upper-left highlights intact.
  for(let i=0;i<ground*W;i++)if(solid(i)&&(!solid(i+W)||!solid(i+1))){
   const c=data.readUInt32BE(i*4);
   if((c>>>24)>64||((c>>>16)&255)>64){
    data.writeUInt32BE((c>>>24)>((c>>>8)&255)?0x39262dff:0x241f2bff,4*i);
   }
  }
 }
 return cel;
}
const save=(p,img)=>fs.writeFileSync(p,PNG.sync.write(img));
for(const key of Object.keys(rigs)){
 const ref=PNG.sync.read(fs.readFileSync(art+'/ForestCast/fp_'+key+'.png'));
 const dir=work+'/'+key;fs.mkdirSync(dir,{recursive:true});
 const sheet=new PNG({width:W*8,height:H*4}),source=new PNG({width:W,height:H});
 PNG.bitblt(ref,source,0,0,ref.width,ref.height,64-Math.floor(ref.width/2),ground-ref.height);
 save(dir+'/ref.png',source);
 for(let f=0;f<32;f++){
  const cel=render(key,ref,f);
  if(f===0||f===24)assert(cel.data.equals(source.data),key+' setup differs');
  save(dir+'/f'+String(f).padStart(2,'0')+'.png',cel);
  PNG.bitblt(cel,sheet,0,0,W,H,(f%8)*W,Math.floor(f/8)*H);
 }
 save(work+'/foe_'+key+'.png',sheet);
 console.log(key,'32 frames, rest matches');
}
if(process.argv.includes('--unity')){
 for(const key of Object.keys(rigs))fs.copyFileSync(work+'/foe_'+key+'.png',art+'/ForestMotion/foe_'+key+'.png');
 for(const key of ['porter','guide','gatherer','courier','sol']){
  const p='output/direction/forest-party-rig-1228/'+key+'/poses.png';
  const img=PNG.sync.read(fs.readFileSync(p));assert(img.width===768&&img.height===616);
  fs.copyFileSync(p,art+'/ForestMotion/motion_'+key+'.png');
 }
}

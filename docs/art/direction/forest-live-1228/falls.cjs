// Each row follows one joint over eight samples. Screen angles are clockwise.
// The ground is solved from the lowest visible contact after joint placement.
const poses={
 marten:{
  roll:[0,3,1,-6,-9,-4,1,1],travel:[0,2,3,1,-2,-4,-5,-5],
  fold:[0,.05,.28,.7,1,.91,1,1],tail:[0,-7,-4,9,26,54,77,72],
 },
 mantis:{
  roll:[0,4,9,3,-10,-21,-17,-19],travel:[0,1,3,3,1,-2,-3,-3],
  fold:[0,0,.04,.22,.48,.84,1,1],claw:[0,7,14,19,33,53,68,63],
 },
 toad:{
  roll:[0,-4,6,13,4,-7,2,0],travel:[0,0,1,3,6,7,8,8],
  air:[0,0,6,9,5,0,0,0],fold:[0,.26,.08,.02,.28,1,.7,.88],
 },
 pangolin:{
  roll:[0,0,-2,-3,1,3,1,0],travel:[0,0,0,-1,-1,0,0,0],
  fold:[0,.14,.27,.42,.65,.94,.86,1],tail:[0,1,4,7,10,12,10,11],
 },
 rail:{
  roll:[0,7,-3,-17,-27,-22,-17,-18],travel:[0,2,0,-4,-7,-8,-8,-8],
  fold:[0,0,.12,.36,.71,.85,.97,1],wing:[0,-8,-21,-43,-38,-15,24,29],
 },
 ant:{
  roll:[0,12,42,92,155,207,187,198],travel:[0,1,4,6,8,10,9,9],
  fold:[0,.09,.16,.32,.53,.7,.91,1],kick:[0,1,0,-1,2,-3,2,0],
 }
};
function weight(t){const u=Math.max(0,Math.min(1,t));return u*u*(3-2*u)}
function pose(key,ref,cel,i){
 const cfg=poses[key],t=cfg.fold[i],{width:w,height:h}=ref;
 const W=cel.width,buf=cel.data,points=[];
 let lowest=-Infinity;
 function place(u,v,color){
  let x=u,y=v;
  function pivot(cx,cy,angle,amount=1){
   const a=angle*Math.PI/180,cs=Math.cos(a),sn=Math.sin(a);
   const dx=x-cx,dy=y-cy;
   x+=amount*((cs-1)*dx-sn*dy);y+=amount*(sn*dx+(cs-1)*dy);
  }
  if(key==='marten'){
   // Forepaws slide forward, rump follows. Tail falls after the chest.
   pivot(51,25,cfg.tail[i],(v<17||u>=48?weight((28-v)/6):0));
   const leg=weight((v-32)/16);
   x+=leg*t*(u<30?-5:3);y-=leg*t*9;
   pivot(22,33,-12*t,weight((24-u)/12));
  }else if(key==='mantis'){
   x+=(i===0?0:u<17?-2:1)*weight((12-v)/7);
   const sickle=weight((36-u)/10)*weight((v-14)/9)*weight((45-v)/8);
   pivot(22,28,-cfg.claw[i],sickle);
   pivot(27,26,-34*t,weight((25-v)/11)*weight((32-u)/12));
   pivot(38,34,27*t,weight((u-36)/19));
   const leg=weight((v-36)/15);
   x+=leg*t*(u<35?-4:1);y-=leg*t*12;
  }else if(key==='toad'){
   const haunch=weight((u-40)/15),foot=weight((v-24)/18);
   x+=foot*t*(haunch*7-4);y-=foot*t*9;
   pivot(24,20,-24*t,weight((32-u)/18));
   y+=t*3*weight((18-v)/13);
  }else if(key==='pangolin'){
   const leg=weight((v-31)/15);
   x+=(50-u)*t*.32*leg;y-=t*13*leg;
   pivot(72,29,cfg.tail[i],weight((u-70)/12));
   x-=weight((u-72)/22)*t*11;
   x+=weight((30-u)/21)*t*15;
   y+=weight((36-u)/21)*t*2;
  }else if(key==='rail'){
   const wing=weight((u-32)/16)*weight((46-v)/9);
   pivot(42,31,cfg.wing[i],wing);
   const foot=weight((v-40)/13);
   x+=foot*t*9;y-=foot*t*13;
   pivot(28,22,-14*t,weight((35-u)/22));
  }else{
   // The resin sac rolls over the body. Legs draw in, then kick once.
   x-=Number(i>0)*weight((10-v)/5)*weight((12-u)/5)*2;
   const legs=weight((v-21)/12);
   x+=(u<28?5:-6)*t*legs;
   y+=legs*(cfg.kick[i]-5*t);
   pivot(22,18,-25*t,weight((23-u)/13));
  }
  pivot(w/2,h*.56,cfg.roll[i]);
  const px=Math.round(x)+64-Math.floor(w/2)+cfg.travel[i],py=Math.round(y);
  points.push([px,py,color]);lowest=Math.max(lowest,py);
 }
 // Dense subpixel samples keep the joints stitched during large rotations.
 for(let y=0;y<h;y++)for(let x=0;x<w;x++){
  const c=ref.data.readUInt32BE(4*(x+y*w));if(!(c&255))continue;
  for(const dy of [-.33,0,.33])for(const dx of [-.33,0,.33])place(x+dx,y+dy,c);
 }
 for(const [x,y,c] of points){
  const row=73-(cfg.air?.[i]||0)+y-lowest;
  if(x<=0||x>=W-1||row<=0)throw Error([key,i,x,row]);
  buf.writeUInt32BE(c,4*(x+W*row));
 }
}
module.exports=pose;

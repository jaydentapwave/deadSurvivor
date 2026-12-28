// Coordinates are in the full 1672 by 941 background. Restrict every member's
// contact point, not just the party centre, to the near and far meadow edges.
function meadowFormation(points){
 const limits=[[.08,.45,.72],[.19,.405,.74],[.28,.395,.718],[.37,.35,.736],
  [.46,.33,.76],[.61,.335,.74],[.68,.37,.733],[.75,.396,.73],[.84,.415,.705],[.888,.437,.69]];
 const edge=(x,k)=>{
  const i=Math.max(1,limits.findIndex(row=>row[0]>=x)),a=limits[i-1],b=limits[i];
  return a[k]+(b[k]-a[k])*Math.min(1,Math.max(0,(x-a[0])/(b[0]-a[0])));
 };
 const shiftX=Math.min(.887-Math.max(...points.map(pt=>pt[0])),Math.max(0,.08-Math.min(...points.map(pt=>pt[0]))));
 const lo=Math.max(...points.map(([x,y])=>edge(x+shiftX,1)-y));
 const hi=Math.min(...points.map(([x,y])=>edge(x+shiftX,2)-y));
 const shiftY=Math.min(hi,Math.max(0,lo));
 return points.map(([x,y,d])=>[x+shiftX,y+shiftY,d]);
}

function millRenderer(images,makeCanvas) {
 const {terrace,sails,slime}=images;
 const tau=2*Math.PI,sin=Math.sin,cos=Math.cos;
 const decal=(w,h,fn)=>{
  const c=makeCanvas(w,h),p=c.getContext('2d');
  p.imageSmoothingQuality='high';fn(p);return c;
 };
 const rotor=decal(326,326,p=>p.drawImage(sails,0,0,326,326));
 const jelly=decal(68,59,p=>p.drawImage(slime,250,192,858,744,0,0,68,59));
 const silhouette=art=>decal(art.width,art.height,p=>{
  p.drawImage(art,0,0);p.globalCompositeOperation='source-in';p.fillStyle='#1d142c';p.fillRect(0,0,art.width,art.height);
 });
 const rotorShade=silhouette(rotor),jellyShade=silhouette(jelly);
 function glow(p,x,y,r,rgb,strength){
  const g=p.createRadialGradient(x,y,0,x,y,r);
  g.addColorStop(0,'rgba('+rgb+','+strength+')');g.addColorStop(1,'rgba('+rgb+',0)');
  p.fillStyle=g;p.fillRect(x-r,y-r,r*2,r*2);
 }
 const shade=decal(620,320,p=>{
  for(let j=0;j<9;j++)glow(p,150+40*j,154+sin(j*2)*47,110+30*cos(j*3),'32,28,60',.44);
 });
 function mill(p,t){
  // Orthographic projection of the rotor onto a slightly tilted axle.
  const a=-.73+t*tau/24;
  p.save();p.beginPath();p.moveTo(1296,68);p.lineTo(1448,66);p.lineTo(1471,218);p.lineTo(1276,224);p.closePath();p.clip();
  p.translate(1382,134);p.scale(.80,.64);p.rotate(a);p.globalAlpha=.44;
  p.drawImage(rotorShade,-163,-163);p.restore();
  p.save();p.translate(1366,117);p.transform(.80,.018,-.022,.656,0,0);p.rotate(a);p.drawImage(rotor,-163,-163);p.restore();
 }
 function air(p,t){
  p.save();p.globalCompositeOperation='screen';
  // Broken stone ring, shaft glints, a spray of water at the drop.
  const pulse=.6+.4*sin(t*tau/4);
  glow(p,309,212,65,'252,54,22',.12+.16*pulse);
  glow(p,243,293,44,'254,65,21',.15+.17*pulse);
  for(let j=0;j<22;j++){
   const u=(j*.381966+t/4)%1;
   const x=233+64*sin(j*7)+54*u,y=317-172*u+16*cos(j);
   p.globalAlpha=sin(u*Math.PI)*.86;p.fillStyle=j%2?'#ff6832':'#ffc269';p.fillRect(x,y,2,3);
  }
  for(let j=0;j<35;j++){
   const u=(j*.618+t*1.5)%1;
   const x=160+(j*31%61)-6*u,y=762+123*u*u;
   p.globalAlpha=.42*sin(u*Math.PI);p.fillStyle='#beeaff';p.fillRect(x,y,1.6,2+u*15);
  }
  p.globalCompositeOperation='source-over';
  for(let j=0;j<10;j++){
   const u=(j*.73+t/8)%1;
   p.save();
   p.globalAlpha=.84*sin(Math.PI*u);
   p.translate(34+j*40+350*u+sin(j*5+u*tau)*35,94+18*sin(j)+405*u+32*cos(u*12+j));
   p.rotate(u*8+sin(j+u*21));p.scale(1,.2+.8*Math.abs(sin(j+u*17)));
   p.fillStyle=j%2?'#f4bf45':'#ac8136';p.fillRect(-5,-2,10,4);p.fillRect(-3,-3,6,6);
   p.fillStyle='#ffe6a0';p.fillRect(-5,-2,6,1.6);p.restore();
  }
  p.globalCompositeOperation='screen';
  for(let j=0;j<58;j++){
   const u=(j*.618+t/12)%1;
   const x=(j*239+u*211)%1700,y=132+(j*89)%620-90*u+9*sin(t*tau/6+j);
   p.globalAlpha=sin(u*Math.PI)**2*(.47+.28*sin(j+t*tau/3));
   glow(p,x,y,9,'255,207,71',.6);p.fillStyle='#fff3a4';p.fillRect(x,y,j%3+1,2);
  }
  p.restore();
 }
 const slimeFeet=[[.205,.482],[.255,.668],[.683,.443],[.825,.563],[.699,.695],[.487,.354]];
 function actors(team,positions,wave){
  const units=team.map(({art,mirror,foot},j)=>{
   const [x,y,d]=positions[j],w=Math.round(d),cx=mirror?252:348;
   const sprite=decal(w,w,c=>{
    c.drawImage(art,0,0,w,w);
    c.globalCompositeOperation='source-atop';
    const g=c.createLinearGradient(.24*w,.1*w,.63*w,.91*w);
    g.addColorStop(0,'#ffdc8580');g.addColorStop(.32,'#ffe3a50b');g.addColorStop(.65,'#341b500a');g.addColorStop(1,'#34204c58');
    c.fillStyle=g;c.fillRect(0,0,w,w);
   });
   return {x:x*1672,y:y*941,sprite,mask:silhouette(sprite),ox:-cx*w/600,oy:-foot*w/600,r:w*.255};
  });
  if(wave)slimeFeet.forEach(([x,y],j)=>units.push({x:x*1672,y:y*941,sprite:jelly,mask:jellyShade,ox:-34,oy:-58,r:32,j}));
  return units.sort((a,b)=>a.y-b.y);
 }
 function frame(p,t,units){
  p.drawImage(terrace,0,0,1672,941);
  mill(p,t);
  for(const {x,y,r,mask,ox,oy} of units){
   p.save();p.translate(x,y);p.globalAlpha=.32;
   p.transform(1,0,-.55,-.235,0,0);p.drawImage(mask,ox,oy);p.restore();
   p.save();p.translate(x,y+2);p.scale(1,.28);glow(p,0,0,r*1.46,'15,11,34',.8);p.restore();
  }
  for(const {x,y,sprite,ox,oy,j} of units){
   p.save();p.translate(x,y);
   if(j!==undefined&&x>836)p.scale(-1,1);
   p.drawImage(sprite,ox,oy);p.restore();
  }
  // The same shadow passes over the ground and the sprites.
  p.save();p.globalAlpha=.39;
  for(let j=0;j<3;j++){
   const x=((t/24+j/3)%1)*3000-860;
   p.drawImage(shade,x,125+260*sin(j*3.8)+76*cos(t*tau/12),850,495);
  }
  p.restore();air(p,t);
 }
 return {frame,actors};
}

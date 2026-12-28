// Cinematic framing study, separate from the stage collision and wave data.
// All coordinates are in a 1920 x 1080 camera aperture.
function woodlandStage(art,make,heroes,environment=null){
 const W=1920,H=1080,PI=Math.PI,TAU=PI*2,{sin,cos}=Math;
 function layer(w,h,paint){
  const c=make(w,h),p=c.getContext('2d');
  p.imageSmoothingQuality='high';paint(p);return c;
 }
 function ramp(g,colors){
  colors.forEach(([at,c])=>g.addColorStop(at,c));return g;
 }
 function fill(p,style){p.fillStyle=style;p.fillRect(0,0,W,H)}
 function soft(p,x,y,rx,ry,color,amount){
  p.save();p.translate(x,y);p.scale(rx,ry);p.globalAlpha*=amount;
  p.fillStyle=ramp(p.createRadialGradient(0,0,0,0,0,1),[[0,color],[.49,color+'78'],[1,color+'00']]);
  p.fillRect(-1,-1,2,2);p.restore();
 }
 const scene=environment?.({art,layer,fill,ramp,soft,shaft,W,H});
 const ground=scene?null:layer(W,H,p=>{
  p.filter='saturate(0.82) brightness(0.88)';
  p.drawImage(art.clearing,0,0,W,H);p.filter='none';
  fill(p,ramp(p.createLinearGradient(0,0,0,H),[[0,'#29365238'],[.45,'#283a5524'],[.6,'#1c342e44'],[.82,'#27301d4f'],[1,'#0c131ed1']]));
 });
 // The far cottages lose edge detail, the hero plane retains its square texels.
 const canopy=scene?null:layer(W,H,p=>{
  p.filter='blur(3.9px)';p.drawImage(ground,-3,-2,W+6,H+4);p.filter='none';
  p.globalCompositeOperation='destination-in';
  fill(p,ramp(p.createLinearGradient(0,0,0,H),[[0,'#fff'],[.26,'#ffffffcd'],[.43,'#ffffff8a'],[.56,'#ffffff00'],[.8,'#ffffff00'],[1,'#fff']]));
 });
 const backdrop=scene?null:layer(W,H,p=>{
  p.drawImage(ground,0,0);p.drawImage(canopy,0,0);
  soft(p,846,250,1150,650,'#a8bcd4',.305);
  soft(p,1050,432,690,438,'#d6e4ed',.28);
  soft(p,505,420,510,210,'#aec8dc',.14);
  soft(p,912,753,840,246,'#ffe1a8',.07);
  soft(p,284,638,784,132,'#4e6845',.19);
  soft(p,1184,922,940,110,'#4a5922',.18);
 });
 const shade=layer(W,H,p=>{
  p.save();p.translate(975,552);p.scale(1,.65);
  const g=ramp(p.createRadialGradient(0,0,30,0,0,1150),[[0,'#0d141d00'],[.43,'#0d141d00'],[.72,'#0a131e4f'],[.91,'#070f1b9e'],[1,'#090d19cc']]);
  p.fillStyle=g;p.fillRect(-1050,-1000,2100,2000);p.restore();
  fill(p,ramp(p.createLinearGradient(0,0,0,H),[[0,'#0716264a'],[.23,'#07152400'],[.75,'#07152400'],[1,'#120d185c']]));
 });
 function shaft(p,x,dx,w,yend,amplitude){
  p.save();p.transform(1,0,dx/yend,1,x,0);p.globalAlpha=amplitude;
  const g=p.createLinearGradient(-w,0,w,0);
  ramp(g,[[0,'#fff6dd00'],[.35,'#fff6dda0'],[.51,'#fff9f3'],[.77,'#eff5ff66'],[1,'#eff5ff00']]);
  p.fillStyle=g;p.fillRect(-w,0,w*2,yend);p.restore();
 }
 const rays=scene?null:layer(W,H,p=>{
  shaft(p,540,662,126,805,.29);shaft(p,630,665,80,805,.22);
  shaft(p,478,656,33,805,.11);shaft(p,221,480,64,737,.15);
  shaft(p,806,497,235,796,.11);
  p.globalCompositeOperation='destination-in';
  fill(p,ramp(p.createLinearGradient(0,0,0,805),[[0,'#ffffff66'],[.5,'#fff'],[.73,'#ffffffde'],[1,'#ffffff00']]));
 });
 const fog=scene?null:layer(760,180,p=>{
  for(let i=0;i<28;i++)soft(p,117+20*i,90+sin(i*3)*28,96+34*cos(i),52+21*cos(i*4),'#dbedf6',.22);
 });
 function sprite(src,w,h,isFoe=false){
  const body=layer(w,h,p=>{
   p.drawImage(src,0,0,w,h);p.globalCompositeOperation='source-atop';
   if(scene){
    const from=scene.light===1?0:w;
    fill(p,ramp(p.createLinearGradient(from,0,w*.5,h),[[0,scene.hue+'64'],[.53,scene.hue+'13'],[1,'#12183541']]));
   } else fill(p,ramp(p.createLinearGradient(0,0,w*.35,h),[[0,'#fff3c358'],[.38,'#ffefc50a'],[.77,'#28325419'],[1,'#0e1a3652']]));
  });
  const shadow=layer(w,h,p=>{
   p.drawImage(body,0,0);p.globalCompositeOperation='source-in';fill(p,'#101626');
  });
  return {body,shadow,isFoe};
 }
 const guardian=sprite(art.guardian,609,305,true);
 const lineup=heroes.map(({image,foot},j)=>{
  const w=[128,137,128,137][j];
  return {...sprite(image,w,w),ox:Math.round(-348*w/600),oy:Math.round(-foot*w/600),r:w*.29};
 });
 function units(count){
  const list=[];
  const locations=count===2?[[1,581,767],[3,898,774]]:[[0,376,730],[1,506,808],[2,670,728],[3,844,801]];
  if(count)for(const [j,x,y] of locations)list.push({...lineup[j],x,y});
  if(count)list.push({...guardian,x:1394,y:838,r:251,ox:-304,oy:-302});
  return list.sort((a,b)=>a.y-b.y);
 }
 function contact(p,actors){
  for(const a of actors){
   p.save();p.translate(a.x,a.y);
   p.globalAlpha=a.isFoe ? .50 : .72;
   p.transform(1,0,(scene?.light??1)*(a.isFoe?-.38:-.69),.199,0,0);p.drawImage(a.shadow,a.ox,a.oy);
   p.restore();
   soft(p,a.x,a.y-1,a.r*1.4,a.r*.23,'#081427',.83);
   if(a.isFoe)for(const [x,y] of [[-238,-6],[-44,-1],[80,-8],[220,-7]])soft(p,a.x+x,a.y+y,52,10,'#100d20',.94);
  }
 }
 function vapor(p,t){
  const u=t*TAU/12;
  p.save();p.globalCompositeOperation='screen';
  p.globalAlpha=.88+.12*sin(u);p.drawImage(rays,13*sin(u),0);
  p.globalAlpha=.18;p.drawImage(fog,45+100*sin(u),344+13*cos(u),1230,226);
  p.globalAlpha=.135;p.drawImage(fog,595+135*sin(u+.8),445+10*cos(u),1060,176);
  p.globalAlpha=1;
  soft(p,1125+42*sin(u),573,315,237,'#fafbff',.16+.035*cos(u*2));
  for(const [x,y] of [[392,397],[1174,348],[1259,241],[1143,381],[638,373]]){
   soft(p,x,y,47,45,'#ffbe63',.25+.054*sin(x+u*6)+.023*sin(u*19));
  }
  p.restore();
 }
 function particles(p,t,combat){
  p.save();p.globalCompositeOperation='screen';
  if(scene)scene.motes(p,t);
  else for(let i=0;i<89;i++){
   const a=(t/12+i*.618034)%1,z=sin(i*7.123),x=85+(i*133.2)%1680+128*a+18*sin(i+TAU*a),y=80+(i*231.7)%840-82*a+18*sin(2*TAU*a+i);
   const r=i%14===0?6:1.3+z*.75;
   p.globalAlpha=sin(PI*a)**2*(.53+.34*sin(i+TAU*a*4));
   soft(p,x,y,r*3.2,r*3.2,'#fff3c4',r>3 ? .51 : .34);
   if(r<=3){p.fillStyle='#fff5d3';p.fillRect(x,y,2*r,2*r)}
  }
  if(combat){
   p.globalAlpha=1;soft(p,1235,727,20,13,'#ff631d',.37+.12*cos(t*TAU/3));
   for(let j=0;j<19;j++){
    const a=(t/3+j*.019)%1;
    const x=1194-110*a+12*sin(j+7*a),y=771-33*a-42*a*a+15*sin(j*13+a*5);
    soft(p,x,y,6+48*a,4+32*a,'#edf7fa',.094*sin(PI*a)**1.8);
   }
  }
  p.restore();
 }
 return (p,t,count,cinema=true)=>{
  if(scene)scene.paint(p,t,cinema);
  else {
   p.drawImage(cinema?backdrop:art.clearing,0,0,W,H);
   if(cinema)vapor(p,t);
  }
  const actors=units(count);contact(p,actors);
  for(const a of actors)p.drawImage(a.body,a.x+a.ox,a.y+a.oy);
  if(cinema){particles(p,t,count);p.drawImage(shade,0,0)}
 };
}

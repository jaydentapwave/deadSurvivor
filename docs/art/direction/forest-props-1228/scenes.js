// FP1 camera, 1920 × 1080. All loops derive from a single 16 s clock.
const tau = Math.PI*2, {sin,cos,PI,floor,round,sqrt,abs}=Math;
// Shorter Unity sheets need a whole number of secondary cycles per sheet.
let loopSeconds=16;
const cycles=n=>Math.max(1,round(n*loopSeconds/16))*16/loopSeconds;
const fract = n=>n-floor(n), noise = i=>fract(43758.5453*sin(i*36.786+5.41));
const clamp = a=>Math.max(0,Math.min(1,a));
const smooth = a=>clamp(a)**2*(3-2*clamp(a));
function surface(w=1920,h=1080){
  const c=document.createElement("canvas");
  c.width=w;c.height=h;return c.getContext("2d");
}
function path(g,p){
  g.beginPath();g.moveTo(...p[0]);for(let i=1;i<p.length;i++)g.lineTo(...p[i]);
}
function poly(g,c,...p){path(g,p);g.closePath();g.fillStyle=c;g.fill()}
function line(g,c,w,...p){path(g,p);g.strokeStyle=c;g.lineWidth=w;g.stroke()}
function oval(g,x,y,a,b){g.beginPath();g.ellipse(x,y,a,b,0,0,tau)}
function disc(g,c,x,y,a,b=a){oval(g,x,y,a,b);g.fillStyle=c;g.fill()}
function ring(g,c,w,x,y,a,b=a){oval(g,x,y,a,b);g.strokeStyle=c;g.lineWidth=w;g.stroke()}
function dot(g,c,x,y,w=2,h=w){
  g.fillStyle=c;g.fillRect(round(x),round(y),w,h);
}
function wash(g,x,y,w,h,c){
  g.save();g.translate(x,y);g.scale(w,h);
  const l=g.createRadialGradient(0,0,0,0,0,1);
  l.addColorStop(0,c);l.addColorStop(1,c.slice(0,7)+'00');
  g.fillStyle=l;g.fillRect(-1,-1,2,2);g.restore();
}
function glint(g,x,y,size,c){
  if(size<.7)return;
  wash(g,x,y,2.3*size,2.3*size,c+'60');
  poly(g,c,[x-size,y],[x-1,y-1],[x,y-size*1.35],[x+1,y-1],[x+size,y],[x+1,y+1],[x,y+size*1.35],[x-1,y+1]);
}
function light(g,x,y,q,s=1){
  if(loopSeconds<16)return; // Unity handles the lights above the prop layer.
  g.save();g.globalCompositeOperation="screen";g.globalAlpha=.63+.15*sin(q*19+x)+.104*sin(q*32+y)+.07*cos(43*q+x-y);
  wash(g,x,y,108*s,118*s,'#f7711c64');wash(g,x,y,32*s,36*s,'#ffb045df');g.restore();
}
function cut(g,img,points){
  g.save();path(g,points);g.clip();g.drawImage(img,0,0);g.restore();
}
// Preserve the actual trestle, but let the rims and paddles turn behind it.
function millBase(g,img){
  g.save();g.translate(504,400);
  disc(g,"#38383b",6,-3,99,92);
  g.save();oval(g,6,-3,99,92);g.clip();
  for(let i=0;i<19;i++){
    const y=i*11-98;
    dot(g,['#46403d','#423e3d','#413e3b','#3e3b3b'][i%4],-96,y,207,10);
    for(let j=0;j<12;j++)dot(g,'#24223024',noise(i+j*8)*200-100,y+noise(i*5+j)*10,7+noise(j)*32,1);
  }
  dot(g,"#30343a",-95,28,200,64);
  for(let i=0;i<105;i++)dot(g,"#55727e55",noise(i)*54-90,noise(i*33)*143-48,1+noise(33*i)*5,8);
  g.restore();g.restore();
  // The banner hangs from the original beam, clear of the shop wall.
  g.drawImage(img,951,311,33,103,987,311,46,103);
  cut(g,img,[[375,318],[450,337],[451,362],[380,356]]);
}
function banner(g,q){
  const phase=4*q+.4*sin(q*cycles(3));
  const point=(u,v)=>{
    const bend=sin(phase-v*4+u*.7)*12+4*cos(phase*2-v*6);
    const dx=v*v*(bend-5);
    return [988+u*43+dx-v*u*2,312+v*99-v*dx*dx/198+v*u*3*cos(phase-v*3)];
  };
  const strip=(u,a,v,b,c)=>{
    const edge=(x,j)=>point(x,a+(b-a)*j/12);
    const l=Array.from({length:13},(_,j)=>edge(u,j));
    const r=Array.from({length:13},(_,j)=>edge(v,12-j));
    poly(g,c,...l,...r);
  };
  strip(0,0,1,.79,'#693839');strip(.1,.77,.9,.91,'#653638');strip(.19,.90,.81,1,'#5b3134');
  strip(0,.1,1,.21,'#937047');strip(0,.665,1,.78,'#99794f');
  strip(0,0,.07,.76,'#c18d6040');strip(.89,0,1,.76,'#3f262e44');
  for(let i=0;i<6;i++){
    const v=i/8;
    strip(0,v,1,v+.126,'rgba(255,214,147,'+(.06+.054*sin(phase-v*6))+')');
  }
  const diamond=(r,c)=>poly(g,c,point(.5,.43-r),point(.5+1.9*r,.43),point(.5,.43+r),point(.5-1.9*r,.43));
  diamond(.154,'#b48950');diamond(.112,'#74413c');diamond(.056,'#bc985f');
  wash(g,1009,359,99,136,"#8995a058");
}
function mill(g,img,q){
  banner(g,q);
  g.save();g.translate(504,400);
  // Tail water passes through the wheel, reflecting the windows.
  for(let i=0;i<120;i++){
    const f=fract(q/tau*cycles(8+i%7)+noise(i)),x=-81+noise(i+45)*38;
    dot(g,i%6?'#6e94a664':'#acc8cd74',x,-44+f*131,i%3+1,4+i%13);
  }
  for(let i=0;i<38;i++){
    const f=fract(q/tau*cycles(3+i%4)+noise(i)),x=-57+f*112+sin(i)*30;
    dot(g,i%7?'#7aa4ac69':'#c2d5ce94',x,83+noise(55+i)*12,4+noise(i)*14,1.6);
  }
  const pt=(r,a,d=0)=>[cos(a)*r*.966+d,sin(a)*r-d*.21];
  for(const d of [12,0]){
    for(let i=0;i<8;i++){
      const a=i*tau/8-q;
      line(g,'#30282b',9,pt(7,a,d),pt(88,a,d));
      line(g,d?'#49372e':'#724b37',5,pt(7,a,d),pt(88,a,d));
      line(g,'#b0794d77',1.5,pt(11,a-.15,d),pt(85,a-.022,d));
    }
    for(const [width,r,c] of [[16,85,"#33282a"],[12,85,"#654431"],[2,90,"#986345"],[1.4,81,"#a16e47"]])
      ring(g,c,width,d,-d*.21,r*.966,r);
    const blades=loopSeconds<16?32:30;
    for(let i=0;i<blades;i++){
      const a=i*tau/blades-q;
      if(d){
        poly(g,sin(a)<0?'#775039':'#4c3831',pt(88,a),pt(98,a),pt(98,a,d),pt(88,a,d));
        line(g,"#9c704b",1.5,pt(98,a),pt(98,a,d));
      }else{
        line(g,"#312528",1.5,pt(80,a-.08),pt(92,a-.08));
        const [x,y]=pt(85,a);
        dot(g,"#3e3031",x-2,y-2,4);dot(g,"#b78b56",x-1.5,y-1.5);
      }
    }
  }
  disc(g,"#3c2e2a",0,0,23);ring(g,"#926344",3,0,0,20);
  g.restore();
  cut(g,img,[[456,493],[493,419],[490,401],[490,391],[518,391],[522,416],[566,495],[557,498],[517,434],[518,499],[499,499],[499,436],[465,496]]);
  wash(g,578,312,226,212,"#cec6b676");
  wash(g,490,452,153,112,"#22263558");
  for(let i=0;i<44;i++){
    const f=fract(q/tau*24+noise(i)),x=451+noise(i+81)*23-f*(8+noise(i)*37);
    dot(g,i%3?'#9fbdc994':'#d5e7eac4',x,483+7*noise(i)-f*(1-f)*(35+noise(2*i)*57),2,3);
  }
  light(g,1202,354,q);light(g,1101,482,q);
}

// Keep the stone arch in front of both falls. The pool flows to the right.
function stream(g,img,q){
  for(const [x,w,top,bottom] of [[1089,126,372,497],[945,34,405,498]]){
    g.save();
    path(g,x>1000?[[1089,383],[1110,383],[1110,391],[1130,391],[1130,383],[1165,388],[1215,408],[1201,499],[1089,499]]:
      [[944,474],[979,430],[960,499],[944,499]]);
    g.clip();
    for(let i=0;i<w*1.8;i++){
      const r=noise(i+85),f=fract(q/tau*cycles(14+i%7)+noise(i));
      const xx=x+r*w+(1-r*2)*f*5;
      const y=top-29+(bottom-top+29)*(.48*f+.52*f*f);
      dot(g,['#8abccf60','#5889a699','#c0e0ed65','#32597570'][i%4],xx,y,1+i%3,5+f*18);
    }
    g.restore();
    for(let i=0;i<w*.62;i++){
      const f=fract(q/tau*cycles(12+i%12)+noise(i)),xx=x+w*noise(i+54);
      const y=bottom+noise(i)*7;
      disc(g,'#bedde072',xx+sin(q*cycles(7)+i)*6,y+cos(i+q*cycles(11))*2,4+2*sin(q*cycles(15)+i),2.8);
      dot(g,"#d2eaf385",xx+sin(i)*f*16,y-(1-f)*f*(23+noise(i)*74),2,2);
    }
  }
  g.save();path(g,[[932,509],[1299,504],[1306,533],[1231,540],[1221,583],[1167,604],[941,598]]);g.clip();
  for(let i=0;i<160;i++){
    const f=fract(q/tau*cycles(2+i%3)+noise(i)),x=904+f*410;
    const y=500+noise(450+i)*104+sin(cycles(5)*q+i)*3;
    g.globalAlpha=sin(f*PI)**2*(.33+.23*sin(cycles(18)*q+i));
    dot(g,abs(x-1200)<14+i%11?'#ffe099':i%2?'#193c52':'#93cad4',x,y,7+16*noise(120+i),1+i%2);
  }
  for(let i=0;i<6;i++){
    let f=fract(q*cycles(3)/tau+i/6);
    g.globalAlpha=.5*(1-f);ring(g,'#c8e5eb',1.4,985+i*50,518+noise(i)*72,2+f*33,1+f*7);
  }
  g.restore();
  // Two staggered rows of reeds, flexing from the bank.
  g.save();
  path(g,[[874,485],[1388,485],[1388,583],[1333,597],[1320,597],[1289,596],[1247,581],[1228,590],[1210,607],[952,609],[933,591],[906,600],[874,596]]);
  g.clip();g.globalAlpha=.84;
  for(const [x,y,len] of [[919,613,67],[1231,601,58],[1287,611,75],[1325,611,88]]){
    for(let i=0;i<7;i++){
      const h=len*(.48+.56*noise(x+i)),u=x+i*4;
      const wind=sin(4*q-u*.02)+.4*sin(cycles(9)*q-.035*u+noise(i));
      const tip=u+(i-2)*3+h*.1*wind;
      const mid=(tip+u)/2-wind*2;
      poly(g,i%2?'#565627':'#727c33',[u-2,y],[mid-2,y-h*.65],[tip,y-h],[mid+1,y-h*.65],[u+2,y]);
      if(i===3)line(g,'#6a4227',5,[tip,y-h],[tip+(tip-mid)*.68,y-h-17]);
      line(g,'#d2bb585e',1.4,[u-1,y],[mid-2,y-h*.65],[tip,y-h]);
    }
  }
  g.restore();
  for(const x of [1305,1342]){
    const w=16+sin(cycles(7)*q+x)*6;
    ring(g,"#acd0c870",1,x,595,w,2);
  }
  light(g,1201,355,q);light(g,813,268,q,.68);light(g,1426,269,q,.68);
}
// The inner face of the shrine is recessed. The brass orbit crosses the crystal
// twice, so render its back arc, the solid, then its front arc.
function shrineBase(g){
  g.save();g.translate(1197,320);
  disc(g,"#233639",0,0,52,91);
  for(let i=0;i<260;i++){
    const a=i*1.508,r=sqrt(noise(i+7));
    const x=48*r*cos(a),y=90*r*sin(a);
    dot(g,i%2?'#6e897e1f':'#12212d33',x,y,noise(i)*8+1,1+i%4);
  }
  wash(g,0,0,83,107,"#18504b6a");
  ring(g,"#b9a577",1.8,0,0,77,76);
  g.restore();
}
function gem(g,q){
  // Project a tapered, slightly twisted hexagonal cut with a high left key.
  const phase=q+PI/9;
  const tier=(r,y,a)=>[r*cos(a),y+sin(a)*r*.16];
  const crown=[0,-89],base=[0,84];
  const tint=(rgb,k)=>'rgb('+rgb.map(n=>round(n*k)).join(',')+')';
  for(let j=0;j<6;j++){
    const a=phase+j*PI/3,b=a+PI/3,mid=a+PI/6;
    if(sin(mid)<=0)continue;
    const l=tier(40,5,a),r=tier(40,5,b),u=tier(25,-44,a),v=tier(25,-44,b);
    const t=.48+.49*Math.max(0,cos(mid-2.37))**3+.19*Math.max(0,cos(mid-.65))**7;
    poly(g,tint([168,243,233],.55+t*.52),crown,u,v);
    poly(g,tint([92,202,190],t),l,u,v,r);
    poly(g,tint([46,154,151],t*1.05),base,l,r);
    poly(g,"#d2fff730",u,v,l);
    poly(g,'#04253133',l,r,[0,32]);
    line(g,"#d5fff868",1,crown,u,l,base);
    line(g,"#dafff566",1,u,v);
    glint(g,...u,11*Math.max(0,cos(mid-2.31))**28,'#e0fff9');
  }
}
function shrine(g,img,q){
  const pulse=.5+.5*cos(cycles(3)*q);
  wash(g,1197,426,114,35,"#3deabc44");
  wash(g,1197,318,166,180,'#40dcbc42');
  g.save();g.translate(1197,320);
  const orbit=a=>[80*cos(a),37*sin(a)+cos(a)*25*sin(2*q)];
  for(const side of [1,0]){
    const arc=Array.from({length:37},(_,i)=>orbit(PI*(side+i/36)));
    line(g,"#f5d784a6",1.4,...arc);
    for(let i=0;i<8;i++){
      const a=q*2+i*PI/4;if((sin(a)<0)!==Boolean(side))continue;
      const [x,y]=orbit(a);disc(g,"#ffe694",x,y,2.6);
      if(i%4===0)glint(g,x,y,7,"#fff4bf");
    }
    if(side){g.save();g.translate(0,2+8*sin(4*q));gem(g,q);g.restore()}
  }
  for(let i=0;i<43;i++){
    const f=fract(q/tau*cycles(2+i%3)+noise(i));
    const x=sin(i+2*q)*(48+noise(i+301)*43);
    g.globalAlpha=sin(f*PI)**2;
    dot(g,i%5?'#98fae5':'#fff6b1',x,88-188*f,i%3+2,3);
  }
  g.restore();
  for(const [x,y] of [[431,326],[601,217],[704,433],[991,380],[1070,320],[1325,320],[1467,297],[1562,411]]){
    const k=Math.max(0,cos(q*cycles(3)-abs(x-1197)*.007))**4;
    wash(g,x,y,10+k*38,10+k*38,"#7effeab0");
    glint(g,x,y,k*9,"#cbffed");
  }
  wash(g,1197,508,119,26+16*pulse,"#43e8c22b");
  light(g,1059,500,q,.7);light(g,1363,500,q,.7);
}

// Measured top hems and tips. The cord is anchored between the posts.
const hems=[
  [43,84,75,84,64,117],[148,129,178,134,168,164],[263,151,298,153,287,185],
  [323,154,361,154,347,187],[382,152,412,149,403,182],[435,145,467,139,455,173],
  [485,130,515,125,505,158],[540,106,580,101,565,136],[602,77,638,72,625,108],
  [711,41,742,48,731,79],[756,70,784,72,777,103],[798,87,828,96,819,122],
  [890,117,919,122,910,153],[939,127,969,130,958,162],[991,133,1017,134,1009,166],
  [1032,135,1059,135,1051,166],[1073,134,1104,132,1094,166],[1118,129,1147,124,1137,159],
  [1164,118,1192,113,1183,151],[1210,106,1239,102,1230,137]
].map(([a,b,c,d,x,y])=>[a+380,b+205,c+380,d+205,x+380,y+205]);
const cloth=[];
function campBase(g,img){
  // Extend neighbouring background colours behind each pennant.
  for(const [a,b,c,d,x,y] of hems){
    const color=g.getImageData(round((a+c)*.5),round((b+d)*.5+10),1,1).data;
    cloth.push([color[0],color[1],color[2]]);
    for(let j=Math.min(b,d)+1;j<=y+1;j++){
      const l=floor(a+(x-a)*clamp((j-b)/(y-b)))-1;
      const r=round(c+(x-c)*clamp((j-d)/(y-d)))+1;
      const w=r-l+1;
      g.drawImage(img,l-3,j,2,1,l,j,w,1);
      for(let k=0;k<w;k++){
        g.globalAlpha=(k+1)/w;
        g.drawImage(img,r+2,j,1,1,l+k,j,1,1);
      }
      g.globalAlpha=1;
    }
    line(g,'#38282970',1.8,[a,b],[c,d]);
  }
  poly(g,'#8f522d',[714,496],[729,499],[757,499],[776,492],[779,520],[786,530],[729,538],[715,529]);
}
function pennants(g,img,q){
  hems.forEach(([a,b,c,d,x,y],i)=>{
    const phase=4*q-a/92, breeze=.55+.44*sin(cycles(3)*q-a/181);
    const h=y-(b+d)*.5;
    function vertex(v,u){
      const shift=v**1.45*(5+12*breeze*sin(phase-1.5*v)+3*sin(phase*2-3*v));
      const X=(a+(c-a)*u)*(1-v)+x*v+shift;
      const Y=(b+(d-b)*u)*(1-v)+y*v-shift*shift/(2*h)+sin(v*PI)*(u-.5)*sin(phase)*3;
      return [X,Y];
    }
    const fabric=g.createLinearGradient(a,b,x,y);
    for(let n=0;n<=4;n++){
      const v=n/4,shade=.96+.086*cos(phase-v*4)+.035*v;
      fabric.addColorStop(v,'rgb('+cloth[i].map(k=>round(k*shade)).join(',')+')');
    }
    const edge=u=>Array.from({length:10},(_,j)=>vertex(j/9,u));
    const left=edge(0),right=edge(1).reverse();
    poly(g,fabric,...left,...right);
    poly(g,"#32191b18",...edge(.53),...right);
    line(g,"#ffd88852",1,...left);
    line(g,'#53382966',1.5,[a,b],[c,d]);
  });
}
function fire(g,q){
  // Updraft, lateral currents and a hotter core, sampled on a two-pixel grid.
  const palette=['#ca531e','#ef7720','#ff9a1f','#ffbb26','#ffcd33','#ffe66b','#ffef92','#fffabc'];
  for(let j=0;j<30;j++){
    const y=j*2,h=y/59;
    const sway=h*(sin(cycles(21)*q-6*h)*7+sin(12*q-2*h)*3);
    for(let i=-18;i<19;i++){
      const x=i*2-sway;
      const waves=sin(x*.34+12*q-6*h)+sin(x*.53-cycles(19)*q+7*h)*.54+sin(x*.77+cycles(31)*q-14*h)*.39;
      const e=1.04-h*1.26-(x/38)**2+(.12+.08*h)*waves+.08*cos(q*cycles(21)+h*8);
      if(e<=0)continue;
      dot(g,palette[Math.min(7,floor(e*8.3))],746+i*2,534-y,2,2);
    }
  }
}
function camp(g,img,q){
  pennants(g,img,q);
  const heat=.65+.19*sin(cycles(29)*q)+.11*sin(48*q)+.05*cos(cycles(73)*q);
  g.save();g.globalAlpha=heat;
  wash(g,747,518,211,148,'#ff892157');wash(g,744,584,156,33,'#fc932952');
  g.restore();
  fire(g,q);
  // Reinstate the lip and bottom of the kettle in front of the flames.
  cut(g,img,[[713,454],[778,454],[772,493],[759,500],[732,500],[720,494]]);
  wash(g,747,518,70,56,"#ffb427a1");
  wash(g,748,490,43,24,"#ff751c61");
  for(let i=0;i<40;i++){
    const f=fract(q/tau*cycles(7+i%8)+noise(i));
    const x=748+sin(i*12.3)*(24+f*43)+f*(13+sin(cycles(3)*q)*16);
    const y=518-f*(88+noise(i+62)*98);
    g.save();g.globalAlpha=1-f;
    dot(g,i%2?"#ffae38":"#fff0a3",x,y,3,3+floor(noise(i)*4));
    wash(g,x,y,8,9,"#ff912f99");g.restore();
  }
  for(let i=0;i<19;i++){
    const f=fract(q/tau*4+noise(i)),x=745+13*sin(i*13)+f*(32+24*sin(4*q-f*5));
    g.save();g.globalAlpha=sin(PI*f);
    wash(g,x,449-121*f,13+34*f,24+22*f,'#fdf6df36');g.restore();
  }
  light(g,1102,480,q);light(g,1307,311,q,.6);
}

function mineBase(g,img){
  // Clear both ropes, then relax the rock colour inward from the edges.
  for(let y=108;y<310;y++){
    const l=round(854-(y-107)*.09),r=round(927+(y-107)*.09);
    if(y>130)g.drawImage(img,l-11,y,6,1,l-5,y,10,1);
    g.drawImage(img,r-13,y,7,1,r-6,y,12,1);
  }
  const w=132,h=80,box=g.getImageData(824,303,w,h),p=box.data;
  const tmp=Float32Array.from(p);
  for(let y=1;y<h-1;y++)for(let x=1;x<w-1;x++){
    const k=(y*w+x)*4;
    for(let i=k;i<k+3;i++)tmp[i]=p[x*4+i-k]*(1-y/h)+p[(w*(h-1)+x)*4+i-k]*(y/h);
  }
  for(let step=0;step<160;step++)for(let y=1;y<h-1;y++)for(let x=1;x<w-1;x++){
    const k=(y*w+x)*4;
    for(let i=k;i<k+3;i++)tmp[i]=(tmp[i-4]+tmp[i+4]+tmp[i-w*4]+tmp[i+w*4])*.25;
  }
  for(let j=0;j<p.length;j++)p[j]=tmp[j];
  g.putImageData(box,824,303);
  // Feather a neighbouring section of rock into the haze.
  const ledge=surface(166,104);
  ledge.drawImage(img,767,178,66,104,0,0,166,104);
  ledge.globalCompositeOperation='destination-in';
  wash(ledge,83,52,83,52,"#ffffffec");
  g.drawImage(ledge.canvas,804,290);
  disc(g,"#30292a",891,108,39);
}
function mine(g,img,q){
  const t=fract(q/PI)*8;
  const lift=121*(smooth((t-.32)/2.5)-smooth((t-4.12)/2.36));
  const sway=(sin(q*10)*.94+sin(6*q)*.44)*lift/28;
  // The game crops the canopy and places the zone HUD above the cable.
  const landing=loopSeconds<16?438:310;
  const y=landing-lift;
  line(g,"#2e282a",3,[853,106],[837+sway,y+6]);
  line(g,"#30292b",3,[929,106],[946+sway,y+5]);
  line(g,"#936b4050",1,[928,106],[945+sway,y+5]);
  g.save();g.translate(891,108);g.rotate(-lift/38);
  // Use the timber, iron and stud detail from the original wheel.
  oval(g,0,0,39,39);g.clip();g.drawImage(img,850,67,82,82,-41,-41,82,82);
  for(let j=0;j<8;j++){
    g.rotate(PI/4);dot(g,"#c18c5182",30,-2,4);
  }
  g.restore();
  wash(g,891,landing+78,84,18,"#252330"+(round(97-70*lift/121)).toString(16));
  g.save();g.translate(890+sway,y);g.rotate(-sway/110);
  // Ore peeks above the rim. Leave the right rail clear when it tilts.
  for(const [x,h] of [[-37,6],[-25,14],[-10,8],[2,5],[18,17],[29,10],[37,7]]){
    g.save();g.translate(x,0);g.rotate(sin(x)*.26);g.translate(-x,0);
    poly(g,"#3d504b",[x-12,2],[x-7,-h*.69],[x,-h],[x+8,-h*.48],[x+11,2]);
    poly(g,"#648882",[x-9,1],[x,-h],[x+3,1]);
    line(g,"#a9c1a566",1.5,[x-7,-h*.69],[x,-h],[x+2,0]);
    g.restore();
  }
  path(g,[[-57,0],[57,0],[57,19],[53,19],[47,68],[-46,68],[-53,19],[-57,19]]);
  g.clip();g.drawImage(img,833,310,114,69,-57,0,114,69);
  line(g,"#a07140",2,[-56,2],[57,2]);
  g.restore();
  const f=(t-6.41)/1.47;
  if(f>0&&f<1){
    g.save();g.globalAlpha=sin(PI*f)*.32;
    for(let i=0;i<13;i++){
      const x=891+sin(i*4)*(51+f*63),h=f*noise(i)*55;
      wash(g,x,landing+71-h,15+f*28,15+f*29,"#c7b69a7d");
    }
    g.restore();
  }
  for(const [x,y] of [[1178,458],[1232,433],[1299,441]]){
    const k=Math.max(0,cos(q*3+x*.038))**21;
    glint(g,x,y,k*11,"#c5f8ed");
  }
  light(g,1102,481,q);light(g,1118,366,q,.6);light(g,1321,366,q,.6);
}
function atmosphere(g,id,q){
  light(g,409,id===1?559:542,q,.89);
  // Plane-dependent wind speed and brightness. Keep the central path clear.
  g.save();
  for(let i=0;i<72;i++){
    const f=fract(noise(i+26)+q/tau*(i%2+1));
    const x=noise(i+352)*1890+f*102+21*sin(q*2+i);
    const y=66+noise(i*31)*510-f*82+8*sin(q*5+i);
    g.globalAlpha=sin(f*PI)**2*(.4+.3*sin(q*9+i));
    dot(g,'#fff2bb',x,y,2+i%3);
    if(i%4===1)wash(g,x,y,11,11,'#ffe3998e');
  }
  const colors = id===3?['#b75129','#eb9e33','#c1471b','#f4bd52']:['#738536','#a6af4f','#848e43','#bbc274'];
  for(let i=0;i<(id===3?24:12);i++){
    const f=fract(noise(i+662)+q/tau*(1+i%2)),a=q*6+i;
    const x=noise(i+212)*1840+f*179+46*sin(a*.5);
    const y=59+f*602+17*cos(a);
    g.save();g.translate(round(x),round(y));g.rotate(.38+.92*sin(a));g.scale(.76+i%3*.18,.32+.72*abs(cos(2*a)));
    g.globalAlpha=sin(f*PI)**.55*.79;
    poly(g,colors[i%4],[-8,0],[-1,-4],[4,-3],[8,0],[2,3],[-3,3]);
    line(g,"#ffec965b",1.6,[-9,0],[5,-1]);g.restore();
  }
  g.restore();
}
const motion=[mill,stream,shrine,camp,mine];
const bases=[millBase,null,shrineBase,campBase,mineBase];
function prepare(id,img){
  if(!bases[id])return img;
  const bg=surface();bg.drawImage(img,0,0);
  bases[id](bg,img);return bg.canvas;
}
function paint(g,id,img,bg,time,animated){
  g.drawImage(animated?bg:img,0,0);
  if(animated){
    const q=tau*fract(time/16);
    motion[id](g,img,q);
    atmosphere(g,id,q);
  }
}

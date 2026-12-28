// The road uses the village's camera, sprite scale and contact plane.
const roads=[
 ['mill','풍차 들판','1-1  ·  01','밀밭의 아침 바람',1,'#ffe6aa',.5,[[701,394],[500,312],[635,312]]],
 ['bridge','개울 돌다리','1-1  ·  02','수로 아래로 번지는 물안개',-1,'#bde7fa',.6,[[191,370],[1746,375]]],
 ['grove','바위 숲','1-1  ·  03','갈라진 석환과 이끼 낀 계단',-1,'#dbeab1',.58,[[347,288,'#ff652a']]],
 ['camp','붉은 야영지','1-1  ·  04','해 질 무렵의 목책과 불씨',1,'#ff9869',.17,[[411,450],[822,476],[1790,452],[347,194],[833,258]]],
 ['pass','수정 샛길','1-1  ·  DETOUR','폐허에 남은 푸른 잔광',1,'#80d5fb',.42,[[462,303,'#22ebff'],[662,416,'#1cdaff'],[1620,432,'#23eaff'],[211,362,'#fe5424']]],
 ['lake','달빛 호수','EX  ·  01','수면 위로 번지는 달빛',1,'#9fcaff',.13,[[575,447],[1162,446],[1427,400],[1575,245],[1836,337]]],
 ['maple','단풍 산사','EX  ·  02','돌마당을 가로지르는 단풍잎',-1,'#ffdda3',.45,[[131,306],[522,338]]],
 ['harbor','설원 항구','EX  ·  03','눈 내리는 부두와 등대',-1,'#9ecafa',.3,[[235,488],[507,492],[1158,307],[1862,298],[457,401],[611,404]]],
 ['hearth','숲의 문턱','ORIGIN','숲속 마을 앞 전투',1]
];
function roadStage(key,images,make,heroes){
 const art={clearing:images[key],guardian:images.guardian};
 if(key==='hearth')return woodlandStage(art,make,heroes);
 const [,,,,light,hue,ray,lamps]=roads.find(a=>a[0]===key);
 const {sin,cos,PI}=Math,tau=2*PI;
 return woodlandStage(art,make,heroes,({layer,fill,ramp,soft,shaft,W,H})=>{
  const dusk=['camp','pass','lake','harbor'].includes(key);
  const base=layer(W,H,p=>{
   p.filter=dusk?'saturate(0.96)':'saturate(0.88) brightness(0.94)';
   p.drawImage(art.clearing,0,0,W,H);p.filter='none';
   fill(p,ramp(p.createLinearGradient(0,0,0,H),[[0,'#18243a10'],[.46,'#1a253515'],[.63,'#1520372a'],[.84,'#130f1f32'],[1,'#0c132088']]));
  });
  const depth=layer(W,H,p=>{
   p.filter='blur(2.7px)';p.drawImage(base,-4,-3,W+8,H+6);p.filter='none';
   p.globalCompositeOperation='destination-in';
   fill(p,ramp(p.createLinearGradient(0,0,0,H),[[0,'#fff'],[.27,'#ffffffba'],[.46,'#ffffff63'],[.59,'#ffffff00'],[.79,'#ffffff00'],[1,'#fff']]));
  });
  const land=layer(W,H,p=>{
   p.drawImage(base,0,0);p.drawImage(depth,0,0);
   soft(p,970,365,950,430,hue,dusk?.074:.14);
   soft(p,950,747,781,173,hue,dusk?.092:.058);
  });
  const rays=layer(W,H,p=>{
   p.save();if(light===-1){p.translate(W,0);p.scale(-1,1)}
   const pos=({mill:127,bridge:270,grove:334,pass:494,camp:275,harbor:110})[key]||320;
   shaft(p,pos,615,145,865,.27);shaft(p,pos+135,630,65,865,.21);
   shaft(p,pos-181,579,43,865,.16);shaft(p,pos+454,517,156,865,.085);
   p.restore();p.globalCompositeOperation='destination-in';
   fill(p,ramp(p.createLinearGradient(0,0,0,865),[[0,'#ffffff30'],[.36,'#fff'],[.75,'#ffffff8c'],[1,'#ffffff00']]));
  });
  const mist=layer(768,160,p=>{
   for(let i=0;i<27;i++)soft(p,107+21*i,83+sin(i*2)*13,104+40*cos(i),45+23*cos(i*4),hue,.17);
  });
  const vanes=key==='mill'&&layer(460,460,p=>{p.filter='blur(1px) brightness(0.86)';p.drawImage(images.sails,0,0,460,460)});
  function water(p,t,x,y,w,h){
   for(let i=0;i<46;i++){
    const a=(t/3+i*.791)%1;
    p.globalAlpha=.7*sin(PI*a)**4;
    p.fillStyle='#c3eeff';
    p.fillRect(x+w*((i*.619)%1)+14*a,y+h*((i*.384)%1),4+i%16,1.7);
   }
  }
  function paint(p,t,fx){
   const u=fx?t*tau/12:0;
   p.drawImage(fx?land:art.clearing,0,0,W,H);
   if(vanes){
    p.save();p.translate(534,236);p.scale(.94,1);p.rotate(u+0.55);
    p.drawImage(vanes,-230,-230);p.restore();
   }
   if(!fx)return;
   p.save();p.globalCompositeOperation='screen';
   p.globalAlpha=ray*(.9+.1*cos(u));p.drawImage(rays,22*sin(u),0);
   p.globalAlpha=key==='bridge'?.42:.18;p.drawImage(mist,225+125*sin(u),343,1340,215);
   p.globalAlpha=.105;p.drawImage(mist,78-175*sin(u+.8),463+10*cos(u),1372,153);
   p.globalAlpha=1;
   for(const [x,y,c] of lamps) {
    const heat=key==='camp',w=heat?101:71;
    soft(p,x,y,w,w,c||(heat?'#ff7522':'#ffbc52'),.34+.09*sin(x+u*6)+.05*sin(y+u*21));
    if(heat)soft(p,x,y-8,43,54,'#ff8f28',.45+.19*cos(x+u*27));
   }
   if(key==='bridge'){
    for(const [x,y,w,h] of [[489,204,84,277],[877,344,39,150],[1018,340,57,141]]){
     for(let j=0;j<48;j++){
      const f=(t*2+j*.61)%1;
      p.globalAlpha=.37*sin(PI*f)**2;p.fillStyle='#caf5ff';
      p.fillRect(x-w*.55+w*((j*.733)%1)+f*27,y+h*f,1+j%4,7+j%18);
     }
     p.globalAlpha=.65;soft(p,x+34,y+h,139,69,'#bdecff',.39);
    }
    water(p,t,1010,490,256,30);
   }
   if(key==='lake'){soft(p,498,83,182,160,'#89caff',.32+.08*cos(u));water(p,t,645,416,250,97)}
   if(key==='harbor'){soft(p,1158,306,94,68,'#ffc679',.5*(.5+.5*cos(3*u))**6);water(p,t,976,487,349,33)}
   if(key==='pass')soft(p,1680,972,233,130,'#19beed',.19+.11*sin(u*2));
   p.restore();
  }
  function motes(p,t){
   const snow=key==='harbor',leaves=key==='maple'||key==='grove',fire=key==='camp';
   const n=snow?242:leaves?42:fire?82:77;
   for(let i=0;i<n;i++){
    const phase=(i*.618034+t/12*(1+i%2))%1;
    let x=(i*179.39)%2020-116+phase*164+23*sin(phase*tau*2+i),y=(i*73.629)%930-95*phase;
    const r=1+(i*7.39)%2.7;
    p.globalAlpha=sin(PI*phase)**1.4*(.47+.38*sin(i+phase*tau*4));
    if(leaves||snow){
     y=(i*71)%350-186+911*phase;
     x+=102*phase+29*cos(i+phase*tau*2);
     if(leaves){
      p.save();p.globalCompositeOperation='source-over';p.globalAlpha=sin(PI*phase)*.89;
      p.translate(x,y);p.rotate(i+tau*phase);p.scale(1,.32+.67*Math.abs(sin(i+phase*14)));
      p.fillStyle=key==='maple'?['#de4420','#ef8528','#be271a'][i%3]:['#afbc42','#9fba44','#597b39'][i%3];
      p.fillRect(-2*r,-r,4*r,2*r);p.fillRect(-r,-2*r,2*r,4*r);p.restore();continue;
     }
    }
    if(fire){
     const lamp=lamps[i%3];x=lamp[0]+(i%13-6)*5+58*phase+14*sin(i+phase*10);
     y=lamp[1]-phase*(102+(i*13)%243);p.globalAlpha=sin(PI*phase)*.86;
    }
    const color=fire?'#ff8527':snow?'#eefaff':key==='pass'?'#3ee1ff':key==='lake'?'#9af3fc':'#fff1ad';
    soft(p,x,y,r*3.3,r*3.3,color,.45);p.fillStyle=color;p.fillRect(x,y,r*1.5,r*(fire?2.4:1.5));
   }
  }
  return {paint,motes,light,hue};
 });
}

const $=id=>document.getElementById(id);
function bitmap(w,h){let el=document.createElement('canvas');el.width=w;el.height=h;return el}
const actors={},plate=bitmap(1440,480),dots=bitmap(720,240),g=plate.getContext('2d'),d=dots.getContext('2d');
const captions=['짧은 올려베기','무거운 내려베기','수평 찌르기','낮은 지면 강타','깃 달린 화살','발밑에서 점화'];
const cards=[],hit=584,period=1450;
let current=0,party=false,closeup=false,hiddenFx=false,reverse=false;
let ready=false,playing=!matchMedia('(prefers-reduced-motion: reduce)').matches,time=playing?155:616,previous=0;
const zone=$('scene'),bar=$('time');
const stops=[[50,105,150,182,215],[76,127,179,235,290,335,385],[250,500,740,980,1220,1460,1550,2000]];
function pose(t,i){
 if(t>=-215&&t<0)return 20+stops[0].findIndex(n=>t+215<n);
 if(t>=0&&t<385)return 25+stops[1].findIndex(n=>t<n);
 return stops[2].findIndex(n=>((time+i*427)%2000)<n);
}
function actor(name,x,y,f,enemy){
 const w=enemy?128:96,h=enemy?80:88;
 g.save();g.translate(round(x),round(y));
 g.save();g.scale(1,.173);
 const shadow=g.createRadialGradient(0,0,0,0,0,enemy?41:35);
 shadow.addColorStop(0,'#150e17ee');shadow.addColorStop(.51,'#28161ca2');shadow.addColorStop(1,'#24171a00');
 g.fillStyle=shadow;g.fillRect(-45,-45,90,90);g.restore();
 g.imageSmoothingEnabled=false;g.drawImage(actors[name],f%8*w,Math.floor(f/8)*h,w,h,-w/2,6-h,w,h);g.restore();
}
function setup(kind,multi){
 const ranged=kind>=4;
 const rest=[1,2,3,0].filter(i=>i!==kind);
 return [
  ['porter',ranged?286:316,180,'marten',ranged?461:403,180,kind,0],
  ['guide',156,151,'mantis',multi?235:524,151,rest[0],-110],
  ['courier',74,179,'toad',617,177,kind===4?5:4,58],
  ['gatherer',204,212,'pangolin',555,211,kind===5?4:5,164]
 ].map(([hero,x,y,foe,a,b,id,offset],i)=>{
  let t=i&&!multi?-9000:time-hit-offset;
  const motion=t+(id===4?259:0);
  const reach=[7,10,13,6,2,1][id];
  const step=motion<-215||motion>270?0:motion<0?
    -2*sin(sat((motion+215)/148)*PI)+reach*ease((motion+67)/67):
    reach*(1-ease(motion/270));
  const kick=t<0||t>=211?0:[4,7,5,6,3,2][id]*sin(PI*Math.sqrt(t/211));
  const ef=t>=0&&t<180?20+Math.floor(t/45):Math.floor((time+i*223)/300)%4;
  const hx=round(x+step),ex=round(a+kick);
  return {hero,hx,y,foe,ex,b,id,t,ef,af:pose(motion,i),cx:a-(id===5?2:14),cy:b-18,origin:x+22};
 });
}
function compose(kind,multi,card=false){
 const group=setup(kind,multi);
 g.setTransform(1,0,0,1,0,0);g.drawImage(actors[zone.value],240,418,1440,480,0,0,1440,480);
 g.scale(2,2);d.clearRect(0,0,720,240);
 const z=[];
 group.forEach((v,i)=>{
  if((card||(!multi&&closeup))&&i)return;
  if(!card)z.push([v.hero,v.hx,v.y,v.af,false]);
  z.push([v.foe,v.ex,v.b,v.ef,true]);
 });
 z.sort((a,b)=>a[2]-b[2]).forEach(a=>actor(...a));
 if(!hiddenFx||card)group.forEach((v,i)=>{
  if(i&&(card||!multi))return;
  d.save();d.translate(v.cx,v.cy);
  marks[v.id](d,v.t,v.origin-v.cx,v.y-31-v.cy);
  d.restore();
 });
 g.imageSmoothingEnabled=false;g.drawImage(dots,0,0);
 return group[0];
}
function display(c,x,y,w,h,mirrored){
 const ctx=c.getContext('2d');
 ctx.save();if(mirrored){ctx.translate(c.width,0);ctx.scale(-1,1)}
 ctx.imageSmoothingEnabled=false;
 ctx.drawImage(plate,x,y,w,h,0,0,c.width,c.height);ctx.restore();
}
function paint(){
 if(!ready)return;
 document.querySelector(".stage").classList.toggle("wide",party||closeup);
 const v=compose(current,party);
 if(closeup&&!party){
  const span=current<4?594:720;
  display($('view'),round((current<4?719:747)-span/2),round(284-span/6),span,span/3,reverse);
 }else display($('view'),0,0,1440,480,reverse);
 const dt=time-hit;
 const st=dt<(current===4?-474:-215)?0:dt<0?1:dt<88?2:dt<295?3:0;
 $('phase').textContent=['대기','준비','명중','회복'][st];
 bar.value=round(time);
 $('clock').textContent=(time/1000).toFixed(2)+' s';
}
function thumbnails(){
 const save=time;
 for(let i=0;i<6;i++){
  time=hit+[24,20,14,54,-21,106][i];
  const v=compose(i,false,true);
  display(cards[i].firstChild,v.ex*2-(i===4?139:118),217,240,152,false);
 }
 time=save;
}
function pick(i){
 current=i;
 cards.forEach((card,j)=>card.setAttribute('aria-pressed',j===i));
 $('weapon').textContent=stats[i].name;
 $('caption').textContent=captions[i];
 if(playing)time=182;else time=hit+[24,20,14,54,-21,106][i];
 paint();
}
function togglePlay(run){
 playing=run;$('play').textContent=run?'Ⅱ':'▶';$('play').setAttribute('aria-label',run?'일시 정지':'재생');
}
function seek(n){togglePlay(false);time=(n+period)%period;paint()}
function setParty(b){
 party=b;document.querySelectorAll('#mode button').forEach((a,i)=>a.setAttribute('aria-pressed',!!i===b));
 $('zoom').disabled=b;
 $('zoom').setAttribute('aria-pressed',closeup&&!party);
 $('note').textContent=b?'네 대원의 타격을 0.27초 안에 모아 겹침을 확인합니다.':'무기를 선택하면 같은 대원과 담비를 기준으로 비교합니다.';
 paint();
}
function press(id,on){$(id).setAttribute('aria-pressed',on);paint()}
$('zoom').onclick=()=>press('zoom',closeup=!closeup);
$('flip').onclick=()=>press('flip',reverse=!reverse);
$('off').onclick=()=>{hiddenFx=!hiddenFx;$('off').textContent=hiddenFx?'효과 끔':'효과 켬';press('off',!hiddenFx)};
$('play').onclick=()=>togglePlay(!playing);
$('again').onclick=()=>{time=145;togglePlay(true);paint()};
$('impact').onclick=()=>seek(hit+[24,20,14,48,2,102][current]);
bar.oninput=()=>seek(+bar.value);
zone.onchange=()=>{thumbnails();paint()};
document.querySelectorAll('#mode button').forEach((b,i)=>b.onclick=()=>setParty(i===1));
document.addEventListener('keydown',e=>{
 if(e.altKey||e.metaKey||e.ctrlKey||e.target.matches('select'))return;
 if(e.key>='1'&&e.key<='6'&&e.key.length===1)pick(+e.key-1);
 else if(e.code==='Space'){e.preventDefault();togglePlay(!playing)}
 else if(e.key==='ArrowLeft'||e.key==='ArrowRight'){e.preventDefault();seek(time+(e.key==='ArrowLeft'?-1:1)*1000/60)}
});
function tick(now){
 if(playing){time=(time+min(68,now-(previous||now))*Number($('speed').value))%period;paint()}
 previous=now;requestAnimationFrame(tick);
}
Promise.all(Object.entries(images).map(async ([key,src])=>{
 const im=new Image();im.src=src;await im.decode();actors[key]=im;
})).then(()=>{
 stats.forEach(({name},i)=>{
  const b=document.createElement('button');b.className='card';
  b.innerHTML='<canvas width="240" height="152"></canvas><div><span>0'+(i+1)+'</span>'+name+'</div><small>'+captions[i]+'</small>';
  b.onclick=()=>pick(i);$('weapons').appendChild(b);cards.push(b);
 });
 thumbnails();setParty(false);togglePlay(playing);pick(0);
 ready=true;paint();document.body.dataset.ready='true';requestAnimationFrame(tick);
});

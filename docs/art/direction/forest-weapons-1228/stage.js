const $=id=>document.getElementById(id);
function bitmap(w,h){let el=document.createElement('canvas');el.width=w;el.height=h;return el}
const actors={},plate=bitmap(1920,640),dots=bitmap(960,320),g=plate.getContext('2d'),d=dots.getContext('2d');
const captions=['짧은 올려베기','무거운 내려베기','수평 찌르기','낮은 지면 강타','깃 달린 화살','발밑에서 점화'];
const cards=[],hit=584,period=1450;
let kit=[6],group=0,touring=false;
const order=[6,0,1,2,3,8,9,10,11,4,12,13,14,15,5,7,16,17,18,19];
let strong=true;
let turn=0,party=false,closeup=false,hiddenFx=false,reverse=false;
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

function setup(multi,preview=null){
 const lead=preview===null?kit:[preview];
 const extras=[[7,3,0],[10,9,8],[15,19,14]];
 const crowd=[
 ['porter',multi?318:300,multi?242:184,'marten',multi?432:420,lead,0],
 ['guide',82,202,'mantis',192,extras[0],-86],
 ['courier',552,198,'toad',670,extras[1],60],
 ['gatherer',795,240,'pangolin',901,extras[2],139]
 ];
 return crowd.slice(0,multi?4:1).map(([hero,home,y,foe,a,items,offset],index)=>{
  const list=items.slice(0,lead.length),slot=preview===null?turn%list.length:0,id=list[slot];
  const age=time-hit-offset,support=heals(id);
  const reaction=id===10&&age>=140?age-140:age;
  const t=motionTime(id,age),motion=t+([4,8,9,10,11,12,15].includes(id)?leadTime[id]:0);
  const step=motion< -215||motion>270?0:motion<0?-sin(sat((motion+215)/148)*PI)+2*ease((motion+67)/67):2*(1-ease(motion/270));
  const [bounce,lift]=push(id,reaction);
  const kick=support?0:strong?bounce:t<0||t>=211?0:([4,7,5,6,3,2][id]??attacks[id][1]*.45)*sin(PI*Math.sqrt(t/211));
  const rt=motionTime(id,reaction);
  const ef=!support&&rt>=0&&rt<180?20+Math.floor(rt/45):Math.floor((time+index*223)/300)%4;
  const ex=round(a+kick),hx=round(home+step);
  return {age,reaction,lift,hero,hx,y,foe,ex,home,list,slot,id,t,index,ef,af:pose(motion,index),
   cx:a-(id===5?2:[14,15,11,18][index]),cy:y-[18,23,16,16][index]};
 });
}
function compose(multi){
 const team=setup(multi);
 g.setTransform(1,0,0,1,0,0);
 if(multi)g.drawImage(actors[zone.value],0,330,1920,640,0,0,1920,640);
 else g.drawImage(actors[zone.value],240,418,1440,480,0,0,1440,480);
 g.scale(2,2);g.imageSmoothingEnabled=false;
 d.clearRect(0,0,dots.width,dots.height);
 targets(team);
 for(const v of team){
  actor(v.hero,v.hx,v.y,v.af,false);
  if(strong&&!heals(v.id))showEnemy({...v,age:v.reaction});else actor(v.foe,v.ex,v.y,v.ef,true);
  v.list.forEach((id,j)=>{if(j!==v.slot)drawWeapon(d,v,id,j,v.list.length,time/period)});
  drawWeapon(d,v,v.id,v.slot,v.list.length,time/period);
  if(v.id>=6)armoryFX(d,v);
  else if(!hiddenFx&&(!strong||v.id>=3))drawImpact(d,{...v,t:v.age});
  else if(hiddenFx&&v.id===4&&v.t<0)drawImpact(d,v);
  if(!hiddenFx&&strong&&!heals(v.id)){fragments(d,v);landing(d,v)}
 }
 g.drawImage(dots,0,0);
 return team[0];
}
function display(c,x,y,w,h,mirrored){
 const ctx=c.getContext('2d');
 ctx.save();if(mirrored){ctx.translate(c.width,0);ctx.scale(-1,1)}
 ctx.imageSmoothingEnabled=false;
 ctx.drawImage(plate,x,y,w,h,0,0,c.width,c.height);ctx.restore();
}

function paint(){
 if(!ready)return;
 const v=compose(party);
 const span=party?1920:closeup?1020:1170;
 display($('view'),party?0:(1440-span)/2,party?0:closeup?66:41,span,span/3,reverse);
 const t=v.age;
 const phase=t< -510?'대기':t< -leadTime[v.id]?'준비':t<0?heals(v.id)?'시전':
  [4,8,9,10,11,12,15].includes(v.id)?'비행':'공격':t<(heals(v.id)?345:110)?
  (heals(v.id)?'회복':'명중'):t<455?'복귀':'대기';
 $('impact').textContent=heals(v.id)?'회복 순간':'타격 순간';
 $('phase').textContent=phase;
 $('weapon').textContent=stats[v.id].name;
 $('caption').textContent=touring?(order.indexOf(v.id)+1)+' / '+stats.length:(turn+1)+' / '+kit.length;
 $('clock').textContent=(time/1000).toFixed(2)+' s';bar.value=round(time);
 cards.forEach((b,i)=>b.parentNode.classList.toggle('active',i===v.id));
}
function thumbnails(){
 cards.forEach((btn,id)=>{
  const c=btn.firstChild,ctx=c.getContext('2d'),im=actors[stats[id].id];
  const img=actors[zone.value];
  ctx.drawImage(img,790+(id%12)*36,673,300,190,0,0,c.width,c.height);
  const bg=ctx.createLinearGradient(0,0,0,c.height);
  bg.addColorStop(0,'#0b12178c');bg.addColorStop(1,'#171b18bc');
  ctx.fillStyle=bg;ctx.fillRect(0,0,c.width,c.height);
  ctx.save();ctx.translate(117,78);ctx.imageSmoothingEnabled=false;
  const theta=angle([35,0,49,33,19,44,41,0,33,44,38,42,0,37,-8,38,0,0,0,-12][id]);
  ctx.rotate(theta);
  const z=[2.8,3.7,2.55,2.81,2.72,2.4][id]??min(3.9,134/(abs(sin(theta))*im.width+abs(cos(theta))*im.height));
  ctx.scale(z,z);
  ctx.shadowColor='#120e0d99';ctx.shadowOffsetY=5;ctx.shadowBlur=4;
  ctx.drawImage(im,-im.width/2,-im.height/2);
  ctx.restore();
 });
}
function filter(index){
 group=index;
 document.querySelectorAll('#groups button').forEach((b,i)=>b.setAttribute('aria-pressed',i===index));
 cards.forEach((b,i)=>b.parentNode.hidden=stats[i].group!==index);
}
function tour(on){
 touring=on;
 $('tour').setAttribute('aria-pressed',on);
 $('tour').textContent=on?'시연 종료':'20종 연속 시연';
}
function refresh(){
 bar.max=period-1;
 cards.forEach((b,i)=>{
  const idx=kit.indexOf(i),e=b.parentNode,add=e.querySelector('.add');
  b.setAttribute('aria-pressed',idx>=0);
  e.querySelector('.slot').textContent=idx>=0?String(idx+1):'';
  add.disabled=idx>=0?kit.length===1:kit.length===3;
  add.textContent=idx>=0?'−':'+';
  add.setAttribute('aria-label',stats[i].name+(idx>=0?' 빼기':' 추가'));
  e.classList.toggle('equipped',idx>=0);
 });
 $('lineup').textContent=kit.map(i=>stats[i].name).join('   →   ');
 $('count').textContent=kit.length+' / 3';
 $('note').textContent=party?'첫 대원 기준으로 무기를 고릅니다. 다른 대원도 같은 개수만큼 장착합니다.':'카드를 누르면 한 종류만 장착합니다. ＋로 무기를 추가해 보세요.';
 paint();
}
function pick(i,auto=false){
 if(!auto)tour(false);
 filter(stats[i].group);kit=[i];turn=0;time=playing?0:hit+peak(i);refresh();
}
function change(i){
 tour(false);
 if(!kit.includes(i)&&kit.length<3)kit.push(i);
 else if(kit.includes(i)&&kit.length>1)kit=kit.filter(w=>w!==i);
 else return;
 turn=kit.includes(i)?kit.indexOf(i):0;time=playing?0:hit+peak(kit[turn]);refresh();
}
function togglePlay(run){
 playing=run;$('play').textContent=run?'Ⅱ':'▶';$('play').setAttribute('aria-label',run?'일시 정지':'재생');
}
function seek(n){togglePlay(false);time=(n+period)%period;paint()}

function setParty(value){
 party=value;
 document.querySelectorAll('#mode button').forEach((a,i)=>a.setAttribute('aria-pressed',!!i===party));
 $('zoom').disabled=party;$('zoom').setAttribute('aria-pressed',closeup&&!party);
 document.querySelector('.stage').classList.toggle('wide',party||closeup);refresh();
}
function advance(){
 const i=order[(order.indexOf(kit[0])+1)%order.length];
 pick(i,touring);
}
function next(){
 if(kit.length===1)return advance();
 turn=(turn+1)%kit.length;
 time=playing?0:hit+peak(kit[turn]);filter(stats[kit[turn]].group);paint();
}
function press(id,on){$(id).setAttribute('aria-pressed',on);paint()}
$('strong').onclick=()=>{
  strong=!strong;
  $('strong').textContent=strong?'타격 강조 켬':'타격 강조 끔';
  press('strong',strong);
 };
$('zoom').onclick=()=>{closeup=!closeup;setParty(party)};
$('flip').onclick=()=>press('flip',reverse=!reverse);
$('off').onclick=()=>{hiddenFx=!hiddenFx;$('off').textContent=hiddenFx?'효과 끔':'효과 켬';press('off',!hiddenFx)};
$('play').onclick=()=>togglePlay(!playing);
$('again').onclick=()=>{turn=0;time=10;togglePlay(true);paint()};
$('impact').onclick=()=>seek(hit+(strong?peak(kit[turn]):([17,19,12,38,5,91][kit[turn]]??peak(kit[turn]))));
$('tour').onclick=()=>{
 tour(!touring);
 if(touring){togglePlay(true);pick(kit[turn],true)}
};
document.querySelectorAll('#groups button').forEach((b,i)=>b.onclick=()=>{tour(false);filter(i)});
$('idle').onclick=()=>seek(10);
$('next').onclick=next;
bar.oninput=()=>seek(+bar.value);
zone.onchange=()=>{thumbnails();paint()};
document.querySelectorAll('#mode button').forEach((b,i)=>b.onclick=()=>setParty(i===1));
document.addEventListener('keydown',e=>{
 if(e.altKey||e.metaKey||e.ctrlKey||e.target.matches('select'))return;
 if(e.key>='1'&&e.key<='5'&&e.key.length===1)pick(order[group*5+Number(e.key)-1]);
 else if(e.code==='Space'){e.preventDefault();togglePlay(!playing)}
 else if(e.key==='ArrowLeft'||e.key==='ArrowRight'){e.preventDefault();seek(time+(e.key==='ArrowLeft'?-1:1)*1000/60)}
});
// Optional audition uses the project's impact-only sounds. Paused review and
// seeking do not trigger audio; each moving hit crosses the cue just once.
let soundOn=false,audioEngine,clips={},lastImpact=-Infinity;
$('sound').onclick=async()=>{
 const button=$('sound');button.disabled=true;
 try{
  audioEngine??=new AudioContext();
  if(soundOn){await audioEngine.close();audioEngine=null;lastImpact=-Infinity}
  else{
   await audioEngine.resume();
   await Promise.all(Object.entries(hits).map(async ([key,src])=>{
    if(!clips[key])clips[key]=await audioEngine.decodeAudioData(Uint8Array.from(atob(src),c=>c.charCodeAt(0)).buffer);
   }));
  }
  soundOn=!soundOn;button.textContent=soundOn?'타격음 켬':'타격음 끔';
  button.setAttribute('aria-pressed',soundOn);
 }catch{button.textContent='소리 사용 불가'}
 finally{button.disabled=false}
};
function audition(id){
 const now=audioEngine.currentTime;
 if(now-lastImpact<.085)return;
 lastImpact=now;
 const key=['lena','bruno','lena','bruno','lena','bolt'][id]??['bruno','lena','mira','bolt'][stats[id].group];
 const source=audioEngine.createBufferSource(),gain=audioEngine.createGain();
 source.buffer=clips[key];source.playbackRate.value=[1.01,.98,1.13,.83,1.24,1.08,.78,.81,.93,.85,1.19,1.31,1.13,1.24,1.03,.75,1.02,1.13,.91,1.24][id];
 const end=now+(key==='lena'?.175:.285);
 gain.gain.setValueAtTime(party?.18:.28,now);
 gain.gain.exponentialRampToValueAtTime(.0001,end);
 source.connect(gain);gain.connect(audioEngine.destination);
 source.start(now);source.stop(end);
}
function tick(now){
 if(playing){
  const previousTime=time;
  time+=min(68,now-(previous||now))*Number($('speed').value);
  if(soundOn)for(const v of setup(party)){
   for(const cue of v.id===10?[0,140]:[0])if(v.age>=cue&&v.age-cue<time-previousTime)audition(v.id);
  }
  if(time>=period){
   time-=period;
   if(touring)advance();else turn=(turn+1)%kit.length;
  }
  paint();
 }
 previous=now;requestAnimationFrame(tick);
}
Promise.all(Object.entries(images).map(async ([key,src])=>{
 const im=new Image();im.src=src;await im.decode();actors[key]=im;
})).then(()=>{
 stats.forEach(({name},i)=>{
  const box=document.createElement('div');box.className='box';box.style.order=order.indexOf(i);
  box.innerHTML='<button class="card"><canvas width="240" height="152"></canvas><div>'+name+'</div><small>'+captions[i]+'</small></button><span class="slot"></span><button class="add"></button>';
  const b=box.firstChild;
  b.onclick=()=>pick(i);box.lastChild.onclick=()=>change(i);
  $('weapons').appendChild(box);cards.push(b);
 });
 filter(group);thumbnails();togglePlay(playing);ready=true;setParty(false);
 if(location.hash==='#tour'&&playing)$('tour').click();
 document.body.dataset.ready='true';requestAnimationFrame(tick);
});

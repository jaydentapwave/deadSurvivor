const $=id=>document.getElementById(id),images={},scene=surface(1440,480),world=scene.getContext('2d');
let mode=2;
const prior=surface(1440,480),modes=[...$('mode').children];
function compare(i){
 mode=i;modes.forEach((b,j)=>b.setAttribute('aria-pressed',j===i));
 $('pair').hidden=i!==2;document.querySelector('.stage').hidden=i===2;draw();
}
modes.forEach((b,i)=>b.onclick=()=>compare(i));
const screens=inks.map(()=>surface(1440,480));
const names=['단풍 잎맥','여울 바람','별빛 수정'],descriptions=['금빛 잎과 불티','흩어지는 물안개','결정과 별무리'];
const cards=names.map((title,i)=>{
 const el=document.createElement('button');
 el.className='card';el.style.setProperty('--accent',inks[i][3]);
 el.innerHTML='<canvas width="792" height="300"></canvas><div class="details"><span class="name"><b class="letter">'+('ABC'[i])+'</b>'+title+'</span><em>'+descriptions[i]+'</em></div>';
 el.onclick=()=>choose(i);$('styles').appendChild(el);return el;
});
let chosen=0,attack=0,flip=false,zoom=false,playing=!matchMedia('(prefers-reduced-motion: reduce)').matches;
let ms=playing?320:990,last=0,painted=-1,ready=false;
const tabs=[...$('attack').children],marks=[...document.querySelectorAll('.marks button')];
function choose(i){
 chosen=i;
 cards.forEach((el,j)=>el.setAttribute('aria-pressed',i===j));
 $('title').textContent='ABC'[i]+'　'+names[i];$('title').style.color=inks[i][3];draw();
}
function selectAttack(i){
 $('hint').textContent=['투사체 아래로 빛이 이동하고, 꼬리가 작은 불티로 흩어집니다.','짧은 칼빛이 먼저 지나가고, 충돌 지점에서 불티가 뻗습니다.','바닥에 빛이 모이고, 중심에서 바깥으로 순서대로 솟아오릅니다.'][i];
 attack=i;tabs.forEach((el,j)=>el.setAttribute('aria-pressed',i===j));
 if(playing)ms=240;
 else if(ms===765||ms===890)ms=i===0?765:890;
 draw();
}
function pause(value){
 playing=!value;$('play').textContent=playing?'Ⅱ':'▶';
 $('play').setAttribute('aria-label',playing?'일시 정지':'재생');
}
function seek(t){pause(true);ms=(t+DURATION)%DURATION;draw()}
function toggle(id,value){$(id).setAttribute('aria-pressed',value);draw()}
$('zoom').onclick=()=>toggle('zoom',zoom=!zoom);
$('flip').onclick=()=>toggle('flip',flip=!flip);
$('play').onclick=()=>pause(playing);
$('seek').oninput=e=>seek(+e.target.value);
$('zone').onchange=()=>draw();
tabs.forEach((el,i)=>el.onclick=()=>selectAttack(i));
marks.forEach((el,i)=>el.onclick=()=>seek([385,attack===0?765:890,990,1150][i]));
document.addEventListener('keydown',e=>{
 if(e.metaKey||e.ctrlKey||e.altKey||e.target.matches('select'))return;
 const code=e.key.toLowerCase();
 if(['a','b','c'].includes(code))choose('abc'.indexOf(code));
 else if(e.code==='Space'){e.preventDefault();pause(playing)}
 else if(['ArrowLeft','ArrowRight'].includes(e.key)){e.preventDefault();seek(ms+(e.key==='ArrowLeft'?-1:1)*1000/60)}
});
// The release cel and the target's reaction are keyed separately, like the battle.
function cel(elapsed,base,stops){
 let i=stops.findIndex(n=>elapsed<n);return base+(i<0?stops.length-1:i);
}
function memberFrame(t){
 if(t>=270&&t<RELEASE)return cel(t-270,20,[50,105,150,182,215]);
 if(t>=RELEASE&&t<RELEASE+385)return cel(t-RELEASE,25,[76,127,179,235,290,335,385]);
 return cel(t,0,[250,500,740,980,1220,1460,1550,2000]);
}
function actor(key,x,y,f,enemy=false){
 const w=enemy?128:96,h=enemy?80:88;
 world.save();world.translate(Math.round(x),Math.round(y));
 world.save();world.scale(1,.177);
 const s=world.createRadialGradient(0,0,0,0,0,enemy?42:35);
 s.addColorStop(0,'#151016e6');s.addColorStop(.56,'#27151daf');s.addColorStop(1,'#21171500');
 world.fillStyle=s;world.fillRect(-45,-45,90,90);world.restore();
 world.imageSmoothingEnabled=false;
 world.drawImage(images[key],f%8*w,floor(f/8)*h,w,h,-w/2,6-h,w,h);
 world.restore();
}
function compose(){
 world.setTransform(1,0,0,1,0,0);
 world.drawImage(images[$('zone').value],240,400,1440,480,0,0,1440,480);
 world.scale(2,2);
 const t=ms-IMPACT,foe=t>=0&&t<180?20+floor(t/45):floor(ms/300)%4;
 const step=t>=0&&t<220?sin(PI*sqrt(t/220))*5:0;
 const idle=s=>floor((ms+s)%DURATION/235);
 actor('gatherer',113,157,idle(937));
 actor('courier',47,181,idle(452));
 actor('guide',146,209,idle(1384));
 actor('mantis',576,153,floor((ms+450)/300)%4,true);
 actor('toad',641,202,floor((ms+745)/300)%4,true);
 actor('porter',209,ground,memberFrame(ms));
 actor('marten',472+step,ground,foe,true);
}
function blit(c,src,x,y,w,h){
 const g=c.getContext('2d');
 g.save();if(flip){g.translate(c.width,0);g.scale(-1,1)}
 g.imageSmoothingEnabled=false;g.drawImage(src,x,y,w,h,0,0,c.width,c.height);g.restore();
}
function draw(){
 if(!ready)return;
 compose();
 screens.forEach((s,i)=>{
  const c=s.getContext('2d');c.setTransform(1,0,0,1,0,0);
  c.drawImage(scene,0,0);c.scale(2,2);c.imageSmoothingEnabled=false;illuminate(c,i,attack,ms);
  blit(cards[i].firstChild,s,246,101,908,344);
 });
 if(mode!==1){
  const c=prior.getContext('2d');c.setTransform(1,0,0,1,0,0);
  c.drawImage(scene,0,0);c.scale(2,2);c.imageSmoothingEnabled=false;effect(c,chosen,attack,ms);
 }
 if(mode===2){
  blit($('before'),prior,212,68,1000,400);
  blit($('after'),screens[chosen],212,68,1000,400);
 }else blit($('main'),mode===1?screens[chosen]:prior,...(zoom?[240,102,960,320]:[0,0,1440,480]));
 const phase=ms<RELEASE?0:ms<IMPACT?1:ms<1120?2:3;
 $('phase').textContent=marks[phase].textContent;
 marks.forEach((el,i)=>el.classList.toggle('active',phase===i));
 $('time').textContent=(ms/1000).toFixed(2)+' s';$('seek').value=floor(ms);
}
function tick(now){
 if(playing){
  ms=(ms+min(65,now-(last||now))*Number($('speed').value))%DURATION;
  let frame=floor(ms*60/1000);if(painted!==frame){draw();painted=frame}
 }
 last=now;requestAnimationFrame(tick);
}
Promise.all(Object.entries(assets).map(async ([key,src])=>{
 const img=new Image();img.src=src;await img.decode();images[key]=img;
})).then(()=>{
 choose(0);selectAttack(1);compare(2);pause(!playing);ready=true;draw();
 document.body.dataset.ready='true';requestAnimationFrame(tick);
});

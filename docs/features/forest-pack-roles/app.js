const $=id=>document.getElementById(id);
const byId=Object.fromEntries(list.map(t=>[t.id,t]));
const presets=[
 ['완드',['wand','sword','shortbow','ironshield'],'완드를 한 칸 줄이면','한 열에 완드와 방패를 함께 놓고도 네 칸이 남습니다.',2],
 ['전위',['chainmail','sword','ironshield','whetstone','gauntlet'],'갑옷과 방패','일반 갑옷이면 다섯 종류가 들어갑니다. 중갑으로 바꿔 남는 공간을 비교해 보세요.',0],
 ['대검',['greatsword','ironshield','chainmail','throwingknife','whetstone'],'두 열을 차지하는 대검','대검과 방어구 두 개가 16칸을 모두 씁니다. 자동 정리는 장비 수가 많아지는 조합을 고릅니다.',1],
 ['치유',['harp','bell','chalice','sword','gauntlet','whetstone'],'치유 장비의 크기','하프는 한 줄 커지고 종과 성배는 각각 한 열 줄어 여섯 가지가 모두 들어갑니다.',3]
];
const normal=byId.chainmail;
let heavy;
function useVariant(){byId.chainmail=state.heavy?heavy:normal}
function itemName(id,i){return !i&&id==='chainmail'?normal.name:byId[id].name}
let state={heavy:false,ids:[],boards:[{},{}],focus:'chainmail',side:1,preset:0,arm:false};
let filter='offer',n=5,history=[],drag=null;
const width=()=>4;
function remember(){history.push(structuredClone(state));if(history.length>40)history.shift()}
function say(msg){$('message').textContent=msg}
function buttonGroup(id,key,value){
 for(const button of $(id).children)button.setAttribute('aria-pressed',String(button.dataset[key]===String(value)));
}
function openSpot(i,id){
 const b=state.boards[i];
 const pos=choices(byId[id],!!i,4,false).find(p=>canDrop(byId,b,id,p,!!i,width(i)));
 if(pos)b[id]={x:pos.x,y:pos.y,r:pos.r};
 return !!pos;
}
// Equal shapes are interchangeable for feasibility. Prefer attacks on ties.
function bestPack(items,rect){
 const ordered=items.slice().sort((a,b)=>Number(attack(b))-Number(attack(a)));
 const dims=ordered.map(t=>footprint(t,rect));
 const areas=dims.map(f=>f.points.length);
 let limit=0,space=16;
 for(const area of areas.slice().sort((a,b)=>a-b)){
  if(area>space)break;
  space-=area;limit++;
 }
 function choose(start,needed,free,selected){
  if(!needed)return fit(selected,rect,4,false);
  const seen=new Set();
  for(let j=start;j<=ordered.length-needed;j++){
   const key=dims[j].w*10+dims[j].h;
   if(seen.has(key)||areas[j]>free)continue;
   seen.add(key);
   const result=choose(j+1,needed-1,free-areas[j],[...selected,ordered[j]]);
   if(result)return result;
  }
  return null;
 }
 for(let n=limit;n>0;n--){
  const result=choose(0,n,16,[]);
  if(result)return result;
 }
 return {};
}
function pack(i){
 state.boards[i]=bestPack(state.ids.map(id=>byId[id]),!!i);
}
function pickPreset(j,asHeavy=false){
 state.side=1;
 state.heavy=asHeavy;useVariant();
 const ids=presets[j][1];
 state.ids=ids.slice();state.preset=j;state.focus=state.ids[0];state.arm=false;
 pack(0);pack(1);render();say('장비를 선택하면 점유 범위가 밝게 표시됩니다.');
}
function toggleArmor(){
 remember();state.side=1;
 if(!state.ids.includes('chainmail'))pickPreset(1,true);
 else{
  state.heavy=!state.heavy;useVariant();state.focus='chainmail';state.arm=false;
  pack(1);render();
 }
 say(state.heavy?'역할별 시안에서 쇠사슬 갑옷을 가상의 중갑으로 대체했습니다.':'쇠사슬 갑옷을 2×2로 되돌렸습니다.');
}
$('heavy').onclick=toggleArmor;
$('example').onclick=()=>{
 remember();state.side=1;pickPreset(1,true);
 document.querySelector('.scenario').scrollIntoView({block:'start'});
};
function add(id){
 if(!state.ids.includes(id)){
  remember();state.preset=-1;state.ids.push(id);openSpot(0,id);openSpot(1,id);
 }
 state.focus=id;state.arm=true;render();
 if(matchMedia('(max-width:640px)').matches||$('b1').getBoundingClientRect().bottom<100)document.querySelector('.work').scrollIntoView({block:'start'});
 const missing=[0,1].filter(i=>!state.boards[i][id]);
 say(!missing.length?'빈칸을 누르거나 배낭에서 끌어 위치를 바꿔 보세요.':(missing.length===2?'두 배낭 모두':missing[0]?'새 배낭에':'이전 규격에')+' 자리가 부족합니다. 자동 정리로 다시 맞춰 보세요.');
}
function remove(){
 const id=state.focus;if(!id)return;const removed=byId[id].name;
 remember();state.ids=state.ids.filter(t=>id!==t);for(const b of state.boards)delete b[id];
 if(id==='chainmail'){state.heavy=false;useVariant()}state.focus=state.ids[0];state.arm=false;state.preset=-1;render();say(removed+' 장비를 양쪽에서 뺐습니다.');
}
function placement(i,x,y){return {x,y,r:0}}
function move(i,id,next){
 const b=state.boards[i];
 if(!canDrop(byId,b,id,next,!!i,width(i))){
  say('배낭 밖이거나 다른 장비와 겹칩니다. 위치를 유지했습니다.');return;
 }
 remember();state.focus=id;state.side=i;b[id]=next;
 if(!state.ids.includes(id)){state.ids.push(id);openSpot(1-i,id);state.preset=-1}
 state.arm=false;render();say(itemName(id,i)+' 위치를 바꿨습니다.');
}
function position(el,i,x,y,w=1,h=1){
 Object.assign(el.style,{left:x*100/width(i)+'%',top:y*25+'%',width:w*100/width(i)+'%',height:h*25+'%'});
}
function piece(el,kind,i,x,y,w=1,h=1){
 const div=document.createElement('div');div.className=kind;position(div,i,x,y,w,h);el.append(div);return div;
}
// Count distinct placements of named pieces, including pieces currently waiting.
const countCache=new Map();
function placementSummary(i){
 const rect=!!i,items=state.ids.map(id=>byId[id]);
 const needed=items.reduce((n,t)=>n+(rect?t.w*t.h:t.cells.length),0);
 if(!needed)return '장비를 선택하세요.';
 if(needed>16)return '전체 '+needed+'칸 필요 · '+(needed-16)+'칸 초과';
 if(items.length>6)return '전체 '+needed+'칸 필요 · '+(fit(items,rect,4,false)?'모두 배치 가능':'모양이 맞지 않음');
 const key=items.map(t=>(rect?[t.w,t.h]:t.prior).join('')).sort().join('-');
 if(!countCache.has(key)){
  const rows=items.map(t=>choices(t,rect,4,false)).sort((a,b)=>a.length-b.length);
  const memo=rows.map(()=>new Map());
  function visit(index,mask){
   if(index===rows.length)return 1;
   if(memo[index].has(mask))return memo[index].get(mask);
   let total=0;
   for(const p of rows[index])if(!(p.mask&mask))total+=visit(index+1,p.mask|mask);
   memo[index].set(mask,total);
   return total;
  }
  countCache.set(key,visit(0,0));
 }
 const count=countCache.get(key);
 return '전체 '+needed+'칸 필요 · '+(count?'모두 담는 배치 '+count.toLocaleString('ko-KR')+'가지':'모양이 맞지 않음');
}
function renderBoard(i){
 $('ways'+i).textContent=placementSummary(i);

 const el=$('b'+i),b=state.boards[i],cols=width(i);el.replaceChildren();el.parentElement.style.setProperty('--cols',cols);
 for(let j=0;j<4;j++)for(let x=0;x<cols;x++)piece(el,'slot',i,x,j).innerHTML='<span>·</span>';
 let used=0;
 for(const [id,p] of Object.entries(b)){
  const t=byId[id],f=footprint(t,!!i,p.r);
  used+=f.points.length;
  const cl='foot '+(id===state.focus?'active ':'')+(t.mode==='passive'?'support':(['chain','explosion','heal','healArea'].includes(t.mode)?'magic':''));
  piece(el,cl,i,p.x,p.y,f.w,f.h);
  const a=footprint(t,!!i);
  const img=new Image();img.src=i?t.art:t.png;img.alt=itemName(id,i);img.className='icon';
  position(img,i,p.x+(f.w-a.w)/2,p.y+(f.h-a.h)/2,a.w,a.h);
  img.style.transform='scale(.93)';el.append(img);
 }
 $('count'+i).textContent=used+' / '+cols*4+'칸';
 const q=$('wait'+i),waiting=state.ids.filter(id=>!b[id]);q.replaceChildren();
 q.textContent=waiting.length?'대기 '+waiting.length+'종':('배치 '+Object.keys(b).length+'종　·　빈칸 '+(cols*4-used)+'개');
 for(const id of waiting){
  const btn=document.createElement('button');btn.textContent=itemName(id,i);btn.onclick=()=>{state.focus=id;state.side=i;state.arm=true;render();say('비어 있는 곳에서 장비의 왼쪽 위 칸을 눌러 주세요.')};q.append(btn);
 }
 const pairs=adjacent(byId,b,!!i);
 $('link'+i).textContent=pairs.length?'✦ '+pairs.map(([a,z])=>byId[a].name+' → '+byId[z].name).join(' · '):'인접 효과 연결 없음';
}
function renderFocus(){
 const t=byId[state.focus],i=state.side;
 $('remove').disabled=!t;

 $('kind').textContent=t?(t===heavy?'가상 장비':t.offer?'원정':'도감')+'　/　'+t.role:'장비 선택';
 $('name').textContent=t?.name||'배낭이 비었습니다';
 $('pick').replaceChildren();$('effect').textContent=t?.effect||'';
 if(!t){$('description').textContent='아래 보관함에서 담을 장비를 골라 주세요.';return}
 const delta=t.w*t.h-t.cells.length;
 for(const j of [0,1]){
  if(j)$('pick').insertAdjacentHTML('beforeend','<em>→</em>');
  const a=footprint(t,!!j),fig=document.createElement('div');fig.className='figure';
  const img=new Image();img.src=j?t.art:t.png;img.alt=itemName(t.id,j);fig.append(img);
  fig.append((t===heavy?(j?'중갑 ':'쇠사슬 '):(j?'제안 ':'이전 '))+a.w+'×'+a.h+' · '+a.points.length+'칸');$('pick').append(fig);
 }
 $('description').textContent=(delta?'점유 '+(delta>0?'+':'')+delta+'칸. ':'')+t.reason;
}
function shelf(){
 const q=$('search').value.trim().toLowerCase();
 const items=list.filter(t=>{
  const changed=resized(t);
  return (filter==='all'||filter==='offer'&&t.offer||filter==='chosen'&&state.ids.includes(t.id)||filter==='changed'&&changed)&&(t.name+t.id+t.role+(t.id==='chainmail'&&state.heavy?'중갑':'')).toLowerCase().includes(q);
 }).sort((a,b)=>Number(!attack(a))-Number(!attack(b))||b.h-a.h||b.w-a.w);
 $('qty').textContent=items.length+'종';const box=$('catalog');box.replaceChildren();
 if(!items.length)box.textContent=filter==='chosen'&&!q?'아직 담은 장비가 없습니다.':'조건에 맞는 장비가 없습니다.';
 for(const base of items){
  const t=byId[base.id];
  const b=document.createElement('button');b.dataset.id=t.id;b.className='item'+(state.ids.includes(t.id)?' chosen':'')+(state.focus===t.id?' picked':'');
  b.title=t.role+' · '+t.reason;b.innerHTML='<span class="mark">'+(state.ids.includes(t.id)?'✓':'+')+'</span><img draggable="false" alt=""><b>'+t.name+'</b><small>'+t.prior.join('×')+' → '+t.w+'×'+t.h+'</small>';
  b.querySelector('img').src=t.art;
  b.addEventListener('pointerdown',e=>begin(e,-1,t.id));
  b.addEventListener('click',e=>{if(!e.detail||Date.now()>ignoreClick)add(t.id)});
  box.append(b);
 }
}
function report(){
 const s=stats.find(v=>v.n===n),pct=v=>(100*v/s.total).toFixed(1)+'%';
 const [,current,test]=s.rows;
 $('result').innerHTML=s.rows.map((t,j)=>'<div class="stat '+(j===(state.heavy?2:1)?'chosen':'')+'"><span>'+['이전 규격','역할별 시안','중갑 시험'][j]+'</span><i><b style="width:'+pct(t.count)+'"></b></i><span>'+t.count+' · '+pct(t.count)+'</span></div>').join('');
 $('scope').textContent='원정 장비 13종 중 공격 무기가 하나 이상인 서로 다른 '+n+'종 조합 '+s.total+'개를 셌습니다. 모든 장비가 회전 없이 동시에 들어가는 경우만 포함하며 인접 효과는 제외합니다.';
 $('advice').textContent='원정 13종 중 완드만 작아져 '+current.gain+'개 조합이 새로 들어갑니다. '+(s.total-current.area)+'개는 면적이 부족하고, '+(current.area-current.count)+'개는 모양이 맞지 않습니다.';
 $('cost').textContent='쇠사슬 갑옷을 가상의 2×3 중갑으로 대체하면 역할별 시안에서 가능했던 '+test.loss+'개 조합을 잃습니다. 일반 갑옷을 유지하고 중갑은 생존 효과를 따로 정한 뒤 추가하는 안을 권합니다.';
}
function render(){
 useVariant();
 $('heading').textContent=state.heavy?'중갑 시험':'역할별 시안';
 $('heavy').textContent=state.heavy?'일반 갑옷 2×2로 복귀':(state.ids.includes('chainmail')?'중갑 2×3으로 교체':'전위 조합으로 중갑 시험');
 $('heavy').setAttribute('aria-pressed',String(state.heavy));
 const info=state.heavy?['중갑 시험','쇠사슬 갑옷 대신 가상의 중갑을 넣었습니다. 크기만 바꾸며 능력치는 미정입니다.']:state.preset>=0?presets[state.preset].slice(2,4):['직접 배치','두 배낭에 같은 장비를 담습니다. 빈칸이 흩어져 있으면 자동 정리로 자리를 찾아보세요.'];
 $('scenario').innerHTML='<b>'+info[0]+'</b>'+info[1];
 for(let i=0;i<2;i++){renderBoard(i);$('pack'+i).classList.toggle('hidden',i!==state.side)}
 buttonGroup('mobileTabs','board',state.side);buttonGroup('presets','j',state.preset);
 buttonGroup('filters','filter',filter);buttonGroup('sizes','n',n);
 $('undo').disabled=!history.length;
 renderFocus();shelf();report();
}
function point(i,e){
 const r=$('b'+i).getBoundingClientRect();
 return [Math.floor((e.clientX-r.left)/r.width*width(i)),Math.floor((e.clientY-r.top)/r.height*4)];
}
function hit(i,x,y){
 return Object.keys(state.boards[i]).find(id=>{
  const p=state.boards[i][id];return footprint(byId[id],!!i,p.r).points.some(([u,v])=>u+p.x===x&&v+p.y===y);
 });
}
function over(e){
 for(let i=0;i<2;i++){
  const [x,y]=point(i,e);if(x>=0&&x<width(i)&&y>=0&&y<4)return i;
 }
 return -1;
}
let ignoreClick=0;
function begin(e,i,id){
 if(e.button!==0||drag)return;
 let dx=0,dy=0;
 if(i>=0){
  const [x,y]=point(i,e);id=hit(i,x,y);
  if(!id){
   if(state.arm&&state.focus)move(i,state.focus,placement(i,x,y));
   else say('먼저 장비를 선택하세요.');
   return;
  }
  const p=state.boards[i][id];dx=x-p.x;dy=y-p.y;
 }
 drag={i,id,dx,dy,sx:e.clientX,sy:e.clientY,token:e.pointerId,moving:false};
 if(i>=0)e.currentTarget.setPointerCapture(e.pointerId);
}
function destination(e,i){
 const [x,y]=point(i,e),p=placement(i,x,y,drag.id);
 if(drag.i===i){p.x-=drag.dx;p.y-=drag.dy}
 return p;
}
function unghost(){document.querySelectorAll('.ghost,.drag').forEach(el=>el.remove())}
document.addEventListener('pointermove',e=>{
 if(!drag||e.pointerId!==drag.token)return;
 if(!drag.moving&&Math.hypot(e.clientX-drag.sx,e.clientY-drag.sy)<5)return;
 drag.moving=true;unghost();
 const i=over(e);
 if(i===-1){
  const im=new Image();im.className='drag';im.src=byId[drag.id].art;im.style.left=(e.clientX-25)+'px';im.style.top=(e.clientY-30)+'px';document.body.append(im);return;
 }
 const p=destination(e,i),valid=canDrop(byId,state.boards[i],drag.id,p,!!i,width(i));
 for(const [u,v] of footprint(byId[drag.id],!!i,p.r).points){
  const x=p.x+u,y=p.y+v;
  if(x>=0&&y>=0&&x<width(i)&&y<4)piece($('b'+i),'ghost'+(valid?'':' bad'),i,x,y);
 }
});
document.addEventListener('pointerup',e=>{
 if(!drag||e.pointerId!==drag.token)return;
 const {i,id,moving}=drag;unghost();
 if(moving){
  ignoreClick=Date.now()+250;const target=over(e);
  if(target!==-1)move(target,id,destination(e,target));else say('이동을 취소했습니다.');
 }else if(i!==-1){
  state.focus=id;state.arm=true;state.side=i;render();say('빈칸을 누르면 그 칸을 왼쪽 위로 맞춥니다.');
 }
 drag=null;
});
function cancel(){unghost();drag=null;state.arm=false}
document.addEventListener('pointercancel',cancel);window.addEventListener('blur',cancel);
document.addEventListener('keydown',e=>{
 if(e.target.tagName==='INPUT'||e.ctrlKey||e.metaKey||e.altKey)return;
 if(e.key==='Escape'){cancel();say('선택한 장비의 이동을 취소했습니다.')}
});
for(let i=0;i<2;i++)$('b'+i).onpointerdown=e=>begin(e,i);
$('undo').onclick=()=>{if(history.length){state=history.pop();render();say('이전 배치로 되돌렸습니다.')}};
$('clear').onclick=()=>{remember();state.heavy=false;state.ids=[];state.boards=[{},{}];state.focus=null;state.arm=false;state.preset=-1;render();say('두 배낭을 비웠습니다.')};
$('remove').onclick=remove;
$('pack').onclick=()=>{remember();pack(0);pack(1);render();say('두 배낭을 각각 정리했습니다. 대기 장비는 아래에 표시됩니다.')};
for(const b of $('mobileTabs').children)b.onclick=()=>{state.side=+b.dataset.board;render()};
for(const b of $('filters').children)b.onclick=()=>{filter=b.dataset.filter;$('search').value='';render()};
$('search').oninput=shelf;
for(const b of $('sizes').children)b.onclick=()=>{n=+b.dataset.n;buttonGroup('sizes','n',n);report()};
presets.forEach(([label],j)=>{
 const b=document.createElement('button');b.dataset.j=j;const img=new Image();img.src=portraits[presets[j][4]];img.alt='';b.append(img,label);b.onclick=()=>{remember();pickPreset(j)};$('presets').append(b);
});
function resized(t){return t.w!==t.prior[0]||t.h!==t.prior[1]}
function renderGroups(){
 for(const [w,h] of [[1,1],[1,2],[2,1],[1,3],[1,4],[2,2],[2,3],[2,4]]){
  const group=document.createElement('div'),items=list.filter(t=>t.w===w&&t.h===h);
  group.className='group';
  group.innerHTML='<div class="mask" aria-hidden="true" style="grid-template-columns:repeat('+w+',1fr)">'+'<i></i>'.repeat(w*h)+'</div><b>'+w+' × '+h+'<small>'+items.length+'종 · '+w*h+'칸</small></b><div class="row"></div>';
  for(const t of items){
   const b=document.createElement('button');b.dataset.key=t.id;
   const icon=new Image();icon.src=t.art;icon.alt='';
   const label=document.createElement('span');label.textContent=t.name;
   const role=document.createElement('small');role.textContent=t.role+(resized(t)?' · '+t.prior.join('×')+' → '+w+'×'+h:'');
   label.append(role);b.append(icon,label);
   if(resized(t))b.className='changed';
   b.title=t.prior.join('×')+' → '+w+'×'+h;
   b.onclick=()=>{add(t.id);document.querySelector('.work').scrollIntoView({block:'start'})};
   group.lastElementChild.append(b);
  }
  $('groups').append(group);
 }
}
async function loadImage(url){
 const img=new Image();img.src=url;await img.decode();return img;
}
function resizePreview(t,im){
 const c=document.createElement('canvas'),w=c.width=16*t.w,h=c.height=16*t.h;
 const ctx=c.getContext('2d');ctx.imageSmoothingEnabled=false;
 if(t.id==='greatsword'){
  ctx.drawImage(im,0,0,16,64,1,0,30,64);
 }else if(t.id==='wand'){
  ctx.drawImage(im,0,0,16,17,0,0,16,17);
  ctx.drawImage(im,0,17,16,31,0,17,16,15);
 }else if(t.id==='harp'){
  ctx.drawImage(im,0,0,32,32,0,3,32,42);
 }else{
  ctx.drawImage(im,0,0,32,32,0,3,16,26);
 }
 return c.toDataURL();
}
Promise.all(list.map(async t=>{
 const src=await loadImage(t.sample||t.png);
 const [w,h]=t.initial,original=portrait({...t,w,h},src);
 const [a,b]=t.prior;
 t.png=w===a&&h===b?original:compact({...t,w:a,h:b},await loadImage(original));
 t.art=resized(t)?resizePreview(t,await loadImage(t.png)):t.png;
 if(t.id==='chainmail')heavy={...t,h:3,name:'중갑 (가상)',art:original,role:'생존 장비 시험',reason:'여섯 칸으로 늘리면 전위 세트에서 장검과 방패를 함께 담을 수 없습니다. 추가 생존 효과는 아직 정하지 않았습니다.'};
})).then(()=>{renderGroups();pickPreset(0);document.body.dataset.ready='yes'});

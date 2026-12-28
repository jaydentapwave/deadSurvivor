const $=id=>document.getElementById(id);
const byId=Object.fromEntries(list.map(t=>[t.id,t]));
const presets=[
 ['전위',['chainmail','sword','ironshield','whetstone','gauntlet']],
 ['궁수',['shortbow','quiver','pierce','split','leather']],
 ['마법',['firestaff','wand','spellbook','crystal','robe']],
 ['지원',['axe','relic','lantern','ring','quiver']]
];
const description={
 chainmail:'어깨와 몸통을 한 덩어리로 묶어 2×2로 줄였습니다. 방패와 나란히 담을 수 있습니다.',
 gauntlet:'한 쌍의 장갑을 가로로 놓습니다. 장검이나 단궁과 한 변이 닿게 놓아 보세요.',
 split:'갈래 화살촉 두 개를 나란히 놓습니다. 단궁과 맞닿으면 인접 효과가 연결됩니다.',
 shortbow:'시위가 세로로 향하게 세웠습니다. 같은 열 아래에 화살촉이나 숫돌 한 개가 들어갑니다.',
 axe:'손잡이를 대각선으로 놓아 도끼날과 함께 네 칸에 담았습니다.',
 longbow:'긴 활은 지팡이처럼 한 열을 씁니다. 위아래 네 칸이 모두 비어 있어야 합니다.',
 firestaff:'불씨부터 밑동까지 세로 네 칸입니다. 비어 있는 열 하나가 필요합니다.',
 sword:'칼끝을 위로 세워 한 열에 세 칸을 둡니다. 남은 한 칸에는 숫돌을 넣을 수 있습니다.',
 crossbow:'개머리판을 짧게 그려 일반 쇠뇌는 네 칸, 연발 석궁은 여섯 칸으로 구분합니다.',
 banner:'큰 깃발은 연발 석궁과 함께 2×3 크기를 유지합니다.'
};
let state={ids:[],boards:[{},{}],focus:'chainmail',side:1,preset:0,arm:false};
let filter='offer',n=4,history=[],drag=null;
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
function pickPreset(j,ids=presets[j][1]){
 state.ids=ids.slice();state.preset=j;state.focus=state.ids[0];state.arm=false;
 pack(0);pack(1);render();say('장비를 선택하면 점유 범위가 밝게 표시됩니다.');
}
$('example').onclick=()=>{
 remember();state.side=1;pickPreset(-1,['sword','wand','shortbow','ironshield']);
 state.focus='ironshield';state.arm=true;render();
 say('빈칸이 7개여도 2×2 자리가 없습니다. 세 무기 중 하나를 빼고 자동 정리를 눌러 보세요.');
 document.querySelector('.work').scrollIntoView({block:'start'});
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
 const id=state.focus;if(!id)return;
 remember();state.ids=state.ids.filter(t=>id!==t);for(const b of state.boards)delete b[id];
 state.focus=state.ids[0];state.arm=false;state.preset=-1;render();say(byId[id].name+' 장비를 양쪽에서 뺐습니다.');
}
function placement(i,x,y){return {x,y,r:0}}
function move(i,id,next){
 const b=state.boards[i];
 if(!canDrop(byId,b,id,next,!!i,width(i))){
  say('배낭 밖이거나 다른 장비와 겹칩니다. 위치를 유지했습니다.');return;
 }
 remember();state.focus=id;state.side=i;b[id]=next;
 if(!state.ids.includes(id)){state.ids.push(id);openSpot(1-i,id);state.preset=-1}
 state.arm=false;render();say(byId[id].name+' 위치를 바꿨습니다.');
}
function position(el,i,x,y,w=1,h=1){
 Object.assign(el.style,{left:x*100/width(i)+'%',top:y*25+'%',width:w*100/width(i)+'%',height:h*25+'%'});
}
function piece(el,kind,i,x,y,w=1,h=1){
 const div=document.createElement('div');div.className=kind;position(div,i,x,y,w,h);el.append(div);return div;
}
function renderBoard(i){
 const el=$('b'+i),b=state.boards[i],cols=width(i);el.replaceChildren();el.parentElement.style.setProperty('--cols',cols);
 for(let j=0;j<4;j++)for(let x=0;x<cols;x++)piece(el,'slot',i,x,j).innerHTML='<span>·</span>';
 let used=0;
 for(const [id,p] of Object.entries(b)){
  const t=byId[id],f=footprint(t,!!i,p.r);
  used+=f.points.length;
  const cl='foot '+(id===state.focus?'active ':'')+(t.mode==='passive'?'support':(['chain','explosion','heal','healArea'].includes(t.mode)?'magic':''));
  piece(el,cl,i,p.x,p.y,f.w,f.h);
  const a=footprint(t,!!i);
  const img=new Image();img.src=i?t.art:t.png;img.alt=t.name;img.className='icon';
  position(img,i,p.x+(f.w-a.w)/2,p.y+(f.h-a.h)/2,a.w,a.h);
  img.style.transform='scale(.93)';el.append(img);
 }
 $('count'+i).textContent=used+' / '+cols*4+'칸';
 const q=$('wait'+i),waiting=state.ids.filter(id=>!b[id]);q.replaceChildren();
 q.textContent=waiting.length?'대기 '+waiting.length+'종':('배치 '+Object.keys(b).length+'종　·　빈칸 '+(cols*4-used)+'개');
 for(const id of waiting){
  const btn=document.createElement('button');btn.textContent=byId[id].name;btn.onclick=()=>{state.focus=id;state.side=i;state.arm=true;render();say('비어 있는 곳에서 장비의 왼쪽 위 칸을 눌러 주세요.')};q.append(btn);
 }
 const pairs=adjacent(byId,b,!!i);
 $('link'+i).textContent=pairs.length?'✦ '+pairs.map(([a,z])=>byId[a].name+' → '+byId[z].name).join(' · '):'인접 효과 연결 없음';
}
function renderFocus(){
 const t=byId[state.focus],i=state.side;
 $('remove').disabled=!t;

 $('kind').textContent=t?(t.offer?'원정 장비':'보유 장비')+'　/　'+(i?'새 규격':'이전 규격'):'장비 선택';
 $('name').textContent=t?.name||'배낭이 비었습니다';
 $('pick').replaceChildren();
 if(!t){$('description').textContent='아래 보관함에서 담을 장비를 골라 주세요.';return}
 const delta=t.w*t.h-t.cells.length;
 for(const j of [0,1]){
  if(j)$('pick').insertAdjacentHTML('beforeend','<em>→</em>');
  const a=footprint(t,!!j),fig=document.createElement('div');fig.className='figure';
  const img=new Image();img.src=j?t.art:t.png;img.alt=t.name;fig.append(img);
  fig.append((j?'새 규격 ':'이전 ')+a.w+'×'+a.h+' · '+a.points.length+'칸');$('pick').append(fig);
 }
 $('description').textContent=(delta?'점유 '+(delta>0?'+':'')+delta+'칸. ':'')+(description[t.id]||
 (['robe','leather','vestment'].includes(t.id)?'의복은 모두 가로 두 칸, 세로 두 칸에 맞춥니다.':(delta?'같은 종류의 장비가 비슷한 공간을 쓰도록 크기를 맞췄습니다.':'장비의 기본 방향과 차지하는 너비를 확인해 보세요.')));
}
function shelf(){
 const q=$('search').value.trim().toLowerCase();
 const items=list.filter(t=>{
  const changed=resized(t);
  return (filter==='all'||filter==='offer'&&t.offer||filter==='chosen'&&state.ids.includes(t.id)||filter==='changed'&&changed)&&(t.name+t.id).toLowerCase().includes(q);
 }).sort((a,b)=>Number(!attack(a))-Number(!attack(b))||b.h-a.h||b.w-a.w);
 $('qty').textContent=items.length+'종';const box=$('catalog');box.replaceChildren();
 if(!items.length)box.textContent=filter==='chosen'&&!q?'아직 담은 장비가 없습니다.':'조건에 맞는 장비가 없습니다.';
 for(const t of items){
  const b=document.createElement('button');b.dataset.id=t.id;b.className='item'+(state.ids.includes(t.id)?' chosen':'')+(state.focus===t.id?' picked':'');
  b.innerHTML='<span class="mark">'+(state.ids.includes(t.id)?'✓':'+')+'</span><img draggable="false" alt=""><b>'+t.name+'</b><small>'+t.prior.join('×')+' → '+t.w+'×'+t.h+'</small>';
  b.querySelector('img').src=t.art;
  b.addEventListener('pointerdown',e=>begin(e,-1,t.id));
  b.addEventListener('click',e=>{if(!e.detail||Date.now()>ignoreClick)add(t.id)});
  box.append(b);
 }
}
function report(){
 const s=stats.find(v=>v.n===n),pct=v=>(100*v/s.total).toFixed(1)+'%';
 $('result').innerHTML=s.rows.map(t=>'<div class="stat '+(t.rect?'chosen':'')+'"><span>'+(t.rect?'새 규격':'이전 규격')+'</span><i><b style="width:'+pct(t.count)+'"></b></i><span>'+t.count+' · '+pct(t.count)+'</span></div>').join('');
 $('scope').textContent='원정 13종에서 공격 무기 한 종 이상을 포함한 서로 다른 '+n+'종 조합 '+s.total+'개를 비교했습니다. 두 규격 모두 4×4 고정 방향입니다. 동시에 담을 수 있는 조합만 세며 인접 효과는 제외합니다.';
 const v=s.rows[1];
 $('advice').textContent='새 규격에서 '+n+'종을 못 담는 조합은 '+(s.total-v.count)+'개입니다. 총면적이 16칸을 넘는 경우는 '+(s.total-v.area)+'개, 칸 수가 충분해도 모양이 맞지 않는 경우는 '+(v.area-v.count)+'개입니다.';
}
function render(){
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
$('clear').onclick=()=>{remember();state.ids=[];state.boards=[{},{}];state.focus=null;state.arm=false;state.preset=-1;render();say('두 배낭을 비웠습니다.')};
$('remove').onclick=remove;
$('pack').onclick=()=>{remember();pack(0);pack(1);render();say('두 배낭을 각각 정리했습니다. 대기 장비는 아래에 표시됩니다.')};
for(const b of $('mobileTabs').children)b.onclick=()=>{state.side=+b.dataset.board;render()};
for(const b of $('filters').children)b.onclick=()=>{filter=b.dataset.filter;$('search').value='';render()};
$('search').oninput=shelf;
for(const b of $('sizes').children)b.onclick=()=>{n=+b.dataset.n;buttonGroup('sizes','n',n);report()};
presets.forEach(([label],j)=>{
 const b=document.createElement('button');b.dataset.j=j;const img=new Image();img.src=portraits[j];img.alt='';b.append(img,label);b.onclick=()=>{remember();pickPreset(j)};$('presets').append(b);
});
function resized(t){return t.w!==t.prior[0]||t.h!==t.prior[1]}
function compact(t,im){
 const c=document.createElement('canvas'),w=c.width=t.w*16,h=c.height=t.h*16;
 const ctx=c.getContext('2d');ctx.imageSmoothingEnabled=false;
 const ink='#241f2b',oak='#8b5639',gold='#e4aa66',pale='#ffe7bb',steel='#afb5b5',shade='#515b69';
 function dot(x,y,color,size=1){ctx.fillStyle=color;ctx.fillRect(x,y,size,size)}
 function line(x,y,a,b,color,size){
  const n=Math.max(Math.abs(x-a),Math.abs(y-b),1);
  for(let j=0;j<=n;j++)dot(Math.round(x+(a-x)*j/n),Math.round(y+(b-y)*j/n),color,size);
 }
 function mirror(vertical,draw){
  draw();ctx.save();ctx.translate(vertical?0:w,vertical?h:0);ctx.scale(vertical?1:-1,vertical?-1:1);draw();ctx.restore();
 }
 if(t.id==='longbow'||t.id==='shortbow'){
  const long=t.id==='longbow';
  line(2,3,2,h-4,ink,2);line(2,3,2,h-4,'#d9bea0');
  mirror(true,()=>{
   const pts=[[1,1],[3,6],[8,Math.round(h*.23)],[10,Math.round(h*.33)],[11,h/2-2]];
   for(const [color,d] of [[ink,4],[long?'#79723e':oak,3],[long?'#d1c47c':gold,1]])
    for(let k=1;k<pts.length;k++)line(...pts[k-1],...pts[k],color,d);
   line(2,4,5,4,gold,2);line(9,Math.round(h*.31),12,Math.round(h*.31),pale);
  });
  line(10,h/2-5,10,h/2+1,ink,5);line(11,h/2-5,11,h/2+2,oak,3);
  for(let j=-3;j<=4;j+=3)line(11,h/2+j,13,h/2+j-1,gold);
 }else if(t.id==='gauntlet'){
  mirror(false,()=>ctx.drawImage(im,0,0,16,16));
 }else if(t.id==='split'){
  mirror(false,()=>{
   line(7,8,7,13,ink,3);line(8,8,8,14,oak);
   for(let y=0;y<=8;y++){
    const r=Math.floor(y*.64);
    line(8-r,y+1,8+r,y+1,ink);
    if(r){line(9-r,y+1,8,y+1,steel);line(8,y+1,7+r,y+1,shade);dot(9-r,y+1,pale)}
   }
   line(5,10,10,10,gold,2);line(6,14,10,14,gold);
  });
 }else if(t.id==='axe'){
  line(2,26,24,2,ink,5);line(3,26,24,3,oak,3);line(3,26,24,3,gold);
  for(let k=0;k<=8;k+=3)line(2+k,26-k,5+k,29-k,gold);
  // Flared blade, stepped cutting edge and riveted socket.
  line(12,2,22,12,ink,5);line(13,3,23,13,shade,3);line(13,3,23,13,steel);
  for(let y=0;y<15;y++){
   const left=[24,22,21,20,19,19,19,19,20,20,20,19,18,17,16][y];
   const edge=30-Math.floor(y*y/16);
   line(left,9+y,edge,9+y,ink);
   if(edge-left>=2)line(left+1,9+y,edge-1,9+y,shade);
   if(edge-left>=4)line(edge-3,9+y,edge-1,9+y,steel);
   if(y>0&&y<14)dot(edge-1,9+y,pale);
  }
  line(16,11,20,15,ink,3);line(17,11,21,15,gold,2);dot(19,13,pale,2);
 }else if(t.id==='crossbow'){
  ctx.drawImage(im,0,0,32,39,0,0,32,31);
 }else{
  ctx.drawImage(im,0,2,32,30,0,1,32,24);
  ctx.drawImage(im,0,37,32,8,0,25,32,6);
 }
 return c.toDataURL();
}
function renderGroups(){
 for(const [w,h] of [[1,1],[1,2],[2,1],[1,3],[1,4],[2,2],[2,3]]){
  const group=document.createElement('div'),items=list.filter(t=>t.w===w&&t.h===h);
  group.className='group';
  group.innerHTML='<div class="mask" aria-hidden="true" style="grid-template-columns:repeat('+w+',1fr)">'+'<i></i>'.repeat(w*h)+'</div><b>'+w+' × '+h+'<small>'+items.length+'종 · '+w*h+'칸</small></b><div class="row"></div>';
  for(const t of items){
   const b=document.createElement('button');b.textContent=t.name;b.dataset.key=t.id;
   if(resized(t))b.className='changed';
   b.title=t.prior.join('×')+' → '+w+'×'+h;
   b.onclick=()=>{add(t.id);document.querySelector('.work').scrollIntoView({block:'start'})};
   group.lastElementChild.append(b);
  }
  $('groups').append(group);
 }
}
Promise.all(list.map(async t=>{
 const src=new Image();src.src=t.sample||t.png;await src.decode();
 t.png=portrait({...t,w:t.prior[0],h:t.prior[1]},src);
 if(!resized(t)){t.art=t.png;return}
 const previous=new Image();previous.src=t.png;await previous.decode();
 t.art=compact(t,previous);
})).then(()=>{renderGroups();pickPreset(0);document.body.dataset.ready='yes'});

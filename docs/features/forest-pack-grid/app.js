const $=id=>document.getElementById(id);
const byId=Object.fromEntries(list.map(t=>[t.id,t]));
const presets=[
 ['전위',['chainmail','sword','ironshield','whetstone','gauntlet']],
 ['궁수',['shortbow','quiver','pierce','split','leather']],
 ['마법',['firestaff','wand','spellbook','crystal','robe']],
 ['지원',['axe','relic','banner','censer','ring']]
];
const description={
 firestaff:'불씨부터 밑동까지 세로 네 칸을 그대로 씁니다. 옆 열에 장비를 붙이기 쉽습니다.',
 chainmail:'소매 아래에 한 칸짜리 아이템을 끼워 넣던 구조를 없앴습니다. 어깨에서 허리까지 하나의 상자를 씁니다.',
 axe:'도끼날과 손잡이를 한 덩어리로 잡습니다. 손잡이 옆에 있던 두 칸은 다른 장비에 쓸 수 없습니다.',
 banner:'깃대 옆 빈 곳까지 깃발이 차지합니다. 도끼와 같은 규격입니다.',
 shortbow:'활의 휨과 시위 사이까지 포함합니다. 장궁보다 한 줄 짧습니다.',
 longbow:'가장 큰 장비입니다. 두 열을 가득 채우므로 먼저 배치하기 좋습니다.',
 sword:'칼끝이 위로 향합니다. 칸 수는 같고 가로로 돌리면 원래 길이와 같습니다.',
 pierce:'화살촉 하나로 줄여 좁은 틈을 채웁니다. 활이나 투척 무기 옆에 붙여 보세요.',
 split:'갈라진 화살촉을 길게 정리해 두 칸을 씁니다.',
 gauntlet:'검지와 엄지 사이가 비어 있어도 네 칸 모두 장갑이 차지합니다.',
 relic:'양쪽 날개를 손잡이 쪽으로 모아 작은 정사각형에 담습니다.',
 throwingknife:'세 자루를 늘어놓던 그림을 한 묶음으로 압축합니다.',
 ironshield:'방패는 기존의 가로 두 칸, 세로 두 칸을 유지합니다.',
};
let state={ids:[],boards:[{},{}],width:5,rotate:true,focus:'chainmail',side:1,preset:0,arm:false};
let filter='offer',n=4,history=[],drag=null;
const width=i=>i?state.width:4,allow=i=>!i||state.rotate;
const area=(id,k)=>k?byId[id].w*byId[id].h:byId[id].cells.length;
function remember(){history.push(structuredClone(state));if(history.length>40)history.shift()}
function say(msg){$('message').textContent=msg}
function buttonGroup(id,key,value){
 for(const button of $(id).children)button.setAttribute('aria-pressed',String(button.dataset[key]===String(value)));
}
function openSpot(i,id){
 const b=state.boards[i];
 const pos=choices(byId[id],!!i,width(i),allow(i)).find(p=>canDrop(byId,b,id,p,!!i,width(i)));
 if(pos)b[id]={x:pos.x,y:pos.y,r:pos.r};
 return !!pos;
}
function pack(i){
 const items=state.ids.map(id=>byId[id]);
 const result=fit(items,!!i,width(i),false)||(allow(i)&&fit(items,!!i,width(i),true));
 state.boards[i]=result||{};
 if(!result)for(const id of state.ids)openSpot(i,id);
}
function pickPreset(j){
 state.ids=presets[j][1].slice();state.preset=j;state.focus=state.ids[0];state.arm=false;
 pack(0);pack(1);render();say('장비를 선택하면 점유 범위가 밝게 표시됩니다.');
}
function add(id){
 if(!state.ids.includes(id)){
  remember();state.preset=-1;state.ids.push(id);openSpot(0,id);openSpot(1,id);
 }
 state.focus=id;state.arm=true;render();
 if(matchMedia('(max-width:640px)').matches)document.querySelector('.work').scrollIntoView({block:'start'});
 const missing=[0,1].filter(i=>!state.boards[i][id]);
 say(!missing.length?'빈칸을 누르거나 배낭에서 끌어 위치를 바꿔 보세요.':(missing.length===2?'두 배낭 모두':missing[0]?'직사각형 배낭에':'현재 배낭에')+' 자리가 부족합니다. 자동 정리로 다시 맞춰 보세요.');
}
function remove(){
 const id=state.focus;if(!id)return;
 remember();state.ids=state.ids.filter(t=>id!==t);for(const b of state.boards)delete b[id];
 state.focus=state.ids[0];state.arm=false;state.preset=-1;render();say(byId[id].name+' 장비를 양쪽에서 뺐습니다.');
}
function rotate(){
 const id=state.focus,i=state.side;if(!id||!allow(i))return;
 const b=state.boards[i],p=b[id];if(!p)return;
 const r=(p.r+1)%4,f=footprint(byId[id],!!i,r);
 const next={x:Math.min(p.x,width(i)-f.w),y:Math.min(p.y,4-f.h),r};
 if(canDrop(byId,b,id,next,!!i,width(i))){
  remember();b[id]=next;state.arm=true;render();say('선택한 배낭에서 시계 방향으로 돌렸습니다.');
 }else say('다른 장비와 겹칩니다. 먼저 자리를 비워 주세요.');
}
function placement(i,x,y,id=state.focus){
 const b=state.boards[i],r=b[id]?.r||0;
 return {x,y,r};
}
function move(i,id,next){
 const b=state.boards[i];state.focus=id;state.side=i;state.arm=true;
 if(!canDrop(byId,b,id,next,!!i,width(i))){
  render();say('배낭 밖이거나 다른 장비와 겹칩니다. 위치를 유지했습니다.');return;
 }
 remember();b[id]=next;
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
  if(i)piece(el,cl,i,p.x,p.y,f.w,f.h);
  else for(const [x,y] of f.points)piece(el,cl,i,p.x+x,p.y+y);
  const a=footprint(t,!!i);
  const img=new Image();img.src=i?t.art:t.png;img.alt=t.name;img.className='icon';
  position(img,i,p.x+(f.w-a.w)/2,p.y+(f.h-a.h)/2,a.w,a.h);
  img.style.transform='rotate('+p.r*90+'deg) scale('+(i?'.93':'1')+')';el.append(img);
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
 $('rotate').disabled=!t||!allow(i)||!state.boards[i][state.focus];$('remove').disabled=!t;
 $('rotate').textContent=!allow(i)?'회전 고정':(i?'새 배낭':'현재')+' 회전 R';
 $('kind').textContent=t?(t.offer?'원정 장비':'보유 장비')+'　/　'+(i?'직사각형':'현재 배낭'):'장비 선택';
 $('name').textContent=t?.name||'배낭이 비었습니다';
 $('pick').replaceChildren();
 if(!t){$('description').textContent='아래 보관함에서 담을 장비를 골라 주세요.';return}
 const delta=t.w*t.h-t.cells.length;
 for(const j of [0,1]){
  if(j)$('pick').insertAdjacentHTML('beforeend','<em>→</em>');
  const a=footprint(t,!!j),fig=document.createElement('div');fig.className='figure';
  const img=new Image();img.src=j?t.art:t.png;img.alt=t.name;fig.append(img);
  fig.append((j?'시안 ':'현재 ')+a.w+'×'+a.h+' · '+a.points.length+'칸');$('pick').append(fig);
 }
 $('description').textContent=(delta?'점유 '+(delta>0?'+':'')+delta+'칸. ':'')+(description[t.id]||
 (['robe','leather','vestment'].includes(t.id)?'의복은 어깨부터 옷단까지 가로 두 칸과 세로 세 칸을 차지합니다.':(delta?'같은 종류의 장비가 비슷한 공간을 쓰도록 크기를 맞췄습니다.':'장비의 기본 방향과 차지하는 너비를 확인해 보세요.')));
}
function shelf(){
 const q=$('search').value.trim().toLowerCase();
 const items=list.filter(t=>{
  const c=footprint(t,false);
  const changed=t.w!==c.w||t.h!==c.h||t.cells.length!==t.w*t.h;
  return (filter==='all'||filter==='offer'&&t.offer||filter==='chosen'&&state.ids.includes(t.id)||filter==='changed'&&changed)&&(t.name+t.id).toLowerCase().includes(q);
 }).sort((a,b)=>Number(!attack(a))-Number(!attack(b))||b.h-a.h||b.w-a.w);
 $('qty').textContent=items.length+'종';const box=$('catalog');box.replaceChildren();
 if(!items.length)box.textContent=filter==='chosen'&&!q?'아직 담은 장비가 없습니다.':'조건에 맞는 장비가 없습니다.';
 for(const t of items){
  const b=document.createElement('button');b.dataset.id=t.id;b.className='item'+(state.ids.includes(t.id)?' chosen':'')+(state.focus===t.id?' picked':'');
  b.innerHTML='<span class="mark">'+(state.ids.includes(t.id)?'✓':'+')+'</span><img draggable="false" alt=""><b>'+t.name+'</b><small>'+t.cells.length+' → '+(t.w*t.h)+'칸　'+t.w+'×'+t.h+'</small>';
  b.querySelector('img').src=t.art;
  b.addEventListener('pointerdown',e=>begin(e,-1,t.id));
  b.addEventListener('click',e=>{if(!e.detail||Date.now()>ignoreClick)add(t.id)});
  box.append(b);
 }
}
function report(){
 const s=stats.find(s=>s.n===n),pct=v=>(100*v/s.total).toFixed(1)+'%';
 $('result').innerHTML=s.rows.map(r=>'<div class="stat '+((!r.rect||r.width===state.width&&r.rotate===state.rotate)?'chosen':'')+'"><span>'+(r.rect?r.width+' × 4　'+(r.rotate?'회전':'고정'):'현재 4 × 4')+'</span><i><b style="width:'+pct(r.count)+'"></b></i><span>'+r.count+' · '+pct(r.count)+'</span></div>').join('');
 $('scope').textContent='원정 13종에서 공격 무기를 하나 이상 포함한 서로 다른 '+n+'종 조합 '+s.total+'개를 검사했습니다. 모두 담을 수 있는 조합 수와 비율입니다. 인접 효과는 조건에 넣지 않았습니다.';
 const count=(w,r)=>s.rows.find(x=>x.rect&&x.width===w&&x.rotate===r).count;
 $('advice').textContent='직사각형 4 × 4에서 회전을 허용하면 '+count(4,true)+'개, 한 열을 늘리면 '+count(5,true)+'개가 들어갑니다. 5 × 4에서 회전을 막으면 '+(count(5,true)-count(5,false))+'개가 더 막힙니다. 6 × 4까지 늘리면 '+count(6,true)+'개가 들어가지만 빈칸 관리가 쉬워집니다.';
}
function render(){
 for(let i=0;i<2;i++){renderBoard(i);$('pack'+i).classList.toggle('hidden',i!==state.side)}
 buttonGroup('width','width',state.width);buttonGroup('mobileTabs','board',state.side);buttonGroup('presets','j',state.preset);
 buttonGroup('filters','filter',filter);buttonGroup('sizes','n',n);
 $('turn').checked=state.rotate;$('undo').disabled=!history.length;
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
 if(e.key.toLowerCase()==='r'&&!drag)rotate();
});
for(let i=0;i<2;i++)$('b'+i).onpointerdown=e=>begin(e,i);
$('undo').onclick=()=>{if(history.length){state=history.pop();render();say('이전 배치로 되돌렸습니다.')}};
$('clear').onclick=()=>{remember();state.ids=[];state.boards=[{},{}];state.focus=null;state.arm=false;state.preset=-1;render();say('두 배낭을 비웠습니다.')};
$('rotate').onclick=rotate;$('remove').onclick=remove;
$('pack').onclick=()=>{remember();pack(0);pack(1);render();say('두 배낭을 각각 정리했습니다. 대기 장비는 아래에 표시됩니다.')};
function configure(w,r){remember();state.width=w;state.rotate=r;state.side=1;state.arm=false;pack(1);render();say('직사각형 배낭만 다시 정리했습니다.')}
$('turn').onchange=e=>configure(state.width,e.target.checked);
for(const b of $('width').children)b.onclick=()=>configure(+b.dataset.width,state.rotate);
for(const b of $('mobileTabs').children)b.onclick=()=>{state.side=+b.dataset.board;render()};
for(const b of $('filters').children)b.onclick=()=>{filter=b.dataset.filter;$('search').value='';render()};
$('search').oninput=shelf;
for(const b of $('sizes').children)b.onclick=()=>{n=+b.dataset.n;buttonGroup('sizes','n',n);report()};
presets.forEach(([label],j)=>{
 const b=document.createElement('button');b.dataset.j=j;const img=new Image();img.src=portraits[j];img.alt='';b.append(img,label);b.onclick=()=>{remember();pickPreset(j)};$('presets').append(b);
});
// New silhouettes for the rectangular format, in the forest palette. Use existing art elsewhere.
function portrait(t,im){
 const c=document.createElement('canvas');c.width=t.w*16;c.height=t.h*16;
 const ctx=c.getContext('2d'),w=c.width,h=c.height;
 ctx.imageSmoothingEnabled=false;
 const colors=['#241f2b','#38303c','#515b69','#76818b','#afb5b5','#604034','#8b5639','#b77948','#e4aa66','#ffe7bb','#514d30','#79723e','#d1c47c','#914b30','#c37342','#d9bea0'];
 function box(x,y,a,b,k){ctx.fillStyle=colors[k];ctx.fillRect(x,y,a,b)}
 function line(x,y,u,v,k,d=1){
  const len=Math.max(Math.abs(u-x),Math.abs(v-y),1);
  for(let j=0;j<=len;j++)box(Math.round(x+(u-x)*j/len),Math.round(y+(v-y)*j/len),d,d,k);
 }
 function pict(x,y,a,b){ctx.drawImage(im,x,y,a,b)}
 if(['chainmail','leather','robe','vestment'].includes(t.id)){
  const metal=t.id==='chainmail',leather=t.id==='leather',robe=t.id==='robe';
  const dark=metal||robe?1:5,mid=metal||robe?2:leather?6:15,high=metal||robe?3:leather?7:9;
  for(let j=3;j<=44;j++){
   const shoulder=j<=18;
   const edge=shoulder?Math.max(1,12-Math.floor((j-3)*1.65)):j<30?6:Math.max(3,7-Math.floor((j-29)/3));
   const shade=j<8?high:mid;
   box(edge,j,w-2*edge,1,0);box(edge+1,j,w-2*edge-2,1,dark);box(edge+2,j,w-2*edge-6,1,shade);
   if(metal){
    for(let x=edge+3;x<29-edge;x++)if(j%3!==2&&(x+Math.floor(j/3)*2)%4<2)box(x,j,1,1,j%3?1:x<16?4:3);
   }else {box(edge+3,j,2,1,high);box(20,j,2,1,dark)}
  }
  for(let k=0;k<2;k++){
   ctx.save();if(k){ctx.translate(w,0);ctx.scale(-1,1)}
   line(2,11,10,5,0,4);line(2,11,10,5,7,3);line(3,10,10,5,15);
   line(1,16,7,18,0,3);line(1,16,7,18,7,2);line(2,16,7,18,8);
   line(9,3,15,10,0,3);line(9,3,15,10,7,2);line(9,3,15,10,8);
   line(6,18,6,31,0);line(4,42,15,43,0,2);line(4,41,15,42,8);
   ctx.restore();
  }
  for(let j=0;j<6;j++)box(11+j,2+j,10-2*j,1,0);
  if(metal||leather){
    line(8,10,21,25,0,5);line(8,10,21,25,6,4);line(8,10,21,25,8);
    for(let j=0;j<3;j++)box(10+j*4,12+j*5,2,2,15);
  }else{
    box(13,12,6,28,robe?5:7);box(14,12,2,29,8);box(12,15,8,2,9);
    box(15,12,2,10,9);box(14,18,4,4,robe?11:13);
  }
  box(5,26,22,6,0);box(6,26,20,4,5);box(6,26,19,1,7);
  box(13,25,7,6,8);box(14,26,5,4,0);box(15,27,3,2,11);box(14,25,4,1,9);
  box(4,44,24,1,0);
 }else if(['shortbow','longbow'].includes(t.id)){
  const long=t.id==='longbow',x=5,stop=h-4;
  line(x,4,x,stop,0,2);line(x,4,x,stop,15);
  for(let flip=0;flip<2;flip++){
   ctx.save();if(flip){ctx.translate(0,h);ctx.scale(1,-1)}
   const pts=[[4,1],[7,6],[15,Math.round(h*.21)],[21,Math.round(h*.32)],[23,h/2-2]];
   for(const [k,d] of [[0,6],[long?10:5,5],[long?11:7,3],[long?12:8,1]]){
    for(let j=1;j<pts.length;j++)line(...pts[j-1],...pts[j],k,d)
   }
   box(5,4,6,4,5);box(6,4,5,2,8);box(19,Math.round(h*.32),6,2,15);
   ctx.restore();
  }
  box(22,h/2-5,7,10,0);box(23,h/2-5,5,10,6);
  for(let j=-4;j<5;j+=3)line(23,h/2+j,27,h/2+j-1,8);
 }else if(t.id==='ironshield'){
  for(let j=1;j<31;j++){
   const edge=j<6?Math.max(1,12-j*2):j<=17?2:2+Math.floor((j-17)*.92);
   const x=Math.min(15,edge);
   box(x,j,32-2*x,1,0);
   if(x<15)box(x+1,j,30-2*x,1,j<5?8:5);
   if(x<13)box(x+2,j,28-2*x,1,7);
   if(x<12)box(x+3,j,26-2*x,1,j<6?4:2);
   if(x<11)box(x+4,j,12-x,1,3);
  }
  box(15,5,2,20,1);box(6,12,20,2,1);
  for(let j=0;j<11;j++){
   const r=Math.min(5,7-Math.abs(j-5));
   box(16-r,j+8,r*2,1,0);box(17-r,j+8,r*2-2,1,j<6?8:6);
  }
  box(13,11,6,5,5);box(14,11,4,4,11);box(14,11,2,2,12);
  for(const x of [5,24]){box(x,7,2,2,9);box(x,16,2,2,8)}
 }else if(t.id==='gauntlet'){
  for(let f=0;f<4;f++){
   const x=5+5*f,y=[6,3,2,5][f];box(x,y,6,16,0);box(x+1,y+1,4,14,2);box(x+1,y+1,3,5,4);box(x+1,y+8,3,4,3);
  }
  line(23,19,27,11,0,4);line(23,19,27,11,3,3);line(24,17,27,11,4);
  box(6,13,19,10,0);box(7,13,17,9,5);box(8,14,15,7,2);box(9,14,12,3,3);box(10,14,5,1,4);
  box(6,22,19,8,0);box(7,22,17,6,6);box(7,22,17,2,8);box(7,26,17,1,5);
  box(13,22,6,6,8);box(14,23,4,4,0);box(15,24,2,2,7);
 }else if(['sword','scope','greatsword','spear'].includes(t.id)){
  ctx.translate(w/2,h/2);ctx.rotate(-Math.PI/2);pict(-h/2,-w/2,h,w);
 }else if(['throwingknife','pierce','split'].includes(t.id)){
  const small=t.id==='pierce',len=small?9:18;
  function blade(x,y){
   for(let j=0;j<len;j++){
    const r=Math.min(5,Math.floor(j*.56));box(x-r,y+j,2*r+1,1,0);
    if(r){box(x-r+1,y+j,r,1,4);box(x+1,y+j,r-1,1,2);box(x-r+1,y+j,1,1,9)}
   }
   box(x-2,y+len,5,small?4:10,5);box(x-1,y+len,2,small?4:10,7);
   box(x-4,y+len,9,2,8);box(x-2,y+len+(small?3:9),5,2,8);
  }
  if(t.id==='split'){ctx.save();ctx.scale(.65,.82);blade(6,3);blade(17,7);ctx.restore()}else blade(7,1);
 }else if(t.id==='repeater'||t.id==='crossbow'){
  box(13,4,6,41,0);box(14,4,4,40,6);box(14,4,2,38,8);
  for(let i=0;i<2;i++){
   ctx.save();if(i){ctx.translate(32,0);ctx.scale(-1,1)}
   line(2,17,14,31,15);line(1,14,13,7,0,4);line(2,14,13,7,7,3);line(2,14,13,7,8);
   ctx.restore();
  }
  box(11,10,10,6,5);box(12,11,8,4,8);box(14,1,3,30,3);box(14,1,1,30,9);
  if(t.id==='repeater'){box(9,19,14,8,0);box(10,20,12,6,2);box(11,21,10,2,4)}
 }else if(t.id==='mace'){
  box(6,11,5,35,5);box(7,11,2,34,8);
  for(let j=29;j<=44;j+=3)box(5,j,7,2,6);
  for(let y=1;y<=17;y++){const a=Math.max(1,Math.abs(y-9)-3);box(a,y,16-a*2,1,0);box(a+1,y,14-a*2,1,2);box(a+1,y,2,1,4)}
  box(6,2,2,14,4);box(10,4,1,11,3);box(4,17,8,3,8);
 }else if(t.id==='rosary'){ctx.translate(16,0);ctx.rotate(Math.PI/2);pict(0,0,32,16)}
 else if(t.id==='meteorstaff'){pict(0,0,16,64)}
 else if(['relic','hat'].includes(t.id)){pict(0,1,32,30)}
 else if(t.id==='helmet'){pict(0,4,32,24)}
 else pict(0,0,w,h);
 return c.toDataURL();
}
Promise.all(list.map(async t=>{const img=new Image();img.src=t.sample||t.png;await img.decode();t.art=portrait(t,img)})).then(()=>{
 pickPreset(0);document.body.dataset.ready='yes';
});

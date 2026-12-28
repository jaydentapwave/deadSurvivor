'use strict';
const $=id=>document.getElementById(id);
const art='../../../../Assets/Game/03.Resources/Art/AIGenerated/';
const cast=art+'Resources/Art/ForestCast/fp_';
const names=['브루노','레나','미라','볼트'], roles=['porter','guide','gatherer','courier'],levels=[2,2,1,1];
const starting=['sword','shortbow','firestaff','relic'],rewards=['relic','shortbow','pierce'];
const gear={
 sword:{name:'장검',w:1,h:3,reach:2.5,power:14,delay:1,desc:'가까운 적을 베어 공격합니다.'},
 shortbow:{name:'단궁',w:1,h:3,reach:8,power:9,delay:.7,desc:'먼 적부터 화살을 쏩니다.'},
 firestaff:{name:'화염 지팡이',w:1,h:4,reach:7,power:11,delay:1.3,desc:'불꽃이 터지며 주변 적을 공격합니다.'},
 relic:{name:'치유 성물',w:2,h:2,reach:6,power:6,delay:1.5,desc:'다친 아군을 치유합니다.'},
 pierce:{name:'관통 화살촉',w:1,h:1,desc:'변을 맞댄 투사체 무기에 관통 +1'}
};
const src=k=>art+'Items/'+k+'/'+k+'.png';
const img=(k,cl='')=>'<img class="'+cl+'" src="'+src(k)+'" alt="">';
const svg=id=>'<svg aria-hidden="true"><use href="#'+id+'"/></svg>';
const trim=['tl','tr','bl','br'].map(cl=>'<svg aria-hidden="true" class="ornament '+cl+'" viewBox="0 0 70 70"><use href="#corner"/></svg>').join('');
const grades=['일반','고급','희귀','영웅','전설'];
const range=n=>n+'m';
const cells=Array.from({length:16},(_,i)=>i);
let items,owner,chosen,modal,drag,noticeTimer;
function reset(){
 items=starting.concat(rewards).map((key,id)=>({key,id,bag:id<4?id:-1,x:0,y:0,grade:0,...gear[key]}));
 owner=0;chosen=null;modal=null;hideNotice();render();
}
const carried=who=>items.filter(i=>i.bag===who);
const first=who=>carried(who).filter(i=>i.reach).sort((a,b)=>(a.y-b.y)*4+a.x-b.x)[0];
const byId=id=>items.find(i=>i.id===Number(id));
const overlaps=(a,b)=>a.x<b.x+b.w && a.x+a.w>b.x && a.y<b.y+b.h && a.y+a.h>b.y;
function plan(item,bag,x,y){
 const p={...item,bag,x,y};
 const blocked=carried(bag).filter(i=>i!==item&&overlaps(i,p));
 const valid=x>=0&&y>=0&&x+p.w<=4&&y+p.h<=4;
 const target=blocked[0];
 const merge=valid&&blocked.length===1&&item.reach&&target.key===p.key&&target.grade===p.grade&&p.grade<4&&target.x===x&&target.y===y;
 return {p,blocked,merge:merge?target:null,ok:valid&&(blocked.length===0||merge)};
}
function auto(item,bag){
 if(item.bag===bag)return plan(item,bag,item.x,item.y);
 const options=cells.map(i=>plan(item,bag,i%4,Math.floor(i/4)));
 return options.find(o=>o.ok&&!o.merge)||options.find(o=>o.ok);
}
function hideNotice(){clearTimeout(noticeTimer);$('notice').hidden=true}
function notice(message){
 hideNotice();$('notice').textContent=message;$('notice').hidden=false;
 noticeTimer=setTimeout(hideNotice,1800);
}
function place(item,where){
 if(!where?.ok){notice('이 자리에 놓을 수 없습니다.');return}
 owner=where.p.bag;
 if(where.merge){
  where.merge.grade++;
  items=items.filter(i=>i!==item);
 }else Object.assign(item,where.p);
 chosen=null;render();
 notice(names[owner]+' · '+item.name+(where.merge?'  '+grades[where.merge.grade]+' 합성': ' 장착'));
}
function grid(who){
 const lead=first(who);
 const boxes=cells.map(i=>'<button class="cell" style="--x:'+(i%4+1)+';--y:'+(Math.floor(i/4)+1)+'" data-cell="'+i+'" aria-label="'+names[who]+' '+(Math.floor(i/4)+1)+'행 '+(i%4+1)+'열"></button>').join('');
 const stack=carried(who).map(i=>'<button class="item '+(chosen===i?'selected':'')+'" data-id="'+i.id+'" aria-label="'+names[who]+' '+grades[i.grade]+' '+i.name+(i===lead?' 선두':'')+'" style="--x:'+(i.x+1)+';--y:'+(i.y+1)+';--w:'+i.w+';--h:'+i.h+'">'+img(i.key)+(i===lead?'<span class="lead">'+svg('flag')+'</span>':'')+(i.grade?'<span class="grade">'+['','Ⅱ','Ⅲ','Ⅳ','Ⅴ'][i.grade]+'</span>':'')+'</button>').join('');
 return '<div class="bag '+(who===owner?'active':'')+'" data-bag="'+who+'"><div class="panel">'+trim+
 '<button class="owner" data-who="'+who+'" aria-pressed="'+(owner===who)+'"><span class="face"><img src="'+cast+roles[who]+'.png" alt=""></span><b>'+names[who]+'</b><small>Lv. '+levels[who]+'</small><span class="range" title="선두 무기 사거리">'+svg('flag')+(lead?range(lead.reach):'—')+'</span></button>'+
 '<div class="grid">'+boxes+stack+'</div></div></div>';
}
function drawTeam(){
 const poses=[[43,32,1],[57,32,1],[31,26,.79],[69,26,.79]];
 $('team').innerHTML=[2,3,0,1].map(who=>{
  const [x,y,size]=poses[who],lead=first(who),flip=who%2;
  return '<button class="actor '+(flip?'reverse ':'')+(owner===who?'active':'')+'" data-who="'+who+'" aria-label="'+names[who]+' 선택" style="--x:'+x+'%;--y:'+y+'cqw;--scale:'+size+';--offset:-'+(who*.37)+'s;--flip:'+(flip?-1:1)+'"><span class="sprite" style="background-image:url('+art+'Resources/Art/ForestMotion/motion_'+roles[who]+'.png)"></span>'+(lead?img(lead.key,'hand '+lead.key):'')+'</button>';
 }).join('');
}
function drawTray(){
 const rest=carried(-1);
 $('drops').innerHTML=rest.length?rest.map(i=>'<button data-id="'+i.id+'" class="drop '+(i===chosen?'selected':'')+'" aria-label="'+i.name+' '+i.w+'×'+i.h+'칸">'+img(i.key)+'<span class="shape" style="--w:'+i.w+'">'+'<i></i>'.repeat(i.w*i.h)+'</span><svg viewBox="-140 -13 280 26" class="divider" style="color:#fbd48b"><use href="#crest"/></svg><b>'+i.name+'</b></button>').join(''):'<span class="empty">'+svg('tick')+' 모두 장착했습니다</span>';
 $('left').innerHTML=rest.length?'남은 장비 <b>'+rest.length+'</b>':'분배 완료';
 $('finish').innerHTML=(rest.length?'분배 완료':'다음')+svg('arrow');
}
function drawInfo(){
 const i=chosen,box=$('inspect');
 box.hidden=!i;
 if(!i)return;
 const candidate=auto(i,owner);
 const stay=i.bag===owner;
 const scale=i.key==='relic'?1:1+(levels[owner]-1)*.05;
 const base=Number((i.power*scale*1.8**i.grade).toFixed(2));
 const stats=i.reach?'<span>'+(i.key==='relic'?'회복':'위력')+' <b>'+base+'</b></span><span>간격 '+i.delay+'초</span><span>사거리 '+range(i.reach)+'</span>':'<span>공격력 <b>+5%</b></span>';
 const pair=i.reach&&carried(owner).find(g=>g!==i&&g.key===i.key&&g.grade===i.grade&&g.grade<4);
 const action=stay?'다른 칸이나 대원을 선택하세요':candidate?names[owner]+'에게 '+(candidate.merge?'합성':i.bag===-1?'장착':'이동'):'빈칸 부족';
 box.innerHTML=trim+'<button class="close" aria-label="상세 닫기" data-act="close">'+svg('cross')+'</button><header>'+img(i.key)+'<div><h2>'+i.name+'</h2><small>'+grades[i.grade]+' · '+i.w+'×'+i.h+'칸</small></div></header><div class="stats">'+stats+'</div><p>'+(pair?'같은 장비에 겹치면 <b>'+grades[i.grade+1]+' · 위력 ×1.8</b>':i.desc)+'</p><button data-act="equip" class="primary" '+(!candidate||stay?'disabled':'')+'>'+action+'</button>';
 if(candidate&&!stay)mark(candidate);
 if(pair)$('bags').querySelector('[data-id="'+pair.id+'"]').classList.add('fuse');
}
function mark(where){
 document.querySelectorAll('.valid,.invalid,.fuse').forEach(c=>c.classList.remove('valid','invalid','fuse'));
 if(!where)return;
 const {p,blocked,merge,ok}=where;
 const bag=$('bags').querySelector('[data-bag="'+p.bag+'"]');
 for(const i of blocked)bag.querySelector('[data-id="'+i.id+'"]').classList.add(merge?'fuse':'invalid');
 for(const cell of bag.querySelectorAll('.cell')){
  const c=Number(cell.dataset.cell);
  if(overlaps(p,{x:c%4,y:Math.floor(c/4),w:1,h:1}))cell.classList.add(ok?'valid':'invalid');
 }
}
function render(){
 $('bags').innerHTML=names.map((_,i)=>grid(i)).join('');
 drawTeam();drawTray();drawInfo();
 $('modal').hidden=!modal;
 $('hint').textContent=$('game').hidden?'Unity에서 촬영한 비교 예시입니다. 직접 배치로 돌아가면 이전 상태가 유지됩니다.':chosen?'빈칸을 누르거나 장비를 끌어 놓으세요. 같은 무기를 겹치면 합성됩니다.':'전리품을 배낭으로 끌거나, 눌러서 장착할 대원을 고르세요.';
}
function finish(confirmed=false){
 chosen=null;hideNotice();
 const pending=carried(-1);
 modal=pending.length&&!confirmed?'confirm':'done';render();
 const ask=modal==='confirm';
 const icons=ask?pending.map(i=>img(i.key)).join(''):names.map((_,i)=>'<img alt="'+names[i]+'" src="'+cast+roles[i]+'.png">').join('');
 $('dialog').innerHTML=trim+'<h2 id="question">'+(ask?'전리품 '+pending.length+'개를 두고 갈까요?':'분배를 마쳤습니다')+'</h2><div class="summary">'+icons+'</div><p>'+(ask?'이미 장착한 장비는 유지됩니다.':'구역 지도로 이어지는 시안입니다.')+'</p><div class="actions">'+(ask?'<button class="secondary" data-act="back">돌아가기</button><button class="danger" data-act="leave">'+pending.length+'개 포기</button>':'<button class="secondary" data-act="restart">처음부터</button><button class="primary" data-act="map">구역 지도 '+svg('arrow')+'</button>')+'</div>';
 $('dialog').querySelector('button').focus({preventScroll:true});
}
function click(target){
 const b=target.closest('button');if(!b||b.disabled||modal&&!b.closest('#dialog'))return;
 const d=b.dataset;
 if(b.id==='finish')return finish();
 if(d.act==='map'){location.href='../live.html#map';return}
 if(d.act==='restart')return reset();
 if(d.act==='leave'){items=items.filter(i=>i.bag!==-1);return finish(true)}
 if(d.act==='back'){modal=null;render();$('finish').focus({preventScroll:true});return}
 if(d.act==='close'){chosen=null;render();return}
 if(d.act==='equip')return place(chosen,auto(chosen,owner));
 if(d.who!=null){owner=+d.who;hideNotice();render();return}
 const bag=b.closest('.bag');
 if(d.id!=null){
  const item=byId(d.id);
  if(chosen&&chosen!==item&&item.bag!==-1){
   const hit=plan(chosen,item.bag,item.x,item.y);
   if(hit.merge)return place(chosen,hit);
  }
  if(item.bag!==-1)owner=item.bag;
  chosen=chosen===item?null:item;hideNotice();render();
 }else if(d.cell!=null){
  const who=+bag.dataset.bag;
  if(!chosen){owner=who;render();return}
  const c=+d.cell;place(chosen,plan(chosen,who,c%4,Math.floor(c/4)));
 }
}
reset();
$('tray').insertAdjacentHTML('afterbegin',trim);
// 드래그를 시작한 장비의 어느 칸을 잡았는지 유지한다.
let blockClick=false;
const game=$('game');
function locate(e){
 const el=document.elementFromPoint(e.clientX,e.clientY);
 const bag=el?.closest('.bag');
 if(!bag)return null;
 const i=drag.item,who=+bag.dataset.bag;
 const grid=bag.querySelector('.grid'),r=grid.getBoundingClientRect();
 if(!el.closest('.grid'))return auto(i,who);
 const x=Math.floor((e.clientX-r.left)*4/r.width),y=Math.floor((e.clientY-r.top)*4/r.height);
 const target=el.closest('.item');
 if(target){
  const hit=byId(target.dataset.id);
  if(hit!==i&&hit.key===i.key)return plan(i,who,hit.x,hit.y);
 }
 return plan(i,who,x-drag.dx,y-drag.dy);
}
game.addEventListener('pointerdown',e=>{
 if(modal||drag||!e.isPrimary||e.button!==0)return;
 const el=e.target.closest('[data-id]');
 if(!el)return;
 const item=byId(el.dataset.id),r=el.getBoundingClientRect();
 const onGear=item.bag!==-1;
 drag={item,x:e.clientX,y:e.clientY,ptr:e.pointerId,el,
  dx:onGear?Math.min(item.w-1,Math.floor((e.clientX-r.left)*item.w/r.width)):0,
  dy:onGear?Math.min(item.h-1,Math.floor((e.clientY-r.top)*item.h/r.height)):0};
 el.setPointerCapture(e.pointerId);
});
game.addEventListener('pointermove',e=>{
 if(!drag||drag.ptr!==e.pointerId)return;
 if(!drag.ghost){
  if(Math.hypot(drag.x-e.clientX,drag.y-e.clientY)<6)return;
  hideNotice();
  const ghost=document.createElement('img');
  ghost.className='ghost';ghost.src=src(drag.item.key);ghost.alt='';
  $('screen').append(ghost);drag.ghost=ghost;
  document.body.classList.add('moving');
  drag.size=$('bags').querySelector('.grid').getBoundingClientRect().width/4;
  ghost.style.width=drag.size*drag.item.w+'px';ghost.style.height=drag.size*drag.item.h+'px';
 }
 drag.ghost.style.left=(e.clientX-drag.size*(drag.dx+.5))+'px';
 drag.ghost.style.top=(e.clientY-drag.size*(drag.dy+.5))+'px';
 mark(locate(e));
});
function release(e){
 if(!drag||e&&drag.ptr!==e.pointerId)return;
 const item=drag.item,moved=!!drag.ghost;
 const destination=moved&&e?.type==='pointerup'?locate(e):null;
 drag.ghost?.remove();drag=null;
 if(!moved)return;
 blockClick=true;setTimeout(()=>blockClick=false,0);
 document.body.classList.remove('moving');
 mark(null);
 if(destination?.ok)place(item,destination);
 else{drawInfo();if(destination)notice('이 자리에 놓을 수 없습니다.')}
}
for(const key of ['pointercancel','pointerup','lostpointercapture'])game.addEventListener(key,release);
game.addEventListener('click',e=>{if(!blockClick)click(e.target)});
function compare(live){
 release();
 $('capture').src='../frames/forest/'+(modal==='confirm'?'confirm':chosen?'detail':carried(-1).length<3?'equip':'loot')+'-v2.png';
 $('capture').hidden=!live;game.hidden=live;
 $('live').setAttribute('aria-pressed',live);
 $('draft').setAttribute('aria-pressed',!live);
 $('reset').disabled=live;
 hideNotice();render();
}
$('live').onclick=()=>compare(true);
$('draft').onclick=()=>compare(false);
$('reset').onclick=reset;
$('expand').onclick=async()=>{
 if(document.fullscreenElement)await document.exitFullscreen();
 else if(document.fullscreenEnabled)await document.body.requestFullscreen();
 else document.body.classList.toggle('wide');
};
document.addEventListener('keydown',e=>{
 if(e.metaKey||e.altKey||e.ctrlKey||e.repeat)return;
 if(e.code==='KeyB')compare(!game.hidden);
 if(game.hidden)return;
 if(e.code==='KeyR')reset();
 if(e.key==='Escape'){
  if(drag)release();
  else if(document.body.classList.contains('wide'))document.body.classList.remove('wide');
  else if(modal==='done')reset();
  else{modal=null;chosen=null;hideNotice();render()}
 }
 if(e.key==='Tab'&&modal){
  const buttons=[...$('dialog').querySelectorAll('button')];
  e.preventDefault();buttons[document.activeElement===buttons[0]?1:0].focus();
 }
});

if(location.hash==='#game')compare(true);

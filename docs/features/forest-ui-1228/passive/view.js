'use strict';
const $ = id => document.getElementById(id);
const choices = document.querySelector('.choices');
const originals = [...choices.children];
const cards = new Map(originals.map(card => [card.dataset.skill,card]));
const modes = [...document.querySelectorAll('[data-view]')];
const weaponSamples = {throwingknife:originals[0], axe:originals[1], sword:originals[2]};
const weapons = {wand:'번개 완드', shortbow:'단궁', firestaff:'화염 지팡이', relic:'치유 성물'};
const sources = {
 effects: ['combo','heavy','instinct'],
 tempo: ['bleed','siphon','haste'],
 power: ['shock','execute','slaughter'],
 fire: ['ignite','spread','detonate','blastRadius'],
 guard: ['bash','counter','steel']
};
// 1단계 선택 예시. 실제 추첨이나 선행 조건을 시뮬레이션하지 않는다.
const pages = [sources.effects, sources.tempo, sources.power, sources.fire.slice(0,3),
 ['slaughter','detonate','blastRadius'], sources.guard];
const order = ['combo',...sources.tempo,'heavy',...sources.power,...sources.fire,'instinct',...sources.guard];
const colors = {
 red:['#391a24','#ff8995','#8b203c'], gold:['#321f1b','#ffce6d','#772f17'],
 fire:['#351e1c','#ffa369','#872f18'], violet:['#331930','#ff9aea','#742268'],
 mint:['#0f302e','#82f4d8','#135347'], blue:['#14263b','#8ddcff','#154e77']
};
function add(id,name,line1,line2,weapon,color,ground){
 const card=originals[0].cloneNode(true);
 card.dataset.skill=id;
 const [base,gem,flag]=colors[color];
 card.style.cssText='--ground:#'+ground+';--base:'+base+';--gem:'+gem+';--flag:'+flag;
 card.querySelector('.name').textContent=name;
 card.querySelector('.effect').innerHTML=line1+'<br>'+line2;
 const label=card.querySelector('.weapon');
 if(weaponSamples[weapon])label.replaceWith(weaponSamples[weapon].querySelector('.weapon').cloneNode(true));
 else{
  label.querySelector('img').src='../../../../Assets/Game/03.Resources/Art/AIGenerated/Items/'+weapon+'/'+weapon+'.png';
  label.lastChild.textContent=weapons[weapon];
 }
 cards.set(id,card);
}
add('bleed','출혈','같은 적에게 3회 적중 시','3초간 <em>초당 피해 3</em>','wand','red','3f0919');
add('siphon','흡혈','내가 출혈이나 화상을 건 적에게','기본 공격 적중 시 <em>HP 2 회복</em>','throwingknife','mint','45102c');
add('haste','가속','기본 공격 4회 적중마다 3초간','모든 무기 <em>속도 +15%</em>','shortbow','gold','382108');
add('shock','충격파','기본 위력 14 이상 무기 적중 시','첫 대상 주변 적에게 <em>피해 35%</em>','sword','gold','471d10');
add('execute','처형','HP 30% 이하인 적에게','기본 공격 피해 <em>+40%</em>','throwingknife','red','54071b');
add('slaughter','학살자','기본 공격으로 적 처치 시','그 자리에서 <em>폭발 피해 8</em>','axe','violet','3d0934');
add('ignite','발화','기본 공격에 맞은 적 모두에게','3초간 <em>초당 화상 피해 2</em>','firestaff','fire','4e1d10');
add('spread','화상 확산','내 화상에 걸린 적 사망 시','2m 안의 <em>최대 2명에게 전파</em>','wand','fire','601e16');
add('detonate','폭발','내 화상에 걸린 적 재적중 시','화상을 끄고 <em>폭발 피해 10</em>','shortbow','fire','481217');
add('blastRadius','폭발 강화','충격파·학살자·폭발의','효과 반경 <em>+0.5m</em>','axe','gold','3a1e10');
add('bash','방패 강타','보호막이 있을 때','기본 공격 적중 시 <em>추가 피해 4</em>','throwingknife','mint','002b34');
add('counter','반격','직접 피격 시 공격한 적에게','<em>반격 피해 9</em> · 초당 1회','sword','gold','0b1d40');
add('steel','강철의 축복','기본 치유를 받은 아군에게','실제 회복량의 <em>50%만큼 보호막</em>','relic','blue','00213d');

let page=0, selected=null, previousArt='moment', current='all';
const tiles=new Map();
for(const id of order){
 const card=cards.get(id);
 const tile=document.createElement('button');
 tile.className='entry';
 tile.dataset.skill=id;
 tile.style.cssText=card.style.cssText;
 tile.append(card.querySelector('.name').cloneNode(true),card.querySelector('.weapon').cloneNode(true));
 tile.onclick=()=>{
  page=pages.findIndex(row=>row.includes(id));
  selected=card;
  show('effect');
  card.focus({preventScroll:true});
 };
 tiles.set(id,tile);
 $('gallery').append(tile);
 card.onclick=()=>{selected=card===selected?null:card;update()};
}
function drawTiles(src,ids,group,columns=ids.length){
 const image=new Image();
 image.onload=()=>{
  const width=image.naturalWidth/columns, height=image.naturalHeight/Math.ceil(ids.length/columns);
  ids.forEach((id,i)=>{
   function draw(parent){
    const picture=document.createElement('canvas');
    picture.width=picture.height=120;
    picture.dataset.group=group;
    picture.setAttribute('aria-hidden','true');
    const ctx=picture.getContext('2d');
    ctx.imageSmoothingQuality='high';
    ctx.drawImage(image,(i%columns)*width,Math.floor(i/columns)*height,width,height,0,0,120,120);
    parent.append(picture);
   }
   draw(cards.get(id).querySelector('.painting'));
   if(group==='effect')draw(tiles.get(id));
  });
 };
 image.src=src;
}
for(const [sheet,ids] of Object.entries(sources)){
 const file=sheet==='effects'?'forest-effects.png':'forest-effects-'+sheet+'.png';
 drawTiles(file,ids,'effect',sheet==='fire'?2:3);
}
drawTiles('forest-gear.png',sources.effects,'gear');
drawTiles('forest-moments.png',['heavy','instinct'],'impact');

function update(){
 const hide=$('cards').classList.contains('noLabels');
 const action=$('action');
 for(const card of cards.values())card.setAttribute('aria-pressed',String(card===selected));
 if(current==='all'){
  action.textContent='그림을 누르면 관련 카드 세 장을 함께 볼 수 있습니다.';
  return;
 }
 action.textContent=hide?'그림만 보고 세 효과를 구분해 보세요.':
  selected?'브루노가 '+selected.querySelector('.name').textContent+' 1단계를 배웁니다.':'카드를 눌러 선택 효과를 확인하세요.';
 if(selected){
  const reset=document.createElement('button');
  reset.textContent='다시 고르기';
  reset.onclick=()=>{selected=null;update()};
  action.append(reset);
 }
}
function toggleLabels(){
 const hide=$('cards').classList.toggle('noLabels');
 $('blind').textContent=hide?'글자 보이기':'글자 숨기기';
 $('blind').setAttribute('aria-pressed',String(hide));
 update();
}
$('blind').onclick=toggleLabels;
function show(view){
 current=view;
 const interactive=view!=='game'&&view!=='first';
 const gallery=view==='all';
 if(interactive&&!gallery&&view!=='effect')previousArt=view;
 $('blind').disabled=!interactive;
 for(const b of modes)b.setAttribute('aria-pressed',String(b.dataset.view===view));
 $('game').hidden=view!=='game';
 $('first').hidden=view!=='first';
 $('cards').hidden=!interactive;
 if(!interactive){
  $('action').textContent=view==='game'?'현재 게임 화면입니다.':'기존 레이아웃에 아이콘을 교체한 첫 시안입니다.';
  return;
 }
 $('cards').dataset.art=view;
 $('gallery').hidden=!gallery;
 choices.hidden=gallery;
 $('pager').hidden=view!=='effect';
 $('heading').textContent=gallery?'패시브 도감':'패시브 선택';
 if(!gallery){
  // 과거의 그림 비교 탭에는 최초 세 장만 있다.
  const row=pages[view==='effect'?page:0].map(id=>cards.get(id));
  if(!row.includes(selected))selected=null;
  if(row.some((card,i)=>choices.children[i]!==card))choices.replaceChildren(...row);
  $('count').textContent=(page+1)+' / '+pages.length;
 }
 update();
}
function turn(delta){
 page=(page+delta+pages.length)%pages.length;
 selected=null;
 show('effect');
}
$('next').onclick=()=>turn(1);
$('prev').onclick=()=>turn(-1);
$('toAll').onclick=()=>show('all');
for(const b of modes)b.onclick=()=>show(b.dataset.view);
$('expand').onclick=async()=>{
 if(document.fullscreenElement)await document.exitFullscreen();
 else if(document.fullscreenEnabled)await document.body.requestFullscreen();
 else document.body.classList.toggle('wide');
};
document.addEventListener('keydown',e=>{
 if(e.ctrlKey||e.altKey||e.metaKey||$('cards').hidden)return;
 if(e.code==='KeyT'&&!e.repeat)toggleLabels();
 if(e.code==='KeyB'&&!e.repeat)show(current==='all'?'effect':current==='effect'?(page===0?previousArt:'all'):'effect');
 if(e.key==='Escape'){selected=null;update()}
 if(current==='effect'&&(e.key==='PageDown'||e.key==='PageUp')){
  e.preventDefault();turn(e.key==='PageDown'?1:-1);
 }
 const grid=current==='all';
 const step={ArrowLeft:-1,ArrowRight:1,ArrowUp:-4,ArrowDown:4}[e.key];
 if(step&&(grid||Math.abs(step)===1)){
  const buttons=[...(grid?$('gallery'):choices).children];
  const i=buttons.indexOf(document.activeElement);
  buttons[i===-1?0:(i+step+buttons.length)%buttons.length].focus();
  e.preventDefault();
 }
});
show(location.hash==='#game'?'game':'all');

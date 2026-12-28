'use strict';
const $=id=>document.getElementById(id);
const art='../../../../Assets/Game/03.Resources/Art/AIGenerated/';
const party=[
  {name:'브루노',face:'porter',weapon:'sword',title:'장검',width:1,height:3,reach:2.5},
  {name:'레나',face:'guide',weapon:'shortbow',title:'단궁',width:1,height:3,reach:8},
  {name:'미라',face:'gatherer',weapon:'firestaff',title:'화염 지팡이',width:1,height:4,reach:7},
  {name:'볼트',face:'courier',weapon:'relic',title:'치유 성물',width:2,height:2,reach:6}
];
const flag='<svg class="flag" aria-hidden="true" viewBox="0 0 20 20"><path fill="currentColor" d="M3 1h2v18H3zm3 1h12l-3 4 3 4H6z"/></svg>';
let selected=2;
const buttons=party.map(({name},i)=>{
  const button=document.createElement('button');
  button.setAttribute('aria-controls','panel');
  button.setAttribute('aria-label',name+' 배낭');
  button.onclick=()=>show(selected===i?-1:i);
  $('party').append(button);
  return button;
});
function show(index){
  selected=index;
  buttons.forEach((button,i)=>button.setAttribute('aria-pressed',i===index));
  $('panel').hidden=index<0;
  if(index<0)return;
  const m=party[index];
  $('name').textContent=m.name;
  $('portrait').src=art+'Resources/Art/ForestCast/fp_'+m.face+'.png';
  $('range').innerHTML=flag+m.reach+'m';
  $('grid').innerHTML='<div class="cell"></div>'.repeat(16-m.width*m.height)+
    '<div class="item" style="grid-area:1 / 1 / span '+m.height+' / span '+m.width+'"><img alt="'+m.title+' '+m.width+'×'+m.height+'칸" src="'+art+'Items/'+m.weapon+'/'+m.weapon+'.png">'+flag+'</div>';
}
function compare(live){
  $('game').hidden=live;
  $('capture').hidden=!live;
  $('live').setAttribute('aria-pressed',live);
  $('draft').setAttribute('aria-pressed',!live);
  $('hint').textContent=live?'Unity에서 미라의 배낭을 연 장면입니다.':'아래 초상화를 누르면 장비가 보입니다. 같은 초상화를 다시 누르면 닫힙니다.';
}
function closeBag(){
  const button=buttons[selected];
  show(-1);
  button?.focus({preventScroll:true});
}
$('close').onclick=closeBag;
$('live').onclick=()=>compare(true);
$('draft').onclick=()=>compare(false);
$('expand').onclick=async()=>{
  if(document.fullscreenElement)await document.exitFullscreen();
  else if(document.fullscreenEnabled)await document.body.requestFullscreen();
  else document.body.classList.toggle('wide');
};
document.addEventListener('keydown',e=>{
  if(e.metaKey||e.altKey||e.ctrlKey||e.repeat)return;
  if(e.code==='KeyB')compare(!$('game').hidden);
  if(e.key==='Escape'&&document.body.classList.contains('wide'))document.body.classList.remove('wide');
  else if(e.key==='Escape'&&!$('game').hidden)closeBag();
  if(/^[1-4]$/.test(e.key)&&!$('game').hidden)buttons[Number(e.key)-1].click();
});
show(selected);
compare(location.hash==='#game');

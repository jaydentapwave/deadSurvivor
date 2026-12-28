'use strict';
const $=id=>document.getElementById(id);
const root='../../../Assets/Game/',res=root+'03.Resources/',cast=res+'Art/AIGenerated/Resources/Art/ForestCast/fp_';
const art=id=>cast+id+'.png',pad=n=>String(n).padStart(2,'0');
$('screenTotal').textContent=screens.length;
const groups=['준비','전투','성장','장비','지도','결과'];
const group=s=>s[2].endsWith('구역')?'전투':s[2];
const areas=(r)=>({left:r[2]+'%',top:r[3]+'%',width:r[4]+'%',height:r[5]+'%'});
const tags=['play','art','style'];
let index=2,filter='전체',locked=-1,markers=false,view='play',viewing=false;
function openImage(src,name,cycle=false){
 viewing=cycle;$('big').src=src;$('big').alt=name;$('caption').textContent=name;
 if(!$('viewer').open)$('viewer').showModal();
}
function highlight(n){
 for(const list of [$('parts'),$('regions')])Array.from(list.children).forEach((b,i)=>{
  b.classList.toggle('active',n===i);b.setAttribute('aria-pressed',i===locked);
 });
}
function paint(){
 const [id,title,section,brief,rows]=screens[index];
 $('frame').src=shot(id);$('frame').alt=title+' · '+brief;
 $('name').textContent=title;$('brief').textContent=brief;
 $('count').innerHTML='<b>'+pad(index+1)+'</b> / '+screens.length;
 $('parts').replaceChildren();$('regions').replaceChildren();locked=-1;
 rows.forEach((r,i)=>{
  for(const mark of [false,true]){
   const b=document.createElement('button');
   b.className=mark?'mark':'part';b.setAttribute('aria-label',r[0]+' · '+r[1]);
   b.innerHTML='<span class="num">'+(i+1)+'</span>'+(mark?'':'<span><b>'+r[0]+'</b><em>'+r[1]+'</em></span>');
   if(mark) Object.assign(b.style,areas(r));
   b.onpointerenter=e=>{if(e.pointerType==='mouse') highlight(i)};
   b.onpointerleave=()=>highlight(locked);
   b.onfocus=()=>highlight(i);b.onblur=()=>highlight(locked);
   b.onclick=e=>{e.stopPropagation();locked=locked===i?-1:i;highlight(locked)};
   $(mark?'regions':'parts').append(b);
  }
 });
 highlight(-1);
 if(filter!=='전체'&&group(screens[index])!==filter)filter='전체';
 updateStrip();
 if($('viewer').open&&viewing) openImage(shot(id),title,true);
}
function updateStrip(){
 Array.from($('filters').children).forEach(b=>b.setAttribute('aria-pressed',b.textContent===filter));
 Array.from($('strip').children).forEach((a,i)=>{
  a.hidden=filter!=='전체'&&group(screens[i])!==filter;
  if(i===index)a.setAttribute('aria-current','page');else a.removeAttribute('aria-current');
 });
}
function navigate(){
 let id=location.hash.slice(1);
 view=id==='art'||id==='style'?id:'play';
 let i=screens.findIndex(s=>s[0]===id);if(i!==-1)index=i;
 tags.forEach((t,j)=>{
  $(t).hidden=t!==view;
  const link=document.querySelectorAll('nav a')[j];
  if(view===t)link.setAttribute('aria-current','page');else link.removeAttribute('aria-current');
 });
 if(view==='play'){paint();$('playNav').href='#'+screens[index][0]}
 else if($('viewer').open)$('viewer').close();
 window.scrollTo(0,0);
}
function go(delta){location.hash=screens[(index+delta+screens.length)%screens.length][0]}
$('prev').onclick=()=>go(-1);$('next').onclick=()=>go(1);
$('markers').onclick=()=>{
 markers=!markers;$('markers').setAttribute('aria-pressed',markers);
 $('regions').classList.toggle('show',markers);
 locked=-1;highlight(-1)
};
$('expand').onclick=()=>openImage(shot(screens[index][0]),screens[index][1],true);
$('frame').onclick=()=>{if(locked>=0){locked=-1;highlight(-1)}else $('expand').click()};
$('close').onclick=()=>$('viewer').close();
$('viewer').onclick=e=>{if(e.target===$('viewer'))$('viewer').close()};
document.addEventListener('keydown',e=>{
 if(e.altKey||e.ctrlKey||e.metaKey||e.shiftKey||view!=='play')return;
 if(e.key==='ArrowLeft'||e.key==='ArrowRight'){e.preventDefault();go(e.key==='ArrowRight'?1:-1)}
 if(e.key==='Escape'&&!$('viewer').open){locked=-1;highlight(-1)}
});
$('strip').innerHTML=screens.map(([id,name],i)=>'<a class="thumb" href="#'+id+'"><img src="'+shot(id)+'" alt=""><span><small>'+pad(i+1)+'</small>'+name+'</span></a>').join('');
for(const label of ['전체',...groups]){
 const b=document.createElement('button');b.textContent=label;
 b.onclick=()=>{filter=label;updateStrip()};$('filters').append(b);
}
const crop=(id,x,y,w,h)=>'<div class="crop" style="aspect-ratio:'+w+'/'+h+'"><img alt="" src="'+shot(id)+'" style="width:'+192000/w+'%;left:'+(-100*x/w)+'%;top:'+(-100*y/h)+'%"></div>';
function example(label,id,...rect){
 return '<a href="#'+id+'">'+(rect.length?crop(id,...rect):'<img src="'+shot(id)+'" alt="">')+label+'</a>'
}
$('faces').innerHTML=example('전투 · 숲길 외형','battle',515,770,890,310)+example('분배 · 기존 외형','loot',515,305,890,310);
$('beforeafter').innerHTML=example('분배 전 · 전리품 3개','loot')+example('장착 후 · 전리품 2개','equip');
const maps=[['1구역 · 숲길',art('road')],...['B','A','C','D'].map((key,i)=>[['2구역','샛길','3구역','보스 구역'][i],res+'Resources/Art/H1/Windroad/'+key+'-plate.png'])];
function showMap(i){
 const [name,path]=maps[i];
 $('land').innerHTML='<button aria-label="'+name+' 크게 보기" style="display:block;width:100%"><img src="'+path+'" alt="'+name+' 배경"></button>';
 $('land').firstChild.onclick=()=>openImage(path,name);
 Array.from($('maps').children).forEach((b,k)=>{if(i===k)b.setAttribute('aria-current','true');else b.removeAttribute('aria-current')});
}
maps.forEach(([name,path],i)=>{
 const b=document.createElement('button');b.className='thumb';
 b.innerHTML='<img src="'+path+'" alt=""><span>'+name+'</span>';b.onclick=()=>showMap(i);$('maps').append(b)
});
showMap(0);
const party=[['porter','브루노','짐꾼 · 장검'],['guide','레나','안내인 · 단궁'],['gatherer','미라','채집가 · 화염 지팡이'],['courier','볼트','전령 · 치유 성물']];
const foes=[['marten','뿌리꼬리담비','슬라임 · 일반 외형'],['mantis','난초사마귀','슬라임 · 변형 외형'],['toad','갈대피리두꺼비','버섯 · 2, 3, 보스 구역'],['rail','낫부리뜸부기','멧돼지 · 2, 3, 보스 구역'],['pangolin','솔방울천산갑','가시 바위 · 샛길'],['chief','우두머리 멧돼지','보스 구역']];
const actor=([id,name,info])=>'<div class="actor">'+(id==='chief'?'<div class="boss"><img src="'+res+'Art/HD2D/DQAppliedCharacters/boar.png" alt="우두머리 멧돼지 원본"></div>':'<img src="'+art(id)+'" alt="'+name+'">')+'<h3>'+name+'</h3><p>'+info+'</p></div>';
$('party').innerHTML=party.map(actor).join('');$('foes').innerHTML=foes.map(actor).join('');
const palette=[['Ink','131A2C','배낭 안쪽'],['Slate','26324C','정보 패널'],['Tile','374766','빈칸과 보조 버튼'],['Teal','1A646D','선택한 대원'],['Mint','6DF6D2','체력과 선택 강조'],['Gold','FFC94F','보상과 주요 버튼'],['Cream','FFFAE9','기본 글자'],['Muted','C1D2E6','보조 설명'],['Coral','FF9B8F','포기와 경고']];
$('palette').innerHTML=palette.map(([name,color,use])=>'<div class="swatch"><i style="background:#'+color+'"></i><div><b>'+use+'</b><code>'+name+'　#'+color+'</code></div></div>').join('');
$('type').innerHTML=[['백팩 스쿼드','Jua','주아 · 제목','400'],['전투 시작','Line','LINE Seed KR Bold · 버튼','700'],['장비를 선택하세요','Line','LINE Seed KR Regular · 본문','400']].map(([sample,font,label,w])=>'<div class="type"><strong style="font-family:'+font+';font-weight:'+w+'">'+sample+'</strong><p class="sub">'+label+'</p></div>').join('');
$('samples').innerHTML=[
 ['전투 · 웨이브와 수집량','battle',0,0,512,209],['전투 · 구역과 적 수','battle',755,0,412,168],['전투 · 조작 버튼','battle',1420,0,500,204],
 ['전투 · 대원 카드','battle',553,748,816,332],['전리품 · 장착 버튼','detail',432,646,1056,431],['지도 · 이동과 포기','map',907,675,995,405]].map(a=>example(...a)).join('');
$('sources').innerHTML=[['전투 외형','Core/Resource/ForestCastArt'],['배경 연결','Features/Field/View/H1MeadowView'],['대원 표시','Features/Field/Presenter/WorldPresenter'],['전투 UI','Features/Run/View/UI_BattleHudView'],['개인 배낭','Features/Run/View/UI_PortraitInventoryView'],['전리품','Features/Shop/View/UI_ShopView.Loot'],['공통 색상','Core/Utils/CaravanUi'],['글꼴','UI/Utils/UiTypography']].map(([name,path])=>'<a href="'+root+'02.Scripts/'+path+'.cs">'+name+' ↗</a>').join('')+'<a href="'+res+'Resources/Data/Lab/classless_rules.json">원정 편성 ↗</a><a href="'+res+'Resources/Data/Monster/boar_chief.json">보스 ↗</a><a href="../../game/notes.md">원정 규칙 ↗</a>';
$('paper').innerHTML=screens.map(([id,name,section,brief,rows],i)=>'<article><h2>'+pad(i+1)+'　'+name+'　·　들판 1-1</h2><p>'+brief+'</p><div><img alt="'+name+'" src="'+shot(id)+'"><div>'+rows.map(([key,desc],j)=>'<p><b>'+(j+1)+'　'+key+'</b><br>'+desc+'</p>').join('')+'</div></div></article>').join('')+
 '<article><h2>구역별 배경과 전투 외형</h2><div class="cast">'+maps.map(([name,path])=>'<div><img alt="" src="'+path+'">'+name+'</div>').join('')+'</div><br><div class="cast">'+[...party,...foes].map(actor).join('')+'</div></article>'+
 '<article><h2>공통 UI 색상과 글꼴</h2><div id="printcolors">'+$('palette').innerHTML+'</div><br><div id="printfonts">'+$('type').innerHTML+'</div></article>';
document.addEventListener('click',e=>{
 const link=e.target.closest('a');
 if(link&&link.hash&&link.hash===location.hash){e.preventDefault();window.scrollTo(0,0)}
});
window.addEventListener('hashchange',navigate);navigate();

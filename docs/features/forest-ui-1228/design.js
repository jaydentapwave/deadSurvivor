'use strict';
const $=id=>document.getElementById(id);
const art='../../../Assets/Game/03.Resources/',gen=art+'Art/AIGenerated/',cast=gen+'Resources/Art/ForestCast/fp_';
const heroes=['porter','guide','gatherer','courier'],names=['브루노','레나','미라','볼트'],weapons=['sword','shortbow','firestaff','relic'];
const items={sword:['장검',1,3],shortbow:['단궁',1,3],firestaff:['화염 지팡이',1,4],relic:['치유 성물',2,2],pierce:['관통 화살촉',1,1]};
const plan={
 entry:['누구와 출발할까?','목적지 · 네 대원 · 무기 · 전투 시작','첫 출전 때 이동과 자동 공격 안내','반복 설명과 개발용 초기화','목적지와 출발 버튼은 이름으로 확인한다.','대원이나 전투 시작을 눌러 보세요.'],
 member:['다음 성장은 언제일까?','이름 · 레벨 · 경험치 · 장비','배운 패시브와 장비 효과','비어 있는 패시브 목록','공격 배율과 방어율은 기호만으로 혼동하기 쉽다.','닫기를 누르면 출정 준비로 돌아갑니다.'],
 battle:['누가 위험할까?','스테이지·구역, 초상화와 체력, 배속·정지','선택 시 HP, 체력 저하 시 느낌표','웨이브 · 처치 · 남은 적 · 전리품 · 범위 버튼','1-1과 1/5를 구별하도록 ‘구역’만 남긴다.','초상화는 배낭, ×1은 배속, Ⅱ는 일시정지입니다.'],
 bag:['누구의 장비를 보고 있나?','대원 이름 · 4×4 장착 상태 · 닫기','선택한 대원의 정확한 체력','장비별 설명과 편집 버튼','전투가 멈춘 것으로 오해하지 않도록 진행 상태를 알린다.','다른 초상화로 바꾸거나 같은 카드를 눌러 닫으세요.'],
 pause:['어떻게 전투로 돌아갈까?','현재 위치 · 계속하기 · 원정 포기','포기 직전에 잃는 항목 확인','누적 전투 통계 · 개발 도구','재개와 포기는 결과가 달라 동사를 쓴다.','포기는 두 번째 확인을 거칩니다.'],
 skill:['어떤 효과를 얻을까?','대상 · 효과 이름 · 발동 조건과 수치 · 연계 무기','강화 시 현재 값과 다음 값 비교','세 카드에 반복되는 추첨 안내','방패 그림으로 발동 조건과 지속 시점을 알 수 없다.','카드를 누르면 선택한 효과를 확인하고 분배로 이동합니다.'],
 loot:['어느 배낭에 들어갈까?','빈칸 · 대상 초상화 · 장비 이름과 남은 수','선택 시 점유 칸과 효과, 배치 불가 사유','모든 대원의 레벨과 능력치 반복','비슷한 무기는 이름으로, 분배 종료는 행동으로 표시한다.','장비와 대원을 순서에 상관없이 골라 보세요.'],
 detail:['장착하면 무엇이 바뀔까?','대상 · 점유 크기 · 효과 · 장착 결과','합성 가능할 때 합성 결과','네 명의 수치 목록 · 변하지 않는 능력치','선두 사거리와 새 무기의 사거리는 별개다.','대원 초상화를 누르면 장착할 대상과 미리 채운 칸이 바뀝니다.'],
 equip:['무엇이 바뀌었나?','장착된 위치 · 남은 장비와 수량','바뀐 대원의 새 무기와 사거리','이전 장착 안내와 변동 없는 수치','증가량이나 새 선두를 짧게 알려 준다.','분배 마치기를 누르면 남은 장비 수를 확인할 수 있습니다.'],
 confirm:['무엇을 잃게 될까?','포기할 수량 · 유지되는 장비 · 두 선택지','전리품이 남았을 때만 확인','일반적인 예·아니요 버튼','아이콘이나 색만으로 포기할 대상을 구분할 수 없다.','분배로 돌아가면 장비와 수량이 유지됩니다.'],
 map:['다음 구역은 어디일까?','현재 위치 · 갈 수 있는 길 · 위험 · 출발과 포기','잠긴 구역의 해금 조건','모든 칸의 상태 문장과 웨이브 수','사격과 돌진은 출발 전에 알아야 할 위험이다.','잠긴 길을 누르면 조건이 보입니다. 출발을 누르면 2구역으로 이동합니다.'],
 zone2:['밝은 배경에서도 잘 보일까?','구역 · 배속 · 일시정지 · 대원별 체력','피해와 위협이 있을 때 전장에 예고','전투 집계와 첫 조작 안내 반복','1구역과 같은 위치에 구역 번호를 둔다.','밝은 전장에서 체력과 경고 표시를 비교해 보세요.'],
 result:['무엇을 얻었을까?','결과 · 완료 구역 · 성장 · 보상 · 복귀','상세 기록에서 처치 수와 시간','보상 없는 항목과 중복 통계','획득한 재화와 경험치의 단위를 구분한다.','상세 기록을 누르면 시간과 처치 수를 확인할 수 있습니다.']
};
const paths={
 pause:'M7 5v14M17 5v14',play:'M6 4l13 8-13 8z',close:'M5 5l14 14M19 5L5 19',fast:'M2 5l9 7-9 7zM13 5l9 7-9 7z',
 bag:'M8 6V4q0-2 2-2h4q2 0 2 2v2M5 21h14q2 0 2-3v-6q0-6-6-6H9q-6 0-6 6v6q0 3 2 3zM7 21v-6h10v6M9 10h6',
 ok:'M4 12l5 5L20 6',lock:'M7 10V7a5 5 0 0 1 10 0v3M5 10h14v11H5zM12 14v3',arrow:'M3 12h17M13 5l7 7-7 7',
 heart:'M12 20 4 12C-3 5 7 0 12 7 17 0 27 5 20 12Z',flag:'M5 22V3m0 1 14-1-3 5 3 5-14 1',warn:'m12 2 10 18H2zM12 8v5m0 3v.1',diamond:'M12 2 21 10 12 22 3 10zM3 10h18M12 2l-4 8 4 12 4-12z'
};
const icon=k=>'<svg aria-hidden="true" viewBox="0 0 24 24" class="ico '+k+'"><path d="'+paths[k]+'"/></svg>';
const sprite=(id,alt,cls='')=>'<img class="'+cls+'" alt="'+alt+'" src="'+cast+id+'.png">';
const face=i=>sprite(heroes[i],names[i],'face');
const item=k=>'<img class="item" alt="'+items[k][0]+'" src="'+gen+'Items/'+k+'/'+k+'.png">';
const btn=(act,label,cls='',aria='')=>'<button data-act="'+act+'" class="'+cls+'" '+(aria?'aria-label="'+aria+'" title="'+aria+'"':'')+'>'+label+'</button>';
const pic=(act,k,label)=>btn(act,icon(k),'square',label);
const frame=(content,cls='')=>'<div class="panel '+cls+'">'+content+'</div>';
const target=id=>screens.find(s=>s[0]===id);
const slots=()=>Array.from({length:16},()=>'<i></i>').join('');
const byHero=(arr)=>names.map((name,i)=>arr(i,name)).join('');
let earlyExit=false,passive='연속 공격';
const skin={
 entry:['출정 준비','전투에서 만나는 네 대원을 출정 카드에도 그대로 표시합니다.','황동색 전투 시작 버튼을 가장 밝게 하고 관리 버튼은 아래로 분리했습니다.'],
 member:['대원 정보','출정 화면의 나뭇잎 모서리와 짙은 바탕을 이어 씁니다.','장비와 패시브를 확인하고 돌아가는 흐름은 그대로입니다.'],
 battle:['시선을 전장에','상단에는 현재 스테이지와 구역, 배속과 일시정지만 남겼습니다.','아래쪽 네 장의 카드는 초상과 체력, 무기 상태를 보여 줍니다.'],
 bag:['전투 중 배낭','개인 배낭을 열어도 전장이 보이도록 오른쪽에 작게 붙였습니다.','배치 변경은 전리품 분배 화면에서 합니다.'],
 pause:['일시정지','재개 버튼은 일시정지와 같은 자리에 있습니다.','중앙의 테스트 도구는 에디터 전용입니다.'],
 skill:['패시브 선택','숲길을 어둡게 깔고 세 카드의 제목을 같은 높이에서 비교합니다.','리본에 다음 단계를 표시하고 효과 수치에 그림과 같은 색을 입혔습니다. 아래에는 연계 무기를 표시합니다.'],
 loot:['전리품 분배','전장과 같은 대원을 중앙에 세우고 양옆 배낭에 같은 얼굴을 붙였습니다.','선택한 대원은 잎색, 빈칸은 어두운 흙색으로 표시합니다.'],
 detail:['장비 상세','무기와 설명을 한 판 안에 모으고 양옆 배낭을 유지했습니다.','실행 버튼과 선택한 대원의 색을 구분했습니다.'],
 equip:['장착 후','이동한 장비의 점유 칸과 남은 전리품을 같은 화면에서 확인합니다.','배낭은 4×4 고정 방향을 유지합니다.'],
 confirm:['남은 전리품','확인 창을 띄우는 동안 뒤의 장비를 어둡게 처리합니다.','포기로 잃는 수량과 이미 받은 장비를 구분합니다.'],
 map:['다음 구역','선택한 구역은 밝은 테두리와 초록색으로 표시합니다.','하단에서 대원 체력을 확인한 다음 출발하거나 원정을 포기합니다.'],
 zone2:['개울 돌다리','밝은 지형에서도 짙은 바탕이 구역 표시와 초상을 받쳐 줍니다.','구역이 바뀌어도 조작 버튼은 같은 자리에 있습니다.'],
 result:['원정 기록','최종 기록과 보상을 짙은 판에 모았습니다.','다음 행동은 출정 화면과 같은 황동색 버튼으로 표시합니다.']
};
let id='battle',old='live',who=0,zone=1,speed=1,risk=false,ask=false,record=false,msg='',pick='shortbow',learned='',returnTo='battle',via='loot',inventory,remaining,change='';
function initial(key){
 earlyExit=false;passive='연속 공격';
 who=key==='bag'?2:0;zone=key==='zone2'?2:1;
 speed=1;risk=false;ask=false;record=false;msg='';pick='shortbow';learned='';returnTo='battle';via='loot';change='';
 inventory=weapons.map(k=>[k]);remaining=['relic','shortbow','pierce'];
 if(key==='equip'){inventory=[['shortbow'],['shortbow','sword'],['firestaff'],['relic']];remaining=['relic','pierce'];change='브루노 · 선두 2.5m → 8m　 레나 · 장검 추가'}
}
// 무회전 4×4. 배치 예시는 왼쪽 위부터 가로 방향으로 빈자리를 찾는다.
function layout(i,preview=false){
 const used=new Set(), cells=[];
 const list=preview?[...inventory[i],pick]:inventory[i];
 for(const k of list){
  const [,w,h]=items[k];let placed=false;
  for(let pos=0;pos<16&&!placed;pos++){
   const x=pos%4,y=Math.floor(pos/4);
   if(x+w>4||y+h>4)continue;
   const indices=Array.from({length:w*h},(_,n)=>pos+n%w+4*Math.floor(n/w));
   if(indices.some(n=>used.has(n)))continue;
   indices.forEach(n=>used.add(n));cells.push({k,x:x+1,y:y+1,w,h});placed=true;
  }
  if(!placed)return null;
 }
 return cells
}
function grid(i,preview=false){
 const cells=layout(i,preview)||layout(i);
 return '<div class="grid4">'+slots()+cells.map(({k,x,y,w,h},j)=>
 '<span class="gear '+(preview&&j===inventory[i].length?'ghost':'')+'" style="grid-area:'+y+'/'+x+'/span '+h+'/span '+w+'">'+item(k)+'</span>'
 ).join('')+'</div>'
}
const hp=i=>risk&&i===0?24:100;
function field(){
 const foes=zone===1?['marten','mantis','marten']:['rail','toad','mantis'];
 return '<div class="actors">'+byHero(i=>sprite(heroes[i],names[i],'body h'+i))+
 foes.map((k,i)=>'<div class="foe e'+i+'">'+sprite(k,'적')+'</div>').join('')+
 (risk&&zone===2?'<div class="warning">'+icon('warn')+'<i></i></div>':'')+'</div>'
}
function battle(){
 const opened=id==='bag',paused=id==='pause';
 const head=frame('<span>1-1</span><i></i>구역 '+zone+'/5','location')+
 '<div class="buttons">'+btn('speed',icon('fast')+' ×'+speed,'square speed','배속 전환')+pic('pause','pause','일시정지')+'</div>';
 const deck='<div class="deck">'+byHero((i,n)=>{
 const selected=opened&&who===i,hit=risk&&i===0,total=zone===2&&i<2?209:190;
 return btn('person'+i,face(i)+'<span class="kit">'+item(weapons[i])+'</span><span class="satchel">'+icon('bag')+'</span>'+
 (selected||hit?'<span class="number">'+(hit?Math.round(total*.24):total)+'/'+total+'</span>':'')+
 (hit?'<b class="alert">!</b>':'')+'<i class="life"><i style="width:'+hp(i)+'%"></i></i>','portrait '+(selected?'chosen ':'')+(hit?'hurt':''),n+' 배낭')})+'</div>';
 const pouch=opened?frame('<header>'+names[who]+' 배낭'+pic('closebag','close','배낭 닫기')+'</header>'+grid(who)+'<small>전투 진행 중</small>','pouch'):'';
 return field()+head+deck+pouch+(paused?'<div class="veil"></div>'+frame('<h2>일시정지</h2>'+btn('resume',icon('play')+'계속하기','primary')+btn('abandon','원정 포기','link danger'),'modal pausebox'):'')
}
function lobby(){
 if(id==='member')return frame(pic('entry','close','돌아가기')+face(who)+'<h2>'+names[who]+' <small>Lv.1</small></h2><p>경험치 '+[45,30,15,0][who]+'/60　·　다음 패시브 Lv.'+[2,3,4,5][who]+'</p><p>체력 190　 공격 ×1　 방어 5%</p><div class="currentWeapon">'+item(weapons[who])+items[weapons[who]][0]+'</div>','modal member');
 return '<div class="headingGame">들판 1-1</div><div class="party">'+byHero((i,n)=>btn('member'+i,face(i)+'<b>'+n+'</b><small>Lv.1</small>'+item(weapons[i]),'slab'))+'</div>'+btn('battle','전투 시작 '+icon('arrow'),'primary bottom')
}
const skills=[['연속 공격','기본 공격 4회 적중마다','추가 피해 12','투척 단검','bruno'],['묵직한 일격','기본 공격 피해 +8%','기본 간격 1.2초 이상이면 +24%','전투 도끼','lena'],['보호 본능','시작 시와 8초마다','최대 HP의 8% 보호막','장검','bolt']];
function passives(){
 return '<div class="headingGame">'+face(0)+' 브루노 · 패시브 선택</div><div class="choices">'+skills.map(([n,a,b,w,k],i)=>btn('skill'+i,'<i class="power" style="background-image:url('+gen+'Resources/PassiveIcons/passives_'+k+'.png)"></i><b>'+n+' Ⅰ</b><span>'+a+'</span><strong>'+b+'</strong><small>'+w+'</small>','slab')).join('')+'</div><p class="explain">다음 구역에서 선택한 카드의 연계 무기 추첨 가중치가 2배가 됩니다.</p>'
}
function personal(i,preview=false){
 return btn('select'+i,'<span class="baghead">'+face(i)+names[i]+(who===i?icon('ok'):'')+'</span>'+grid(i,preview),'slab personal '+(who===i?'chosen ':'')+'b'+i,names[i]+' 배낭 선택')
}
function detail(){
 const [n,w,h]=items[pick];
 const first=inventory[who][0],reach={sword:2.5,shortbow:8,firestaff:7,relic:6};
 let info=pick==='shortbow'?'먼 적 우선 · 위력 '+(who<2?'9.45':'9')+'<br>0.7초마다 공격 · 사거리 8m':pick==='relic'?'부상자 치유 · 1.5초마다<br>사거리 6m':'공격력 +5%<br>인접한 투사체 무기 관통 +1';
 return frame(pic('cancel','close','닫기')+item(pick)+'<h3>'+n+' <small>일반 · '+w+'×'+h+'칸</small></h3><p>'+info+'</p><div class="focusline">선두 '+items[first][0]+' 유지 · '+reach[first]+'m</div>'+(layout(who,true)?btn('take',names[who]+'에게 장착','primary'):'<p>빈칸이 부족합니다. 다른 대원을 선택하세요.</p>'),'detail')
}
function loot(){
 const isDetail=id==='detail';
 const bags=byHero(i=>personal(i,isDetail&&who===i));
 const tray=frame('<header>전리품 '+remaining.length+'개 '+btn('finish','분배 마치기 '+icon('arrow'),'link')+'</header><div class="drops">'+remaining.map(k=>btn('pick-'+k,item(k)+'<small>'+items[k][0]+'</small>','drop')).join('')+'</div>','tray');
 const content='<div class="squad">'+byHero(i=>sprite(heroes[i],names[i]))+'</div>'+(change||learned?'<div class="change">'+(change||learned)+'</div>':'')+tray;
 return bags+(isDetail?detail():content)+(id==='confirm'?'<div class="veil"></div>'+frame('<h3>남은 전리품 '+remaining.length+'개를 포기할까요?</h3><p>이미 받은 장비는 유지됩니다.</p><div class="split">'+btn('cancel','분배로 돌아가기','light')+btn('map',remaining.length+'개 포기','danger solid')+'</div>','modal confirm'):'')
}
function route(){
 return '<div class="headingGame">들판 1-1</div><div class="road"><i></i>'+['1','2','3','보스'].map((n,i)=>btn('route'+i,(i===0?icon('ok'):i===1?icon('flag'):icon('lock'))+' '+n,'square way '+(i===1?'chosen':''))).join('')+btn('route4',icon('lock')+' 샛길','square branch')+'</div>'+frame('<b>'+(msg||'2구역　·　사격과 돌진 주의')+'</b><div class="teamhp">'+byHero((i,n)=>face(i)+'<i class="life"><i style="width:'+([98,97,100,100][i])+'%"></i></i>')+'</div><div class="split">'+btn('abandon','원정 포기','link danger')+btn('zone2','출발 '+icon('arrow'),'primary')+'</div>','routebox')
}
function end(){
 if(earlyExit)return frame('<h2>원정 포기</h2><p>완료한 구역이 없습니다.</p><p>구역 완료 보상 없음</p>'+btn('entry','원정 준비로','primary'),'modal end');
 return frame('<h2>원정 포기</h2><p>1구역 완료</p><div class="rewards">'+icon('diamond')+'영혼석 +39　 경험치 +30</div><p>'+passive+' Ⅰ 습득</p>'+btn('record',record?'기록 접기':'상세 기록','link')+(record?'<small>처치 21 · 쓰러짐 0 · 전투 2분 3초</small>':'')+btn('entry','원정 준비로','primary'),'modal end')
}
function navigate(key,independent=true){
 if(independent) initial(key);
 id=key;ask=false;msg='';history.replaceState(null,'','#'+key);paint()
}
function paint(){
 const [key,title]=target(id);
 const [q,keep,later,cut,why,hint]=plan[id];
 $('title').textContent=title;$('count').textContent=String(screens.indexOf(target(id))+1).padStart(2,'0')+' / '+screens.length;
 $('legend').textContent=old?'숲길 UI · 변경 내용':'정보 우선순위';
 $('question').textContent=old?skin[id][0]:q;
 $('notes').innerHTML=old?['화면 구성','표시 기준'].map((s,i)=>'<section><b>'+s+'</b><p>'+skin[id][i+1]+'</p></section>').join(''):['항상 표시','필요할 때','빼는 정보','글자가 필요한 이유'].map((t,i)=>'<section><b>'+t+'</b><p>'+[keep,later,cut,why][i]+'</p></section>').join('');
 $('live').setAttribute('aria-pressed',old==='live');$('old').setAttribute('aria-pressed',old===true);$('fresh').setAttribute('aria-pressed',!old);
 $('hint').textContent=old==='live'?'숲길 UI 적용 후 · Unity 1920 × 1080':old?'변경 전 Unity 캡처 · 1920 × 1080':hint;
 if(earlyExit&&!old)$('hint').textContent='첫 구역을 마치기 전에 포기한 예시입니다.';
 $('reset').hidden=old;
 const inBattle=['battle','zone2','pause','bag'].includes(id);
 const src=id==='entry'||id==='member'?art+'Resources/Art/H1/Caravan.png':zone===2&&inBattle?cast+'road_brook.png':cast+'road.png';
 const stage=$('stage');
 stage.className=(inBattle?'combat ':'dim ')+'scene-'+id+(old?' original':'');
 stage.style.backgroundImage='url("'+src+'")';
 stage.innerHTML=old==='live'?'<img class="full" src="frames/forest/'+(key==='skill'?'skill-effects':['entry','member','bag','loot','detail','equip','confirm','map','zone2','pause','result'].includes(key)?key+'-v2':key)+'.png" alt="게임 적용 · '+title+'">':old?'<img class="full" src="'+(key==='battle'?'frames/battle-live.png':shot(key))+'" alt="변경 전 '+title+'">':
 (inBattle?battle():['entry','member'].includes(id)?lobby():id==='skill'?passives():id==='map'?route():id==='result'?end():loot())+
 (ask?'<div class="veil ask"></div>'+frame('<h3>원정을 포기할까요?</h3><p>'+(id==='map'?'원정을 마칩니다. 완료한 구역의 보상은 유지됩니다.':'이번 구역 전리품은 잃고 처치 영혼석은 절반만 받습니다.<br>완료한 구역의 보상은 유지됩니다.')+'</p><div class="split">'+btn('no','돌아가기','light')+btn('quit','원정 포기','solid danger')+'</div>','modal confirm askDialog'):'');
 const modal=stage.querySelector('.askDialog')||stage.querySelector('.confirm,.pausebox');
 if(modal)Array.from(stage.children).forEach(el=>{if(el!==modal)el.inert=true});
 $('status').hidden=!inBattle||old||id==='pause';$('danger').setAttribute('aria-pressed',risk);
 $('danger').textContent=risk?'평상시 보기':'위험 상황 보기';
 document.querySelectorAll('[data-screen]').forEach(b=>b.setAttribute('aria-pressed',b.dataset.screen===id));
}
function act(a){
 const num=Number(a.slice(-1));
 if(a==='speed')speed=speed===1?2:1;
 else if(a==='abandon')ask=true;
 else if(a==='no')ask=false;
 else if(a==='quit'){earlyExit=zone===1&&id==='pause';return navigate('result',false)}
 else if(a==='pause'){returnTo=id;return navigate('pause',false)}
 else if(a==='resume')return navigate(returnTo,false);
 else if(a==='closebag'||a==='person'+who&&id==='bag')return navigate(zone===1?'battle':'zone2',false);
 else if(/^person\d$/.test(a)){who=num;return navigate('bag',false)}
 else if(/^member\d$/.test(a)){who=num;return navigate('member',false)}
 else if(/^select\d$/.test(a))who=num;
 else if(/^route\d$/.test(a))msg=['1구역 완료','2구역　·　사격과 돌진 주의','2구역을 마치면 열립니다','3구역을 마치면 열립니다','2구역을 마치면 열립니다'][num];
 else if(/^skill\d$/.test(a)){passive=skills[num][0];learned='브루노 · '+passive+' Ⅰ 습득';return navigate('loot',false)}
 else if(a.startsWith('pick-')){pick=a.slice(5);via=id;return navigate('detail',false)}
 else if(a==='take'){
  inventory[who].push(pick);remaining=remaining.filter(k=>k!==pick);
  change=names[who]+' · '+items[pick][0]+' 장착';return navigate('equip',false)
 }
 else if(a==='cancel')return navigate(via,false);
 else if(a==='finish'){via=id;return navigate(remaining.length?'confirm':'map',false)}
 else if(['map','zone2'].includes(a)){
  if(a==='zone2'){zone=2;who=0}
  return navigate(a,false)
 }
 else if(target(a))return navigate(a);
 paint()
}
const format=[
 [icon('pause')+icon('close')+icon('ok'),'아이콘만','일시정지 · 닫기 · 선택됨','익숙한 동작과 상태만 맡긴다. 버튼에는 읽을 수 있는 이름을 제공한다.'],
 [icon('fast')+' ×2　'+icon('heart')+' 46/190','아이콘과 숫자','배속 · 선택한 대원의 HP','크기와 비율이 판단을 바꾸는 순간에만 정확한 값을 보여 준다.'],
 [icon('arrow')+' 출발','아이콘과 단어','출발 · 분배 마치기','화살표만으로는 다음에 일어날 행동을 알기 어려워 동사를 붙인다.'],
 ['3개 포기','짧은 문장','손실 확인 · 효과 발동 조건','대상, 수량, 유지되는 항목을 적는다. 아이콘을 외워야 하는 선택을 피한다.']
];
$('modes').innerHTML=format.map(([eg,n,ex,why])=>'<article><div>'+eg+'</div><b>'+n+'</b><strong>'+ex+'</strong><p>'+why+'</p></article>').join('');
$('picker').innerHTML=screens.map(([key,t],i)=>'<button data-screen="'+key+'"><span>'+String(i+1).padStart(2,'0')+'</span>'+t+'</button>').join('');
$('matrix').innerHTML=screens.map(([key,t])=>'<tr><th scope="row"><button data-screen="'+key+'">'+t+' ↗</button></th>'+plan[key].slice(1,5).map((s,i)=>'<td data-label="'+['상시','조건부','제외','텍스트'][i]+'">'+s+'</td>').join('')+'</tr>').join('');
$('hint').insertAdjacentHTML('afterend','<span id="status"><button id="danger">위험 상황 보기</button></span>');
const cycle=n=>{
 navigate(screens[(screens.indexOf(target(id))+n+screens.length)%screens.length][0]);
};
$('prev').onclick=()=>cycle(-1);$('next').onclick=()=>cycle(1);
$('live').onclick=()=>{old='live';paint()};$('fresh').onclick=()=>{old=false;paint()};$('old').onclick=()=>{old=true;paint()};
$('danger').onclick=()=>{risk=!risk;paint()};
$('reset').onclick=()=>navigate(id);
$('wide').onclick=()=>{document.body.classList.toggle('wide');$('preview').scrollIntoView()};
document.addEventListener('click',e=>{
 const button=e.target.closest('button');if(!button)return;
 if(button.dataset.screen){if(button.closest('table'))old=false;navigate(button.dataset.screen);if(button.closest('table')||innerWidth<900)$('preview').scrollIntoView()}
 if(button.dataset.act)act(button.dataset.act)
});
window.addEventListener('keydown',e=>{
 if(e.altKey||e.ctrlKey||e.metaKey)return;
 if(e.key==='Escape'){
  if(ask)act('no');else if(old) $('fresh').click();
  else if(document.body.classList.contains('wide'))$('wide').click();
  else if(['bag','pause','member','detail','confirm'].includes(id))act(({bag:'closebag',pause:'resume',member:'entry',detail:'cancel',confirm:'cancel'})[id])
 }
 if(e.key==='ArrowRight'||e.key==='ArrowLeft')cycle(e.key==='ArrowRight'?1:-1)
});
function readHash(){
 const hash=location.hash.slice(1);
 if(target(hash))navigate(hash);
 else {paint();if(['rules','refs','preview'].includes(hash))$(hash).scrollIntoView()}
}
window.onhashchange=readHash;initial(id);readHash()

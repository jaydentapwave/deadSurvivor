'use strict';
const pages = {
 battle:['전투','네 대원의 상태를 한 줄로 읽기','구역명과 버튼 두 개, 대원 카드 네 개에 모두 금색 테두리가 있습니다. 전투 중에도 일곱 곳이 동시에 눈에 띕니다.','구역명 양끝이 숲에 스며들게 하고, 하단은 한 줄의 그늘 위에 초상·체력·무기를 놓습니다. 체력은 얇은 청록색 막대로 표시합니다.','스테이지와 구역, 배속과 정지, 네 대원의 조작 위치','개별 테두리를 지워도 어느 대원의 초상을 눌러야 하는지 바로 보이나요? 경계가 흐리면 초상 사이에만 짧은 세로선을 두는 안을 권합니다.'],
 skill:['패시브 선택','그림과 효과를 먼저 비교하기','연속 공격과 보호 본능에 모두 방패가 보입니다. 무기 추첨 설명이 실제 효과보다 먼저 읽히고, 첫 카드의 피해량 12가 혼자 다음 줄로 밀립니다.','연속 공격은 두 줄의 궤적, 묵직한 일격은 망치, 보호 본능은 방패로 구분합니다. 이름 바로 아래에 발동 조건과 효과를 놓고 무기 추첨은 가는 선 아래에 둡니다.','선택지 세 개와 단계, 효과 수치, 다음 구역 무기 추첨 가중치','제목을 가려도 공격과 방어를 구별할 수 있나요? 세 그림의 크기와 빛을 먼저 정한 뒤 나머지 패시브로 확장합니다.'],
 loot:['전리품 분배','받을 대원과 빈칸을 함께 찾기','배낭 네 개의 테두리와 바닥 무늬가 장비만큼 밝습니다. 선택한 대원과 빈 공간을 찾으려면 화면 양쪽을 번갈아 보게 됩니다.','선택한 배낭의 제목과 바탕만 청록색으로 밝힙니다. 빈칸은 어둡게 두고 장비가 차지한 칸의 윤곽을 살립니다. 받을 물건은 아래에 모읍니다.','대원별 4×4 배낭과 중앙의 대원 배치, 고정된 아이템 방향','브루노가 선택된 상태와 단궁이 들어갈 세로 세 칸이 바로 보이나요? 색 차이가 약하면 선택한 초상 옆에도 작은 표식을 붙입니다.'],
 entry:['출정 준비','전투 시작을 먼저 보이기','네 대원과 원정 준비 칸이 비슷한 굵기로 둘러싸여 있습니다.','출정 대원과 원정 준비를 반투명 남색 판으로 나누고 전투 시작 버튼은 넓은 금빛 면으로 남깁니다.','대원과 시작 장비, 확인이 필요한 초기화 동작','전투 시작이 먼저 보이고 초기화 버튼과 혼동되지 않나요?'],
 member:['대원 정보','대원 이름과 성장 정보 연결하기','초상과 능력치, 장비와 패시브를 나누는 테두리가 여러 겹입니다.','이름과 레벨은 한 줄로 묶고 장착 장비와 습득 패시브는 같은 높이의 두 열로 둡니다.','경험치와 다음 패시브 레벨, 장비와 패시브 목록','패시브가 없는 상태와 장비가 있는 상태가 구분되나요?'],
 bag:['전투 중 배낭','어느 대원의 배낭인지 표시하기','선택된 미라와 오른쪽 배낭 제목 사이가 멀고, 네 카드에 비슷한 밝기의 선이 반복됩니다.','미라의 초상에만 작은 양쪽 화살표와 빛을 둡니다. 배낭 제목에는 이름을 유지해 선택 대상을 다시 확인하게 합니다.','배낭 위치와 화염 지팡이의 세로 배치, 전투 중 열람','배낭 제목을 읽기 전에도 미라가 선택된 것을 알 수 있나요?'],
 detail:['장비 상세','장착 전후의 차이를 찾기','단궁의 이름과 등급이 본문에 묻히고 대원 네 명의 숫자가 무엇을 뜻하는지 적혀 있지 않습니다.','아이콘·이름·등급을 제목으로 올립니다. 대원별 위력은 두 줄로 묶고 사거리와 간격에는 단위를 붙입니다. 장착 후 추가할 무기는 더하기 기호로 구분합니다.','실제 장비 수치와 선두 거리, 장착 대상과 확정 버튼','단궁의 사거리 8m와 브루노의 선두 거리 2.5m가 서로 다른 값이라는 점이 보이나요?'],
 equip:['장착 후 배치','옮긴 장비의 새 위치 찾기','두 대원의 배낭을 비교할 때 바탕과 장비의 명암이 비슷합니다.','빈칸은 낮은 명도로 유지하고 장검과 단궁의 외곽을 밝게 둡니다. 중앙 대원이 든 무기도 함께 비교합니다.','대원 간 이동과 남은 전리품 수','브루노가 단궁을 받고 레나가 장검을 받은 결과를 구분할 수 있나요?'],
 confirm:['미분배 확인','포기할 수량을 한 번 더 확인하기','배경의 장비와 확인 창이 같은 계열이라 실수로 누르기 쉬운 동작이 묻힙니다.','배경을 어둡게 누르고 포기 버튼에만 산호색과 수량을 함께 씁니다. 취소하면 분배로 돌아갑니다.','이미 받은 장비 유지와 남은 물건만 포기하는 규칙','두 개를 포기해도 받은 장비는 남는다는 점이 명확한가요?'],
 map:['구역 지도','현재 위치와 다음 목적지 나누기','같은 구역 표시가 반복되고 열림과 잠김을 글자로 확인해야 합니다.','구역 번호를 붙이고 현재 위치는 청록 글씨, 선택한 곳은 금빛 테두리로 표시합니다. 잠긴 곳의 밝기는 낮추고 미리 보기에는 적 종류와 다음 성장 정보를 남깁니다.','경로와 해금 조건, 대원 체력, 출발과 포기','현재 있는 1구역과 출발할 2구역을 한눈에 구분할 수 있나요?'],
 zone2:['개울 돌다리','밝은 배경에서도 선택을 유지하기','어두운 숲에서 보이던 하단 정보가 밝은 길 위에서는 배경과 섞일 수 있습니다.','숲과 같은 그늘을 하단에 두고 선택한 레나의 양쪽에 표식을 둡니다. 오른쪽 배낭에서 단궁과 장검을 확인합니다.','전투 화면의 조작 위치와 배낭 열람 방식','빛이 드는 구역에서도 체력 숫자와 초상 사이의 경계가 명확한가요?'],
 pause:['일시정지','재개와 포기 구분하기','상단의 포기와 재개가 비슷한 테두리 안에 있습니다.','재개는 기존 정지 버튼 자리에 두고 포기만 산호색 글씨로 구분합니다. 중앙의 테스트 도구는 에디터 전용입니다.','재개 위치와 포기 확인 절차','배낭을 연 상태에서도 재개 버튼을 바로 찾을 수 있나요?'],
 result:['원정 결과','전투 기록과 보상을 분리하기','결과 화면 안에서 기록, 보상, 습득 효과의 우선순위가 비슷합니다.','대원 아래에 결과를 놓고 기록과 보상을 가는 선과 글자색으로 구분합니다. 다음 행동은 출정 준비와 같은 금빛으로 남깁니다.','처치 수와 시간은 정산에 표시하고 획득한 보상과 선택한 패시브를 유지','원정을 포기한 경우에도 얻은 보상과 다음 행동이 분명한가요?']
};
const $=id=>document.getElementById(id);
const order=Object.keys(pages);
const captions={forest:'현재 게임',moon:'제안 시안 · 미적용'};
const url=(type,key)=>'frames/'+type+'/'+key+'.png';
let key='battle',mode='moon',zoomMode='moon';
for (const [i,k] of order.entries()){
 const option=new Option((i<3?'우선 검토':'확장 예시')+'　·　'+pages[k][0],k);
 $('scenes').add(option);
}
function render(){
 key=Object.hasOwn(pages,location.hash.slice(1))?location.hash.slice(1):'battle';
 const [title,head,why,change,keep,check]=pages[key];
 $('scenes').value=key;
 $('heading').textContent=head;
 $('why').textContent=why;$('change').textContent=change;
 $('keep').textContent='유지할 요소　'+keep;
 $('check').textContent=check;
 $('original').href='live.html#'+key;
 document.querySelectorAll('[data-go]').forEach(b=>b.setAttribute('aria-pressed',String(b.dataset.go===key)));
 document.querySelectorAll('[data-mode]').forEach(b=>b.setAttribute('aria-pressed',String(b.dataset.mode===mode)));
 document.body.classList.toggle('pair',mode==='both');
 $('stage').replaceChildren();
 for (const type of mode==='both'?['forest','moon']:[mode]){
  const figure=document.createElement('figure');
  figure.innerHTML='<button class="shot"><img></button><figcaption><b></b><span></span></figcaption>';
  const img=figure.querySelector('img');
  img.src=url(type,key);img.alt=title+' · '+captions[type]+' 확대';
  figure.querySelector('b').textContent=captions[type];
  figure.querySelector('span').textContent=title+'　·　1920 × 1080';
  figure.querySelector('button').onclick=()=>openZoom(type);
  $('stage').append(figure);
 }
 $('next').textContent='다음　'+pages[step(1)][0]+'　→';
 if($('viewer').open)showZoom();
}
function step(n){return order[(order.indexOf(key)+n+order.length)%order.length]}
function go(k){history.replaceState(null,'','#'+k);render()}
function showZoom(){
 $('large').src=url(zoomMode,key);$('large').alt=pages[key][0]+' · '+captions[zoomMode];$('caption').textContent=$('large').alt;
 $('toggle').textContent=zoomMode==='moon'?'현재 게임 보기':'시안 보기';
}
function openZoom(type){zoomMode=type;showZoom();$('viewer').showModal()}
function flip(){
 if($('viewer').open){zoomMode=zoomMode==='moon'?'forest':'moon';showZoom()}
 else{mode=mode==='moon'?'forest':'moon';render()}
}
$('scenes').onchange=e=>go(e.target.value);
$('next').onclick=()=>go(step(1));
$('zoom').onclick=()=>openZoom(mode==='forest'?'forest':'moon');
$('toggle').onclick=flip;$('close').onclick=$('large').onclick=()=>$('viewer').close();
document.querySelectorAll('[data-go]').forEach(b=>b.onclick=()=>go(b.dataset.go));
document.querySelectorAll('[data-mode]').forEach(b=>b.onclick=()=>{mode=b.dataset.mode;render()});
addEventListener('hashchange',render);
addEventListener('keydown',e=>{
 if(e.ctrlKey||e.metaKey||e.altKey||e.target.tagName==='SELECT')return;
 if(e.code==='KeyB'&&!e.repeat)flip();
 if(e.key==='ArrowLeft'||e.key==='ArrowRight'){e.preventDefault();go(step(e.key==='ArrowRight'?1:-1))}
});
render();

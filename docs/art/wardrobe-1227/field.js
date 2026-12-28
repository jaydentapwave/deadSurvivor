const settings = [
 ['풍차 들판','아침 햇살과 밀밭 · 흙길','83%'],
 ['달빛 호수','달빛 아래 천문대 · 돌바닥','15%'],
 ['단풍 산사','늦가을 산등성이 · 돌마당','12%'],
 ['설원 항구','오로라와 등대 · 나무 부두','23%']
];
const dioramas=[
 {note:'밀밭 사이의 물레방아 · 노을 진 흙길',focus:'83%',back:.59,front:.656,light:'#ffdc89',side:1},
 {note:'등나무 아래 천구의 · 달빛에 젖은 돌다리',focus:'70%',back:.528,front:.607,light:'#7bdaff',side:1},
 {note:'단풍나무와 전각 · 낙엽 쌓인 돌마당',focus:'22%',back:.60,front:.66,light:'#ffaf60',side:-1},
 {note:'눈 내리는 여관 · 등불이 비친 부두',focus:'19%',back:.53,front:.608,light:'#a5caff',side:-1}
];
const sceneKey='backpack-landscape-1227-v1';
let activeField=0, mode='party', together=false, showForest=true;
let version=2;
const editions=plateSets.map(plates=>plates.map(src=>{const im=new Image();im.src=src;return im}));
function refreshEdition(){
 el('wave').hidden=version!==2;
 el('field').classList.toggle('maps',version===2);
 document.querySelector('.f-title h1').textContent=version===2?'들판 1-1':'원정지 미리보기';
 document.querySelectorAll('[data-version]').forEach(b=>pressed(b,Number(b.dataset.version)===version));
 document.querySelectorAll('.loc').forEach((b,i)=>{
  delete b.dataset.art;
  b.innerHTML='<i>'+'ABCD'[i]+'</i>'+sceneName(i);
  b.setAttribute('aria-label',sceneName(i));
  b.style.backgroundImage='linear-gradient(transparent 15%,rgba(4,14,18,.88)),url("'+plateSets[version][i]+'")';
 });
 stageBg();
}
function rememberField(){
 try{localStorage.setItem(sceneKey,JSON.stringify({activeField,mode,showForest,version}))}catch{}
}
function stageBg(){
 const stage=document.querySelector('.stage');
 if(showForest){delete stage.dataset.field;stage.style.backgroundImage=''}
 else{
  const area=version===2?battlefields[activeField]:dioramas[activeField];
  stage.dataset.field=activeField;
  stage.dataset.edition=version;
  stage.style.setProperty('--zoom',version===2?'110%':148/(area.front+area.back)+'%');
  stage.style.backgroundImage='url("'+plateSets[version][activeField]+'")';
  stage.style.setProperty('--focus',version?area.focus:settings[activeField][2]);
 }
 el('cycleScene').innerHTML=icon('mountain')+(showForest?'숲속 유적':sceneName(activeField))+' ⟳';
}
function makeTeam(){
 if(mode==='none')return [];
 const friends=[11,1,9,8,2].filter(id=>id!==current.who).slice(0,3).map(blank);
 return (mode==='solo'?[current]:[...friends,current]).map(s=>({art:output(s),mirror:s.flip,foot:355+[658,655,659,658,661,661,661,661,662,662,661,661,666,667,667][s.suit]-cuts[s.suit][4]}));
}
// Keep light and shadow on temporary layers so clothing and exported sprites retain their original colours.
function litCopy(art,area,shadow){
 const layer=document.createElement('canvas');
 layer.width=layer.height=600;
 const c=layer.getContext('2d');
 c.drawImage(art,0,0);
 c.globalCompositeOperation=shadow?'source-in':'source-atop';
 const g=c.createLinearGradient(300-area.side*150,30,300+area.side*140,540);
 g.addColorStop(0,area.light+'54');
 g.addColorStop(.46,area.light+'09');
 g.addColorStop(1,'#15163752');
 c.fillStyle=shadow?'#111022':g;
 c.fillRect(0,0,600,600);
 return layer;
}
function drawField(p,i,team) {
 if(version===2&&i===0&&enhanced){
  if(!together)return paintMeadow(p,team);
  const units=millView.actors(team,meadowFormation(formation(0)),mode==='wave');
  return millView.frame(p,millTime,units);
 }
 p.drawImage(editions[version][i],0,0,1672,941);
 if(version===2&&mode==='wave')drawWave(p,i);
 const area=version===2?battlefields[i]:dioramas[i],{back,front}=area;
 const positions=version===2?formation(i):version
 ?(mode==='solo'?[[.5,(back+front)/2,456]]:[[.245,back,278],[.409,front,302],[.585,back,278],[.75,front,302]])
 :mode==='solo'?[[.50,.765,477]]:[[.263,.700,257],[.416,.765,272],[.576,.707,252],[.735,.762,276]];
 team.forEach(({art,mirror,foot},idx)=>{
  const [nx,ny,d]=positions[idx], x=nx*1672, y=ny*941;
  p.save();
  p.translate(x,y);
  p.scale(d/600,d/600);
  const left=mirror?-252:-348;
  if(version){
   p.save();
   p.globalAlpha=.36;
   p.transform(1,0,-.38*area.side,-.122,0,0);
   p.drawImage(litCopy(art,area,true),left,-foot);
   p.restore();
  }
  const fade=p.createRadialGradient(0,0,0,0,0,165);
  fade.addColorStop(0,'rgba(8,9,20,.72)');fade.addColorStop(.62,'rgba(9,11,23,.43)');fade.addColorStop(1,'rgba(11,15,21,0)');
  p.save();p.scale(1,.19);p.fillStyle=fade;p.fillRect(-165,-165,330,330);p.restore();
  p.shadowColor='#060c20a6';p.shadowBlur=5;p.shadowOffsetY=4;
  p.drawImage(version?litCopy(art,area,false):art,left,-foot);
  p.restore();
 });
}
function drawFields(){
 millControls();
 const surface=el('landscape'),p=surface.getContext('2d'),team=makeTeam();
 p.imageSmoothingQuality='high';
 if(together){
  for(let i=0;i<4;i++){
   p.save();p.translate(i%2*836,Math.floor(i/2)*470.5);p.scale(.5,.5);drawField(p,i,team);p.restore();
  }
  p.fillStyle='#0b2020';p.fillRect(834,0,4,941);p.fillRect(0,469,1672,4);
 }else drawField(p,activeField,team);
 document.querySelectorAll('[data-team]').forEach(b=>pressed(b,b.dataset.team===mode));
 document.querySelectorAll('.loc').forEach((b,i)=>pressed(b,!together&&i===activeField));
 pressed(el('compare'),together);
 if(isMeadow()){
  document.querySelector('.f-title h1').textContent=enhanced?'풍차 들판 · 잿빛 일식':'풍차 들판';
 }else if(version===2)document.querySelector('.f-title h1').textContent='들판 1-1';
 el('sceneNote').textContent=(together?'왼쪽 위부터 A · B · C · D':version?dioramas[activeField].note:settings[activeField][1])+'　/　'+(mode==='none'?'배경 원화':mode==='solo'?names[current.who]+' 단독 미리보기':'오른쪽 끝 대원은 의상실에서 바꿀 수 있습니다');
 if(version===2){
  const caption=mode==='none'?'배경만':mode==='wave'?'마지막 웨이브 배치 예시':mode==='solo'?names[current.who]: '대원 4명';
  const hint=together?'장면을 눌러 확대':mode==='none'?'배경 원화': '바닥 클릭 또는 WASD로 이동 · 지역 재선택 시 초기화';
  if(isMeadow()){
  document.querySelector('.f-title h1').textContent=enhanced?'풍차 들판 · 잿빛 일식':'풍차 들판';
 }else if(version===2)document.querySelector('.f-title h1').textContent='들판 1-1';
 el('sceneNote').textContent=(together?'들판 1-1':battlefields[activeField].note)+'　/　'+caption+(mode==='none'?'':' · 대원 크기 40%')+'　/　'+hint;
 }
 surface.style.cursor=version===2?(together?'zoom-in':mode==='none'?'default':'crosshair'):'default';
 surface.setAttribute('aria-label',together?'원정지 네 곳 비교':sceneName(activeField)+' 전장');
}
function pick(i){
 target=null;activeField=(i+4)%4;together=false;showForest=false;
 rememberField();stageBg();drawFields();
}
function syncPanel(){
 const on=['#field','#maps','#eclipse'].includes(location.hash);
 if(location.hash==='#maps'&&version!==2){version=2;refreshEdition()}
 document.title=on?'원정지 미리보기 · 백팩 스쿼드':'대원 의상실 · 백팩 스쿼드';
 document.body.classList.toggle('scenic',on);el('field').hidden=!on;
 if(on)drawFields();else{stopMill();stageBg()}
 window.scrollTo(0,0);
}
async function initFields(){
 try{
  const s=JSON.parse(localStorage.getItem(sceneKey));
  if(Number.isInteger(s?.activeField)&&settings[s.activeField])activeField=s.activeField;
  if(['none','solo','party'].includes(s?.mode))mode=s.mode;
  showForest=s?.showForest!==false;
  if([0,1,2].includes(s?.version))version=s.version;
  if(version===2&&s?.mode==='wave')mode='wave';
 }catch{}
 if(location.hash==='#maps'){version=2;activeField=0;mode='party';showForest=false}
 if(location.hash==='#eclipse'){version=2;activeField=0;mode='wave';showForest=false;enhanced=true}
 await initMill();
 bindMap();
 await Promise.all([...editions.flat(),...Object.values(foes)].map(im=>im.decode()));
 settings.forEach((_,i)=>{
  const b=document.createElement('button');b.className='loc';
  b.onclick=()=>pick(i);el('locations').append(b);
 });
 refreshEdition();
 document.querySelectorAll('[data-version]').forEach(b=>b.onclick=()=>{
  version=Number(b.dataset.version);target=null;
  if(version!==2&&mode==='wave')mode='party';
  if(['#maps','#eclipse'].includes(location.hash)&&version!==2)history.replaceState(null,'','#field');
  rememberField();refreshEdition();drawFields();
 });
 document.querySelectorAll('[data-team]').forEach(b=>b.onclick=()=>{mode=b.dataset.team;rememberField();drawFields()});
 el('compare').onclick=()=>{target=null;together=!together;drawFields()};
 el('fieldExport').onclick=()=>{
  const a=document.createElement('a');a.download=(isMeadow()&&enhanced?'잿빛 일식-':version===2?'1-1-':version?'HD-2D-':'')+(together?'원정지 비교':sceneName(activeField))+'-'+mode+'.png';
  a.href=el('landscape').toDataURL('image/png');a.click()
 };
 el('toField').onclick=()=>{location.hash='field'};
 el('returnWardrobe').onclick=()=>{together=false;showForest=false;rememberField();location.hash='closet'};
 el('cycleScene').onclick=()=>{
  if(showForest){activeField=0;showForest=false}
  else if(activeField===3)showForest=true;else activeField++;
  stageBg();rememberField();
 };
 window.addEventListener('hashchange',syncPanel);
 window.addEventListener('keydown',e=>{
  if(el('field').hidden||e.altKey||e.metaKey||e.ctrlKey)return;
  if(e.key==='ArrowLeft'||e.key==='ArrowRight'){e.preventDefault();pick(activeField+(e.key==='ArrowLeft'?-1:1))}
 });
 syncPanel()
}

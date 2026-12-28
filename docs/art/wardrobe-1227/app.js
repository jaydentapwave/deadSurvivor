const el=id=>document.getElementById(id);
const icons={
 mountain:'M2 19l7-14 5 9 3-5 5 10H2ZM6 11l3 2 2.5-3',
 grid:'M3 3h7v7H3zM14 3h7v7h-7zM3 14h7v7H3zM14 14h7v7h-7z',
 download:'M4 16v4h16v-4 M12 3v12 M7 10l5 5 5-5',
 heart:'M12 21 3.6 12.4C-2 5 7 0 12 6c5-6 14-1 8.4 6.4Z',
 flip:'M12 3v18M8 5v14L2 16V8zM16 5v14l6-3V8z',
 person:'M8 7a4 4 0 1 0 8 0 4 4 0 1 0-8 0 M4 21v-2a8 6 0 0 1 16 0v2Z',
 shirt:'M8 3 2 6l2 6 3-1v10h10V11l3 1 2-6-6-3c-1 4-7 4-8 0Z',
 undo:'M9 4 3 10l6 6 M4 10h10c6 0 7 4 7 9',
 reset:'M4 11a8 8 0 1 1 1 6M4 4v7h7',
 dice:'M5 3h14a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2M7.5 7.5h.5M16 7.5h.5M12 12h.5M7.5 16.5h.5M16 16.5h.5',
 check:'M5 12l4 4L19 6',close:'M5 5l14 14M19 5 5 19'
};
const icon=k=>'<svg aria-hidden="true" viewBox="0 0 24 24"><path d="'+icons[k]+'"/></svg>';
document.querySelectorAll('[data-ico]').forEach(b=>b.insertAdjacentHTML('afterbegin',icon(b.dataset.ico)));
const blank=who=>({who,suit:who,hair:0,eye:0,fabric:0,flip:false});
let current=blank(0), saved=[], historyList=[],tab='who',timer;
const storageKey='backpack-wardrobe-1227-v1';
const good=s=>s&&typeof s.flip==='boolean'&&['who','suit','hair','eye','fabric'].every((f,i)=>Number.isInteger(s[f])&&s[f]>=0&&s[f]<[12,15,11,11,11][i]);
function notify(t){clearTimeout(timer);el('toast').textContent=t;el('toast').classList.add('show');timer=setTimeout(()=>el('toast').classList.remove('show'),2200)}
function persist(){
 try{localStorage.setItem(storageKey,JSON.stringify({current,saved}));return true}
 catch{el('hint').textContent='이 창을 닫으면 조합이 사라집니다';return false}
}
function output(s) {
 const c=assemble(s);
 if(!s.flip)return c;
 const rev=canvas(),p=ctx(rev);p.setTransform(-1,0,0,1,size,0);p.drawImage(c,0,0);return rev;
}
const pressed=(btn,v)=>btn.setAttribute('aria-pressed',String(v));
function render() {
 const s=current, p=ctx(el('hero'));
 p.clearRect(0,0,size,size);p.drawImage(output(s),0,0);
 el('serial').textContent='ABF'[Math.floor(s.who/4)]+' '+String(s.who%4+1).padStart(2,'0');
 el('heroName').textContent=names[s.who];el('outfitName').textContent=clothes[s.suit]+(s.fabric?' · '+colors[s.fabric]:'');
 pressed(el('flip'),s.flip);el('undo').disabled=!historyList.length;
 document.querySelectorAll('[data-tab]').forEach(b=>pressed(b,tab===b.dataset.tab));
 const box=el('choices');box.replaceChildren();el('dyes').replaceChildren();
 el('label').textContent={who:'대원 선택',suit:'의상 선택',saved:'저장한 조합'}[tab];
 const total=tab==='who'?12:tab==='suit'?15:saved.length;
 el('count').textContent=tab==='saved'?saved.length+' / 12':total+(tab==='who'?'명':'벌');
 box.className='choices '+({who:'',suit:'outfits',saved:'saves'}[tab]);
 for(let i=0;i<total;i++){
  const b=document.createElement('button');b.className='tile';
  const tag=tab==='who'?names[i]:tab==='suit'?clothes[i]:names[saved[i].who];
  const thumb=canvas(240,tab==='suit'?174:240),t=ctx(thumb);
  if(tab==='who')t.drawImage(layer(i,0,0,0,1),109,29,369,369,0,0,240,240);
  if(tab==='suit')t.drawImage(layer(i,1,0,0,tones[i]),119,318,338,245,0,0,240,174);
  if(tab==='saved')t.drawImage(output(saved[i]),0,0,240,240);
  b.append(thumb);let span=document.createElement('span');span.textContent=tag;b.append(span);
  if(tab==='saved'){
   const wrap=document.createElement('div');wrap.className='saved';wrap.append(b);
   b.title=tag+' · '+clothes[saved[i].suit];b.setAttribute('aria-label',b.title+' 불러오기');
   b.onclick=()=>{change(saved[i]);notify('저장한 조합을 불러왔습니다')};
   pressed(b,JSON.stringify(s)===JSON.stringify(saved[i]));
   const del=document.createElement('button');del.className='remove';del.innerHTML=icon('close');del.setAttribute('aria-label',tag+' 조합 삭제');
   del.onclick=()=>{if(confirm('이 조합을 보관함에서 삭제할까요?')){saved.splice(i,1);persist();render()}};
   wrap.append(del);box.append(wrap);
  }else{
   pressed(b,s[tab]===i);b.title=tag;
   b.onclick=()=>change(tab==='who'?{...s,who:i,hair:0,eye:0,...(s.suit===s.who&&!s.fabric?{suit:i}:{})}:{...s,suit:i});
   box.append(b);
  }
 }
 if(tab==='who'){swatch('hair','머리색',s.who!==4);swatch('eye','눈동자',!!cuts[s.who][6].length)}
 if(tab==='suit')swatch('fabric','의상 주색',true);
 if(!total)box.innerHTML='<div class="empty">'+icon('heart')+'<h3>아직 저장한 조합이 없어요</h3><p class="muted">마음에 드는 모습에서 조합 저장을 눌러 보세요.</p></div>';
}
function swatch(key,title,active) {
 const group=document.createElement('div');group.className='dye';
 const label=active?colors[current[key]]:key==='eye'?'눈을 감은 표정입니다':'머리카락이 없는 대원입니다';
 group.innerHTML='<div class="row"><h3>'+title+'</h3><span class="count">'+label+'</span></div>';
 const strip=document.createElement('div');strip.className='swatches';
 dyes.forEach((c,i)=>{let b=document.createElement('button');b.style.setProperty('--c',c);b.title=title+' '+colors[i];b.setAttribute('aria-label',b.title);
  b.disabled=!active;pressed(b,i===current[key]);if(i===current[key])b.innerHTML=icon('check');b.onclick=()=>change({...current,[key]:i});strip.append(b)});
 group.append(strip);el('dyes').append(group);
}
function change(s){
 if(JSON.stringify(s)===JSON.stringify(current))return;
 historyList.push(current);if(historyList.length>48)historyList.shift();
 current={...s};persist();render();
}
async function init(){
 try {const state=JSON.parse(localStorage.getItem(storageKey));if(good(state?.current))current=state.current;if(Array.isArray(state?.saved))saved=state.saved.filter(good).slice(0,12)}catch{}
 const imgs=await Promise.all(atlases.map(async src=>{let im=new Image();im.src=src;await im.decode();return im}));
 cuts.forEach(([n],i)=>cut(imgs[n],i));
 document.querySelectorAll('[data-tab]').forEach(b=>b.onclick=()=>{tab=b.dataset.tab;render()});
 el('reset').onclick=()=>change(blank(current.who));
 el('undo').onclick=()=>{if(historyList.length){current=historyList.pop();persist();render()}};
 el('flip').onclick=()=>change({...current,flip:!current.flip});
 el('random').onclick=()=>{
  const roll=n=>Math.floor(Math.random()*n),who=roll(12);
  change({who,suit:roll(15),hair:who===4?0:roll(11),eye:cuts[who][6].length?roll(11):0,fabric:roll(11),flip:current.flip})
 };
 el('save').onclick=()=>{
  if(saved.some(s=>JSON.stringify(s)===JSON.stringify(current)))return notify('이미 보관함에 있는 조합입니다');
  if(saved.length===12)return notify('보관함이 가득 찼습니다. 한 칸을 비워 주세요.');
  saved.unshift({...current});notify(persist()?'보관함에 저장했습니다':'현재 창에만 저장했습니다');render()
 };
 el('export').onclick=()=>{const a=document.createElement('a');a.download=names[current.who]+'-'+clothes[current.suit]+'.png';a.href=el('hero').toDataURL('image/png');a.click()};
 render();await initFields();
}
init().catch(e=>{el('choices').textContent='그림을 불러올 수 없습니다. 파일을 다시 열어 주세요.';console.error(e)});

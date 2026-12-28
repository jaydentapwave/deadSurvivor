let millArt,millView,millTime=0,millRAF=0,enhanced=true;
let moving=!window.matchMedia('(prefers-reduced-motion: reduce)').matches;
function isMeadow(){return version===2&&!together&&activeField===0}
function stopMill(){cancelAnimationFrame(millRAF);millRAF=0}
function millControls(){
 stopMill();
 const on=isMeadow();
 const tile=document.querySelector('.loc');
 const key=version+'-'+enhanced;
 if(tile.dataset.art!==key){
  const src=version===2&&enhanced?millSources.terrace:plateSets[version][0];
  tile.style.backgroundImage='linear-gradient(transparent 15%,rgba(4,14,18,.88)),url("'+src+'")';
  tile.dataset.art=key;
 }
 el('millTools').hidden=!on;
 el('field').classList.toggle('meadow',on);
 pressed(el('newMill'),enhanced);
 pressed(el('oldMill'),!enhanced);
 el('motion').disabled=!enhanced;
 el('motion').textContent=moving?'Ⅱ  멈춤':'▶  재생';
 el('sceneNote').hidden=on;
 el('millHint').textContent=mode==='none'?'배경만 표시 중':'대원 크기 40%　·　바닥 클릭 또는 WASD로 이동';
}
function paintMeadow(p,team){
 const units=millView.actors(team,meadowFormation(formation(0)),mode==='wave');
 const frame=()=>millView.frame(p,millTime,units);
 frame();
 if(!moving)return;
 let last=performance.now();
 function tick(now){
  if(now-last>=1000/30-1){
   millTime=(millTime+Math.min(.1,(now-last)/1000))%24;last=now;frame();
  }
  millRAF=requestAnimationFrame(tick);
 }
 millRAF=requestAnimationFrame(tick);
}
async function initMill(){
 millArt={};
 await Promise.all(Object.entries(millSources).map(async ([key,src])=>{
  const im=new Image();im.src=src;await im.decode();millArt[key]=im;
 }));
 millView=millRenderer(millArt,canvas);
 el('oldMill').onclick=()=>{enhanced=false;drawFields()};
 el('newMill').onclick=()=>{enhanced=true;drawFields()};
 el('motion').onclick=()=>{moving=!moving;drawFields()};
 el('resetMill').onclick=()=>{target=null;millTime=0;drawFields()};
}

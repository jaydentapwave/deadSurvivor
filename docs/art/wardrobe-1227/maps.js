// Stage data supplies the offsets and wave composition. Screen extents fit the painted ground.
const battlefields=[
 {name:'풍차 들판',note:'1구역',top:.30,bottom:.78,side:1,light:'#ffe798',focus:'81%'},
 {name:'개울 돌다리',note:'2구역',top:.29,bottom:.71,side:1,light:'#bbecff',focus:'77%'},
 {name:'바위 숲',note:'3구역 · 샛길 공용',top:.29,bottom:.77,side:-1,light:'#d1f5cd',focus:'58%'},
 {name:'붉은 야영지',note:'보스',top:.29,bottom:.78,side:-1,light:'#ffb26e',focus:'50%'}
];
const foes=Object.fromEntries(Object.entries(layout.sprites).map(([name,src])=>{
 const image=new Image();image.src=src;return [name,image];
}));
const unitScale=.4;
let target=null;
function sceneName(i){return version===2?battlefields[i].name:settings[i][0]}
function formation(i){
 const {top,bottom}=battlefields[i];
 const spots=mode==='solo'?[{x:0,z:0}]:[...layout.spots.slice(1),layout.spots[0]];
 const dx=.86/layout.lengths[i],dy=(bottom-top)/layout.depth;
 const clamp=(n,a,b)=>Math.max(a,Math.min(b,n));
 const x=clamp(target?.x??.5,.07-Math.min(...spots.map(s=>s.x))*dx,.93-Math.max(...spots.map(s=>s.x))*dx);
 const y=clamp(target?.y??(top+bottom)/2,top+Math.max(...spots.map(s=>s.z))*dy,bottom+Math.min(...spots.map(s=>s.z))*dy);
 return spots.map((s,j)=>[x+s.x*dx,y-s.z*dy,[278,302,278,302][j]*unitScale]);
}
function drawWave(p,i){
 const slots=[
  [[.21,.44],[.26,.66],[.7,.40],[.83,.55],[.71,.71],[.47,.32]],
  [[.28,.38],[.23,.6],[.72,.61],[.8,.42],[.13,.51]],
  [[.22,.43],[.27,.67],[.77,.65],[.84,.45],[.13,.57]],
  [[.2,.46],[.27,.67],[.78,.37],[.77,.59]]
 ];
 const boxes={slime:[17,40,30,24,63],mushroom:[18,30,31,34,67],boar_chief:[14,30,48,34,179]};
 layout.waves[i].forEach((kind,j)=>{
  const [x,y]=slots[i][j], [sx,sy,w,h,width]=boxes[kind];
  p.save();p.translate(x*1672,y*941);if(x>.5)p.scale(-1,1);
  p.fillStyle='#15152a70';p.beginPath();p.ellipse(0,0,width*.46,width*.097,0,0,Math.PI*2);p.fill();
  p.imageSmoothingEnabled=false;
  p.drawImage(foes[kind==='boar_chief'?'boar':kind],sx,sy,w,h,-width/2,-width*h/w,width,width*h/w);
  p.restore();
 });
}
function bindMap(){
 const surface=el('landscape');
 window.addEventListener('keydown',e=>{
  if(el('field').hidden||version!==2||together||mode==='none'||e.ctrlKey||e.altKey||e.metaKey)return;
  const delta={KeyW:[0,-1],KeyS:[0,1],KeyA:[-1,0],KeyD:[1,0]}[e.code];
  if(!delta)return;
  e.preventDefault();
  const points=formation(activeField);
  const [frontX,y]=(isMeadow()&&enhanced?meadowFormation(points):points).at(-1);
  const offset=mode==='solo'?0:layout.spots[0].x*.86/layout.lengths[activeField];
  target={x:frontX-offset+delta[0]*.06,y:y+delta[1]*.08};
  drawFields();
 });
 surface.addEventListener('click',e=>{
  if(version!==2)return;
  const r=surface.getBoundingClientRect(),x=(e.clientX-r.left)/r.width,y=(e.clientY-r.top)/r.height;
  if(together){pick((x>=.5?1:0)+(y>=.5?2:0));return}
  if(mode==='none')return;
  target={x,y};drawFields();
 });
}

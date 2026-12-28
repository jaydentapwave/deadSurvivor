const locations=[
  ["숲길","물레방아","수차가 돌아가며 물방울이 튑니다.",504,398],
  ["개울","돌다리","두 폭포 아래로 잔물결이 번집니다.",1120,451],
  ["성소","고목 성소","수정이 떠오르면 돌기둥에 빛이 번집니다.",1197,316],
  ["야영지","단풍 야영지","불티가 솟고 깃발이 바람을 받습니다.",750,423],
  ["폐광","광석 승강기","도르래가 짐을 올리고 내려놓습니다.",905,220]
];
const el=id=>document.getElementById(id);
const frame=surface(), view=el('scene').getContext('2d');
const sheetsFor=[[4,5],[7,8],[4,5],[5,6],[6,4]];
const idle=[250,500,740,980,1220,1460,1550,2000];
function actors(g,sheets,id,t){
  g.save();g.imageSmoothingEnabled=false;
  const pair=sheetsFor[id];
  for(const [n,x,y] of [[1,416,740],[2,718,743],[pair[1],1514,752],[0,565,808],[3,864,812],[pair[0],1266,818]]){
    const enemy=n>=4,w=enemy?128:96,h=enemy?80:88;
    const ms=round(1000*t)+x*11;
    const f=enemy?floor(ms/250)%4:idle.findIndex(end=>end>ms%2000);
    wash(g,x,y-1,enemy?93:69,19,"#0d0c1ae8");
    g.drawImage(sheets[n],w*f,0,w,h,x-w,y-2*(h-6),w*2,h*2);
  }
  g.restore();
}
async function start(art){
  async function read(src){const img=new Image();img.src=src;await img.decode();return img}
  const maps=await Promise.all(art.maps.map(read)),sheets=await Promise.all(art.sheets.map(read));
  const clean=maps.map((img,i)=>prepare(i,img));
  let id=0,clock=0,original=false,zoom=false,party=true,auto=false,running=true;
  const nav=document.querySelector('nav');
  const buttons=locations.map(([name,,,x,y],i)=>{
    const b=document.createElement('button'), thumb=surface(450,120);
    const thumbnailY=[400,475,320,505,335][i];
    thumb.drawImage(maps[i],x-322,thumbnailY-65,450,120,0,0,450,120);
    b.innerHTML='<i>0'+(i+1)+'</i>'+name;b.prepend(thumb.canvas);
    b.onclick=()=>select(i);nav.append(b);return b;
  });
  let elapsed=0;
  function select(i){
    id=(i+maps.length)%maps.length;elapsed=0;
    buttons.forEach((b,n)=>b.setAttribute('aria-pressed',id===n));
    const [,title,note]=locations[id];
    el('description').innerHTML='<b>'+title+'</b>'+note;
    refresh();
  }
  function refresh(){
    for(const [key,active] of Object.entries({cast:party,cycle:auto,compare:original,zoom}))
      el(key).setAttribute('aria-pressed',active);
    el('play').textContent=running?'Ⅱ':'▶';
    el('play').setAttribute('aria-label',running?'일시정지':'재생');
    el('mode').textContent=(original?'정지 원본':'움직임')+'　·　'+(zoom?'프랍 확대':'전투 구도');
    render();
  }
  function render(){
    paint(frame,id,maps[id],clean[id],clock,!original);
    if(party)actors(frame,sheets,id,clock);
    const [,,,x,y]=locations[id];
    view.imageSmoothingEnabled=false;
    if(zoom)view.drawImage(frame.canvas,x-400,Math.max(0,y-225),800,450,0,0,1920,1080);
    else view.drawImage(frame.canvas,0,0);
    el('time').textContent=clock.toFixed(1).padStart(4,'0')+' s';
    el('progress').value=clock;
  }
  el('compare').onclick=()=>{original=!original;refresh()};
  el('zoom').onclick=()=>{zoom=!zoom;refresh()};
  el('cast').onclick=()=>{party=!party;refresh()};
  el('cycle').onclick=()=>{auto=!auto;elapsed=0;running=true;refresh()};
  el('play').onclick=()=>{running=!running;refresh()};
  el('progress').oninput=e=>{clock=+e.target.value;running=false;refresh()};
  el('full').onclick=()=>document.fullscreenElement?document.exitFullscreen():document.querySelector('main').requestFullscreen();
  document.addEventListener('fullscreenchange',()=>el('full').textContent=document.fullscreenElement?'화면 복귀':'전체 화면');
  document.addEventListener('keydown',e=>{
    if(e.ctrlKey||e.metaKey||e.altKey||e.repeat)return;
    if(e.target.type==='range'&&e.key.startsWith('Arrow'))return;
    const key=e.key.toLowerCase();
    const btn={' ':'play',b:'compare',z:'zoom',c:'cast'}[key];
    if(btn){e.preventDefault();el(btn).click()}
    else if(key==='arrowright'||key==='arrowleft')select(id+(key==='arrowright'?1:-1));
    else if(/^[1-5]$/.test(key))select(Number(key)-1);
  });
  select(0);
  let last=performance.now();
  function tick(now){
    if(!running||document.hidden)last=now;
    else if(now-last>=32){
      const dt=Math.min(.1,(now-last)/1000);last=now;clock=(clock+dt)%16;elapsed+=dt;
      if(auto&&elapsed>=8)select(id+1);
      else render();
    }
    requestAnimationFrame(tick);
  }
  document.body.dataset.ready='true';
  requestAnimationFrame(tick);
}

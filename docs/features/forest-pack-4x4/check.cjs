const {chromium}=require('playwright-core'),{pathToFileURL}=require('node:url'),assert=require('node:assert/strict');
const out='output/verification/forest-pack-4x4/';
(async()=>{
 const browser=await chromium.launch({executablePath:'/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',args:['--disable-background-networking','--disable-sync']});
 try{
  const p=await browser.newPage({viewport:{width:1440,height:980}});
  p.setDefaultTimeout(4000);const errors=[];p.on('pageerror',e=>{console.error(e);errors.push(e.message)});
  await p.goto(pathToFileURL(__dirname+'/index.html').href);await p.waitForSelector('body[data-ready]',{timeout:6000});
  await p.screenshot({path:out+'main.png'});
  console.log(await p.evaluate(()=>[state,document.body.scrollWidth,$('count0').textContent,$('count1').textContent]));
  assert.deepEqual(await p.evaluate(()=>state.boards.map(b=>Object.keys(b).length)),[4,5]);
  assert.deepEqual(await p.evaluate(()=>[false,true].map(rect=>Object.keys(bestPack(list,rect)).length)),[10,11]);
  await p.click('[data-filter=all]');assert.equal(await p.locator('.item').count(),44);
  await p.click('#clear');await p.click('[data-id=sword]');
  assert.equal(await p.locator('#rotate,#turn,[data-width]').count(),0);
  assert.equal(await p.locator('.slot').count(),32);
  assert.equal(await p.locator('#groups button').count(),44);
  assert.equal(await p.locator('#groups button.changed').count(),10);
  assert.equal(await p.locator('#groups .group').count(),7);
  const fixed=await p.evaluate(()=>state.boards);
  await p.keyboard.press('r');assert.deepEqual(await p.evaluate(()=>state.boards),fixed);
  assert.deepEqual(await p.evaluate(()=>stats.map(t=>[t.total,...t.rows.map(r=>r.count)])),[[680,332,636],[1266,285,904]]);
  await p.click('[data-id=whetstone]');assert.equal(await p.evaluate(()=>adjacent(byId,state.boards[1],true).length),1);
  await p.click('#remove');assert.equal(await p.evaluate(()=>state.ids.length),1);await p.click('[data-id=firestaff]');
  const pos=async(i,x,y)=>{const b=await p.locator('#b'+i).boundingBox();return [b.x+b.width*(x+.5)/4,b.y+b.height*(y+.5)/4]};
  await p.evaluate(()=>window.scrollTo(0,0));
  const before=await p.evaluate(()=>state.boards[1].firestaff);
  const towards=await pos(1,3,0);
  await p.mouse.move(...await pos(1,before.x,before.y));await p.mouse.down();await p.mouse.move(...towards,{steps:8});
  assert.equal(await p.locator('.ghost').count(),4);await p.mouse.up();
  assert.equal(await p.evaluate(()=>state.boards[1].firestaff.x),3);
  await p.mouse.move(...towards);await p.mouse.down();await p.mouse.move(...await pos(1,0,0),{steps:6});await p.mouse.up();
  assert.equal(await p.evaluate(()=>state.boards[1].firestaff.x),3);
  await p.click('#undo');assert.equal(await p.evaluate(()=>state.boards[1].firestaff.x),before.x);
  await p.click('[data-filter=changed]');assert.equal(await p.locator('.item').count(),10);
  await p.click('#groups [data-key=longbow]');assert.equal(await p.innerText('#name'),'장궁');
  await p.click('[data-filter=all]');
  for(let i=0;i<4;i++){
   await p.click('[data-j="'+i+'"]');await p.click('#pack');
   assert(await p.evaluate(()=>state.boards.every((b,i)=>Object.entries(b).every(([id,pos])=>pos.r===0&&canDrop(byId,b,id,pos,!!i,width(i))))));
  }
  await p.click('[data-n="5"]');assert.match(await p.innerText('#scope'),/1266/);
  await p.click('#example');
  assert.equal(await p.textContent('#wait1 button'),'철제 방패');
  assert.equal(await p.textContent('#count1'),'9 / 16칸');
  await p.click('#undo');
  await p.fill('#search','갑옷');assert.equal(await p.locator('.item').count(),1);
  assert.equal(await p.innerText('.item b'),'쇠사슬 갑옷');
  await p.setViewportSize({width:390,height:844});await p.reload();await p.waitForSelector('body[data-ready]');await p.evaluate(()=>window.scrollTo(0,0));
  await p.screenshot({path:out+'phone.png'});
  await p.click('[data-board="0"]');assert(await p.isVisible('#b0'));await p.click('[data-board="1"]');assert(await p.isVisible('#b1'));
  await p.click('#clear');await p.click('[data-id=firestaff]');
  const small=await p.locator('#b1').boundingBox();await p.mouse.click(small.x+small.width*.875,small.y+small.height/8);
  assert.equal(await p.evaluate(()=>state.boards[1].firestaff.x),3);
  assert(await p.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));assert.deepEqual(errors,[]);
  console.log('PASS offline load, all 44, drag, collision rollback, undo, 4x4, rotation lock, presets, auto, counts, search, mobile switch, errors');
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});

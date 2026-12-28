const {chromium}=require('playwright-core'),{pathToFileURL}=require('node:url'),assert=require('node:assert/strict');
const out='output/verification/forest-pack-grid/';
(async()=>{
 const browser=await chromium.launch({executablePath:'/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',args:['--disable-background-networking','--disable-sync']});
 try{
  const p=await browser.newPage({viewport:{width:1440,height:980}});
  const errors=[];p.on('pageerror',e=>{console.error(e);errors.push(e.message)});
  await p.goto(pathToFileURL(__dirname+'/index.html').href);await p.waitForSelector('body[data-ready]',{timeout:6000});
  await p.screenshot({path:out+'main.png'});
  console.log(await p.evaluate(()=>[state,document.body.scrollWidth,$('count0').textContent,$('count1').textContent]));
  await p.click('[data-filter=all]');assert.equal(await p.locator('.item').count(),44);
  await p.click('#clear');await p.click('[data-id=sword]');
  await p.click('#rotate');assert.equal(await p.evaluate(()=>state.boards[1].sword.r),1);
  await p.click('#undo');assert.equal(await p.evaluate(()=>state.boards[1].sword.r),0);
  await p.click('[data-id=whetstone]');assert.equal(await p.evaluate(()=>adjacent(byId,state.boards[1],true).length),1);
  await p.click('#remove');assert.equal(await p.evaluate(()=>state.ids.length),1);await p.click('[data-id=firestaff]');
  const pos=async(i,x,y)=>{const b=await p.locator('#b'+i).boundingBox();return [b.x+b.width*(x+.5)/(i?5:4),b.y+b.height*(y+.5)/4]};
  await p.evaluate(()=>window.scrollTo(0,0));
  const before=await p.evaluate(()=>state.boards[1].firestaff);
  const towards=await pos(1,4,0);
  await p.mouse.move(...await pos(1,before.x,before.y));await p.mouse.down();await p.mouse.move(...towards,{steps:8});
  assert.equal(await p.locator('.ghost').count(),4);await p.mouse.up();
  assert.equal(await p.evaluate(()=>state.boards[1].firestaff.x),4);
  await p.mouse.move(...towards);await p.mouse.down();await p.mouse.move(...await pos(1,0,0),{steps:6});await p.mouse.up();
  assert.equal(await p.evaluate(()=>state.boards[1].firestaff.x),4);
  await p.click('#undo');assert.equal(await p.evaluate(()=>state.boards[1].firestaff.x),before.x);
  await p.click('[data-width="6"]');await p.click('#turn');assert(await p.locator('#rotate').isDisabled());
  await p.click('[data-width="4"]');await p.click('#turn');
  for(let i=0;i<4;i++){
   await p.click('[data-j="'+i+'"]');await p.click('#pack');
   assert(await p.evaluate(()=>state.boards.every((b,i)=>Object.entries(b).every(([id,pos])=>canDrop(byId,b,id,pos,!!i,width(i))))));
  }
  await p.click('[data-n="5"]');assert.match(await p.innerText('#scope'),/1266/);
  await p.fill('#search','갑옷');assert.equal(await p.locator('.item').count(),1);
  await p.setViewportSize({width:390,height:844});await p.reload();await p.waitForSelector('body[data-ready]');await p.evaluate(()=>window.scrollTo(0,0));
  await p.screenshot({path:out+'phone.png'});
  await p.click('[data-board="0"]');assert(await p.isVisible('#b0'));await p.click('[data-board="1"]');assert(await p.isVisible('#b1'));
  await p.click('#clear');await p.click('[data-id=firestaff]');
  const small=await p.locator('#b1').boundingBox();await p.mouse.click(small.x+small.width*.7,small.y+small.height/8);
  assert.equal(await p.evaluate(()=>state.boards[1].firestaff.x),3);
  assert(await p.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));assert.deepEqual(errors,[]);
  console.log('PASS offline load, all 44, drag, collision rollback, undo, width, rotation lock, presets, auto, counts, search, mobile switch, errors');
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});

const {chromium}=require('playwright-core'),{pathToFileURL}=require('node:url'),assert=require('node:assert/strict');
const out='output/verification/forest-grid-1228/';
(async()=>{
 const browser=await chromium.launch({executablePath:'/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',args:['--disable-background-networking','--disable-sync']});
 try {
  const p=await browser.newPage({viewport:{width:1330,height:980}}),errors=[];
  p.on('pageerror',e=>errors.push(e.message));
  await p.goto(pathToFileURL(__dirname+'/index.html').href);await p.waitForSelector('body[data-ready]',{timeout:5000});
  await p.screenshot({path:out+'catalog.png'});
  assert.equal(await p.locator('.card').count(),11);
  await p.click('summary');assert(await p.locator('details img').evaluate(el=>el.naturalWidth>1000));await p.click('summary');
  await p.click('#swap');assert.match(await p.innerText('#beforeText'),/기존/);
  await p.click('#after',{position:{x:210,y:120}});
  for(let i=1;i<=4;i++){
   await p.click('#rotate');assert.match(await p.innerText('#afterText'),i%2?/4 × 1/:/1 × 4/);
  }
  for(const [filter,n] of [['inc',3],['offer',13],['all',44]]){
   await p.click('[data-filter='+filter+']');assert.equal(await p.locator('.card').count(),n);
  }
  await p.fill('#search','가죽');await p.click('.card[data-id=leather]');assert.match(await p.innerText('#metric'),/3칸 → 4칸/);
  await p.click('[data-filter=changed]');
  for(const id of await p.locator('.card').evaluateAll(els=>els.map(el=>el.dataset.id))){
   await p.click('.card[data-id='+id+']');assert.equal(await p.getAttribute('#save','download'),id+'.png');
   for(let j=0;j<4;j++){await p.click('#rotate');assert.equal(await p.innerText('#turn'),((j+1)%4)*90+'°')}
  }
  await p.setViewportSize({width:390,height:844});await p.reload();await p.waitForSelector('body[data-ready]');
  await p.evaluate(()=>window.scrollTo(0,0));await p.screenshot({path:out+'phone.png'});
  assert(await p.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));assert.deepEqual(errors,[]);
  console.log('PASS catalog 44/11/3/13, search, placement, 11 × four turns, download targets, 390px, zero errors');
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});

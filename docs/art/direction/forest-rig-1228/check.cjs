const {chromium}=require('playwright-core'),assert=require('node:assert/strict'),path=require('path'),{pathToFileURL}=require('url');
const dir='output/verification/forest-rig-1228/';
(async()=>{
 const b=await chromium.launch({executablePath:process.env.CHROME||'/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',args:['--disable-background-networking','--disable-sync']});
 try{
  const p=await b.newPage({viewport:{width:1190,height:880}}),errors=[];
  p.on('pageerror',e=>errors.push(String(e)));
  await p.goto(pathToFileURL(path.resolve('output/direction/forest-rig-1228/index.html')).href);
  await p.waitForSelector('#steps .hit',{timeout:4000});
  await p.click('.hit');
  assert.equal(await p.textContent('#phase'),'타격 · 215 ms');
  await p.screenshot({path:dir+'impact.png',fullPage:true});
  for(const id of ['raw','bones','zoom','bg'])await p.click('#'+id);
  await p.click('#actor button:nth-child(2)');
  await p.click('#prev');assert.equal(await p.textContent('#counter'),'05 / 12');
  await p.keyboard.press('ArrowRight');assert.equal(await p.textContent('#counter'),'06 / 12');
  await p.screenshot({path:dir+'joints.png',fullPage:true});
  for(const id of ['raw','bones','zoom','bg'])await p.click('#'+id);
  await p.click('#actor button:nth-child(3)');
  await p.click('#action button:nth-child(2)');
  await p.waitForFunction(()=>document.querySelector('#pos').value>1);
  await p.click('#play');await p.click('#steps button:nth-child(4)');
  await p.screenshot({path:dir+'walk.png',fullPage:true});
  await p.click('#action button:first-child');assert.equal(await p.locator('#steps button').count(),8);
  await p.setViewportSize({width:390,height:844});
  assert(await p.evaluate(()=>document.documentElement.scrollWidth<=390));
  await p.screenshot({path:dir+'mobile.png',fullPage:true});
  assert.deepEqual(errors,[]);console.log('PASS: local file, impact, all toggles, both rigs, playback, step, mobile width');
 }finally{await b.close()}
})().catch(e=>{console.error(e);process.exitCode=1});

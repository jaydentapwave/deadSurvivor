const {chromium}=require('playwright-core'),assert=require('node:assert/strict'),path=require('path'),{pathToFileURL}=require('url'),fs=require('fs');
const dir='output/verification/forest-rig-1228/party/',out=path.resolve('output/direction/forest-party-rig-1228');
const {PNG}=require(path.resolve(dir,'../node_modules/pngjs'));
for(const k of ['porter','guide','gatherer','courier','sol']){
 const a=require(out+'/'+k+'/poses.json');
 assert.equal(a.length,54);
 const cells=a.map((v,i)=>PNG.sync.read(fs.readFileSync(dir+k+'/f'+String(i).padStart(2,'0')+'.png')).data);
 for(const [j,c] of cells.entries()){
  let floor=-1;const colors=new Set();
  for(let i=0;i<c.length;i+=4)if(c[i+3]){
   assert.equal(c[i+3],255);colors.add(c.readUInt32BE(i));floor=Math.floor(i/(4*96));assert(i/4%96>0&&i/4%96<95&&floor>0)
  }
  assert.equal(floor,81,k+' '+j+' floor='+floor);assert(colors.size<=40);
 }
 for(let i of [7,20,31,32,37,38,53])assert(cells[i].equals(cells[0]));
 assert(cells[45].equals(cells[46]));
 console.log(k,'54/54 baseline, palette, return and kneel-to-rise match')
}
(async()=>{
 const b=await chromium.launch({executablePath:process.env.CHROME||'/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',args:['--disable-background-networking','--disable-sync']});
 try{
  const p=await b.newPage({viewport:{width:1190,height:880}}),errors=[];
  p.setDefaultTimeout(5000);p.on('pageerror',e=>errors.push(String(e)));
  await p.goto(pathToFileURL(out+'/index.html').href);
  await p.waitForSelector('#cast button');
  await p.waitForFunction(()=>document.querySelector('#strip').textContent.startsWith('걷기'));
  await p.click('#action button:nth-child(4)');
  await p.click('.hit');assert.equal(await p.textContent('#phase'),'타격 · 215 ms');
  const snap=name=>p.screenshot({path:dir+name+'.png',fullPage:true});
  await snap('party');
  await p.click('#cast button:nth-child(2)');await snap('guide');
  for(const id of ['raw','bones','zoom','bg'])await p.click('#'+id);
  await p.click('#actor button:nth-child(4)');await snap('cast');
  await p.click('#prev');assert.equal(await p.textContent('#counter'),'05 / 12');
  await p.keyboard.press('ArrowRight');assert.equal(await p.textContent('#counter'),'06 / 12');
  for(const id of ['raw','bones','zoom','bg'])await p.click('#'+id);
  await p.click('#actor button:nth-child(6)');assert(!await p.isVisible('#raw'));
  await p.click('#actor button:first-child');
  for(const [i,n] of [8,12,12,6,8,8].entries()){
   await p.click('#action button:nth-child('+(i+2)+')');assert.equal(await p.locator('#steps button').count(),n);
   await p.click('#steps button:last-child');if(i===4)await snap('kneel')
  }
  await p.click('#auto');await p.setViewportSize({width:390,height:844});
  assert(await p.evaluate(()=>document.documentElement.scrollWidth<=390));await snap('mobile');
  assert.deepEqual(errors,[]);console.log('PASS: file, auto transition, impact, filters, stepping, mobile, all clips');
 }finally{await b.close()}
})().catch(e=>{console.error(e);process.exitCode=1});

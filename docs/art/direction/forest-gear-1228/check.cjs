const {chromium}=require('playwright-core'),{pathToFileURL}=require('node:url'),assert=require('node:assert/strict');
const out='output/direction/forest-gear-1228/';
(async()=>{
 const b=await chromium.launch({executablePath:'/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',args:['--disable-background-networking','--disable-sync']});
 try{
 const p=await b.newPage({viewport:{width:1320,height:940}});
 const errors=[];p.on('pageerror',e=>{errors.push(e.message); console.error(e.message)});
 await p.goto(pathToFileURL(out+'index.html').href);
 await p.waitForSelector('body[data-ready]',{timeout:4500});
 const snap=async key=>p.screenshot({path:out+key+'.png',fullPage:true});
 await snap('forest');
 const scene=()=>p.evaluate(()=>document.querySelector('#scene').toDataURL());
 const initial=await scene();
 await p.click('#wear');assert.notEqual(await scene(),initial);await p.click('#wear');assert.equal(await scene(),initial);
 await p.click('#light');assert.notEqual(await scene(),initial);await snap('shade');await p.click('#light');
 await p.click('#old');assert.equal(await p.locator('a[download^=old-]').count(),5);
 await p.click('#now');assert.equal(await p.locator('article').count(),5);
 await p.setViewportSize({width:390,height:844});await snap('mobile');
 assert.equal(await p.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),true);
 assert.deepEqual(errors,[]);console.log('PASS 5 cards, equip, light, old/new, 390px, console');
 }finally{await b.close()}
})().catch(e=>{console.error(e);process.exitCode=1});

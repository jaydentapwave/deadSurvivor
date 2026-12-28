const fs=require('node:fs'),path=require('node:path'),{chromium}=require('playwright-core');
const base='Assets/Game/03.Resources/Art/AIGenerated/Resources/Art',dir='output/verification/forest-motion-1228';
const keys=['porter','guide','gatherer','courier'];
(async()=>{
 const browser=await chromium.launch({executablePath:process.env.CHROME||'/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',args:['--disable-background-networking','--disable-sync']});
 try{
 const page=await browser.newPage();
 await page.addScriptTag({content:fs.readFileSync(path.join(__dirname,'actions.js'),'utf8')});
 const data=await page.evaluate(async urls=>{
  const tiles=[],sample=document.createElement('canvas');
  sample.width=6*W;sample.height=4*H;
  const ctx=sample.getContext('2d');ctx.fillStyle='#626059';ctx.fillRect(0,0,sample.width,sample.height);
  for(const [i,url] of urls.entries()){
   const im=new Image();im.src=url;await im.decode();
   const c=document.createElement('canvas').getContext('2d');c.drawImage(im,0,0);
   const ref=c.getImageData(0,0,im.width,im.height),a=atlas(ref,i);
   for(const [j,f] of [0,8,14,18,20,31].entries())ctx.drawImage(a,f%8*W,Math.floor(f/8)*H,W,H,j*W,i*H,W,H);
   tiles.push(a.toDataURL());
  }
  const zoom=document.createElement('canvas');zoom.width=sample.width*2;zoom.height=sample.height*2;
  zoom.getContext('2d').imageSmoothingEnabled=false;zoom.getContext('2d').drawImage(sample,0,0,zoom.width,zoom.height);
  return [...tiles,zoom.toDataURL()];
 },keys.map(k=>'data:image/png;base64,'+fs.readFileSync(base+'/ForestCast/fp_'+k+'.png').toString('base64')));
 fs.mkdirSync(dir,{recursive:true});
 if(process.argv.includes('--unity'))throw Error('Legacy 32-frame format. Use forest-live-1228/bake.cjs --unity.');
 const dest=dir;
 fs.mkdirSync(dest,{recursive:true});
 data.forEach((v,i)=>fs.writeFileSync(i===4?dir+'/poses.png':dest+'/motion_'+keys[i]+'.png',Buffer.from(v.split(',')[1],'base64')));
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});

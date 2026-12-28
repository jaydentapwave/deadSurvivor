// Run build.mjs first. Use the approved canvas sampler before its screen-space lighting pass.
const {chromium} = require('playwright-core');
const {writeFileSync, mkdirSync, copyFileSync} = require('node:fs');
const {pathToFileURL} = require('node:url');
const keys = ['sol','guide','porter','gatherer','courier','marten','toad','pangolin','rail','ant','mantis'];
const dest = 'Assets/Game/03.Resources/Art/AIGenerated/Resources/Art/ForestCast';
(async () => {
  const browser = await chromium.launch({executablePath:process.env.CHROME || '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',args:['--disable-background-networking','--disable-sync']});
  try {
    const page = await browser.newPage();
    await page.goto(pathToFileURL('output/direction/forest-cast-1228/index.html').href);
    await page.waitForFunction(() => typeof art !== 'undefined' && art && art.length===6);
    const sprites = await page.evaluate(() => cast.map((entry,index) => {
      const {width,height,pixels} = sprite(0,index);
      const out = canvas(width,height);
      out.getContext('2d').putImageData(new ImageData(pixels,width,height),0,0);
      return [entry.name,width,height,out.toDataURL().split(',')[1]];
    }));
    if (sprites.map(s=>s[0]).join() !== '솔,숲길 안내인,산길 짐꾼,들꽃 채집가,여울 전령,뿌리꼬리담비,갈대피리두꺼비,솔방울천산갑,낫부리뜸부기,송진개미,난초사마귀') throw Error('Update cast mapping');
    mkdirSync(dest,{recursive:true});
    sprites.forEach(([name,w,h,data],i)=>{
      console.log(keys[i],name,w,h);
      writeFileSync(dest+'/fp_'+keys[i]+'.png',Buffer.from(data,'base64'));
    });
    copyFileSync('docs/art/wardrobe-1227/forestpixel/baseline/wide.png',dest+'/fp_road.png');
  } finally { await browser.close(); }
})().catch(e=>{console.error(e);process.exitCode=1});

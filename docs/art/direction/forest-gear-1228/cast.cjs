const fs=require('node:fs'), {pathToFileURL}=require('node:url');
const out='output/direction/forest-gear-1228';
(async()=>{
 const b=await require('playwright-core').chromium.launch({executablePath:'/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',args:['--disable-background-networking','--disable-sync']});
 try {
 const page=await b.newPage();
 await page.goto(pathToFileURL('output/direction/forest-cast-1228/index.html').href);
 await page.waitForFunction(()=>typeof art!=='undefined'&&art?.length===6);
 const data=await page.evaluate(()=>{
 const tiles=[2,1,3,4,0].map(j=>{
  const {width:w,height:h,pixels}=sprite(0,j),a=canvas(w,h);
  a.getContext('2d').putImageData(new ImageData(pixels,w,h),0,0);
  return [cast[j].name,w,h,a.toDataURL().split(',')[1]];
 });
 const row=canvas(350*4,80*4),c=row.getContext('2d');
 c.scale(4,4);c.fillStyle='#767065';c.fillRect(0,0,350,80);
 for(const [i,j] of [2,1,3,4,0].entries()){
  const {width:w,height:h,pixels}=sprite(0,j),a=canvas(w,h);
  a.getContext('2d').putImageData(new ImageData(pixels,w,h),0,0);
  c.imageSmoothingEnabled=false;c.drawImage(a,i*70,0);
  c.fillStyle='#ffffaa88';
  for(let x=0;x<70;x+=5)for(let y=0;y<75;y+=5)c.fillRect(i*70+x,y,.45,.45)
 }
 return {tiles,grid:row.toDataURL().split(',')[1]}
 });
 fs.writeFileSync(out+'/hands.png',Buffer.from(data.grid,'base64'));
 for(const [i,[name,w,h,p]] of data.tiles.entries()){
  console.log(i,name,w,h);fs.writeFileSync(out+'/body'+i+'.png',Buffer.from(p,'base64'));
 }
 }finally{await b.close()}
})().catch(e=>{console.error(e);process.exitCode=1});

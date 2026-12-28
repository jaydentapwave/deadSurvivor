// Inspect every cel exported from the battle textures in source pixels.
const {chromium}=require('playwright-core'),fs=require('fs'),assert=require('assert/strict');
(async()=>{
 const b=await chromium.launch({executablePath:process.env.CHROME||'/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',args:['--disable-background-networking','--disable-sync']});
 try{
 const p=await b.newPage();
 for (const k of ['porter','guide','gatherer','courier']){
  const report=await p.evaluate(async url=>{
   const img=new Image();img.src=url;await img.decode();
   const c=document.createElement('canvas');c.width=768;c.height=352;const g=c.getContext('2d');g.drawImage(img,0,0);
   const out=[];
   for(let f=0;f<32;f++){
    const a=g.getImageData(f%8*96,Math.floor(f/8)*88,96,88).data,pixels=new Set(),colors=new Set();
    for(let i=3;i<a.length;i+=4){
     if(!a[i])continue;
     if(a[i]!==255)throw Error('nonbinary alpha');
     pixels.add((i-3)/4);colors.add(a[i-3]*65536+a[i-2]*256+a[i-1]);
    }
    const xx=[...pixels].map(k=>k%96),yy=[...pixels].map(k=>Math.floor(k/96)),areas=[];
    while(pixels.size){
     const q=[pixels.values().next().value];pixels.delete(q[0]);
     for(const k of q)for(const off of [-97,-96,-95,-1,1,95,96,97])if(pixels.delete(k+off))q.push(k+off);
     areas.push(q.length)
    }
    areas.sort((a,b)=>b-a);
    out.push({f,edges:[Math.min(...xx),Math.max(...xx),Math.min(...yy),Math.max(...yy)],islands:areas.slice(1),colors:colors.size})
   }
   return out;
  },'data:image/png;base64,'+fs.readFileSync(__dirname+'/../forest-rig-1228/baseline/motion_'+k+'.png').toString('base64'));
  console.log(k, JSON.stringify(report.filter(a=>a.islands.length||a.edges[3]!==81)));
  assert(report.every(a=>a.edges[0]>0&&a.edges[1]<95&&a.edges[2]>0&&a.edges[3]===81&&a.islands.length===0&&a.colors<=40&&a.colors>10));
 }
 }finally{await b.close()}
})().catch(e=>{console.error(e);process.exitCode=1});

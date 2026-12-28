// Run from the project root with playwright-core available on NODE_PATH.
// Render the approved local canvas choreography, without gameplay or atmosphere.
const fs=require('node:fs'),path=require('node:path');
const {chromium}=require('playwright-core');
const art='Assets/Game/03.Resources/Art/AIGenerated/Resources/Art/';
const dest=process.argv[2]||path.join(art,'ForestMotion');
const plates=['','_brook','_shrine','_camp','_mine'];
// Source, layer, x/y/w/h on the plate, seconds, fps, columns. Two plate pixels per texel.
const sheets=[
  [0,'mill',374,272,264,236,4,16,8],
  [0,'banner',954,290,100,142,4,12,8],
  [1,'brook',886,362,500,264,4,16,8],
  [2,'shrine',1052,172,292,300,8,12,12],
  [3,'flags',394,218,1248,182,4,8,2],
  [3,'fire',612,400,272,230,4,16,8],
  [4,'hoist',766,44,248,496,8,12,12]
];
async function bake(){
  fs.mkdirSync(dest,{recursive:true});
  const browser=await chromium.launch({executablePath:process.env.CHROME||'/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',args:['--disable-background-networking','--disable-sync']});
  try{
    const page=await browser.newPage();
    await page.addScriptTag({path:path.join(__dirname,'scenes.js')});
    const layers=[];
    for(const [id,key,x,y,w,h,seconds,fps,columns] of sheets){
      const rows=seconds*fps/columns;
      if(!Number.isInteger(rows)||columns*w>4096||rows*h>4096||y+h>680)throw Error(key);
      const src='data:image/png;base64,'+fs.readFileSync(art+'ForestCast/fp_road'+plates[id]+'.png').toString('base64');
      const {png,seam,soft}=await page.evaluate(async({src,id,key,x,y,w,h,columns,rows,seconds})=>{
        const img=new Image();img.src=src;await img.decode();
        loopSeconds=seconds;
        cloth.length=0;
        const bg=prepare(id,img);
        const canvas=document.createElement('canvas');canvas.width=w;canvas.height=h;
        const g=canvas.getContext('2d',{willReadFrequently:true});
        g.translate(-x,-y);
        g.drawImage(img,0,0);
        const orig=g.getImageData(0,0,w,h).data;
        const cw=w/2,ch=h/2,atlas=surface(columns*cw,rows*ch);
        const render=t=>{
          g.drawImage(bg,0,0);
          motion[id](g,img,t*tau/16);
          return g.getImageData(0,0,w,h).data;
        };
        const a=render(0),b=render(seconds);
        let seam=0;
        for(let i=0;i<a.length;i++)seam+=Math.abs(a[i]-b[i]);
        seam/=w*h*3;
        // Fade only the lighting overscan. Keep the wheel, gem and cloth opaque.
        // Smoke crosses the two adjoining camp crops at plate y=400.
        const margin=({mill:13,banner:8,shrine:17,fire:24})[key];
        const edge=new Uint8ClampedArray(cw*ch).fill(255);
        if(margin){
          for(let yy=0;yy<ch;yy++)for(let xx=0;xx<cw;xx++){
            const vertical=key==='fire'?ch-1-yy:Math.min(yy,ch-1-yy);
            const distance=Math.min(xx,cw-1-xx,vertical);
            edge[yy*cw+xx]=255*smooth(distance/margin);
          }
        }
        for(let n=0;n<columns*rows;n++){
          const pixels=n===0?a:render(n*seconds/(columns*rows));
          const cell=atlas.createImageData(cw,ch);
          for(let yy=0;yy<ch;yy++)for(let xx=0;xx<cw;xx++){
            const j=(yy*cw+xx)*4,base=(yy*w+xx)*8;
            let change=0;
            for(let channel=0;channel<3;channel++){
              const i=base+channel,k=i+w*4;
              const sum=pixels[i]+pixels[i+4]+pixels[k]+pixels[k+4];
              change=Math.max(change,abs(sum-orig[i]-orig[i+4]-orig[k]-orig[k+4]));
              cell.data[j+channel]=sum*.25;
            }
            // Leave unchanged scenery transparent. This also keeps the edges of
            // each crop invisible against the native resolution plate.
            if(change>4)cell.data[j+3]=edge[yy*cw+xx];
            else cell.data.fill(0,j,j+4);
          }
          atlas.putImageData(cell,n%columns*cw,floor(n/columns)*ch);
        }
        const check=atlas.getImageData(0,0,cw,ch).data;
        let soft=0;
        for(let i=3;i<check.length;i+=4){
          if(check[i]!==0&&check[i]!==255)soft++;
        }
        if(key==='mill'&&(!soft||check.slice(0,cw*4).some((a,i)=>i%4===3&&a!==0)))
          throw Error('Mill haze must fade before the top edge');
        return {png:atlas.canvas.toDataURL().split(',')[1],seam,soft};
      },{src,id,key,x,y,w,h,columns,rows,seconds});
      console.log(key,w*columns/2,h*rows/2,'seam',seam,'feathered pixels',soft);
      if(seam>.25)throw Error('Loop mismatch: '+key);
      fs.writeFileSync(path.join(dest,'prop_'+key+'.png'),Buffer.from(png,'base64'));
      layers.push({plate:'fp_road'+plates[id],key,x,y,columns,rows,seconds});
    }
    fs.writeFileSync(path.join(dest,'props.json'),JSON.stringify({layers},null,2)+'\n');
  }finally{await browser.close()}
}
bake().catch(e=>{console.error(e);process.exitCode=1});

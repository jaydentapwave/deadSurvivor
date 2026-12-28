import {readFileSync,writeFileSync,mkdirSync,existsSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import {createRequire} from 'node:module';
import {once} from 'node:events';
import {spawn} from 'node:child_process';
process.chdir(fileURLToPath(new URL('.',import.meta.url)));
const dir='../../../output/direction/wardrobe-1227/hearth/';
mkdirSync(dir,{recursive:true});
const {createCanvas,loadImage}=createRequire(process.cwd()+'/'+dir+'../eclipse/render/package.json')('@napi-rs/canvas');
const read=f=>readFileSync(f,'utf8');
const files=['clearing','guardian'];
const art=Object.fromEntries(await Promise.all(files.map(async k=>[k,await loadImage('scenery/hearth/'+k+'.png')])));
const imgs=await Promise.all(['men-A','men-B','roster','courier'].map(n=>loadImage('../reference/hd-pixel-1227/images/'+n+'.png')));
const parts=read('parts.js').replace(/const canvas=.*?;/,'const canvas=(w=size,h=size)=>createCanvas(w,h);');
const assembleTeam=new Function('createCanvas','imgs',parts+`
 cuts.forEach(([n],i)=>cut(imgs[n],i));
 return [1,9,8,11].map(who=>{
   const suit=who===11?0:who;
   return {image:assemble({who,suit,hair:0,eye:0,fabric:0}),foot:355+[658,655,659,658,661,661,661,661,662,662,661,661][suit]-cuts[suit][4]};
 });`);
const heroes=assembleTeam(createCanvas,imgs);
const view=new Function(read('hearth.js')+';return woodlandStage')()(art,createCanvas,heroes);
const screen=createCanvas(1920,1080),pen=screen.getContext('2d');
for(const [name,count] of [['village',0],['encounter',2],['squad',4]]){
 view(pen,0,count);
 writeFileSync(dir+name+'.png',screen.toBuffer('image/png'));
}
const uri=b=>'data:image/png;base64,'+b.toString('base64');
if(existsSync('hearth.html')){
 const images=Object.fromEntries(files.map(k=>[k,uri(readFileSync('scenery/hearth/'+k+'.png'))]));
 const team=heroes.map(a=>({image:uri(a.image.toBuffer('image/png')),foot:a.foot}));
 writeFileSync(dir+'index.html',read('hearth.html')
  .replace('/*ART*/',()=>JSON.stringify({images,team}))
  .replace('/*STAGE*/',()=>read('hearth.js')));
}
if(process.argv.includes('--video')){
 const ff=spawn('ffmpeg',['-loglevel','error','-y','-f','rawvideo','-pix_fmt','rgba','-s','1920x1080','-r','30','-i','pipe:0','-pix_fmt','yuv420p','-c:v','libx264','-preset','veryfast','-crf','15','-movflags','+faststart','-an',dir+'forest.mp4'],{stdio:['pipe','ignore','inherit']});
 const done=once(ff,'close');
 for(let k=0;k<360;k++){
  view(pen,k/30,2);
  if(!ff.stdin.write(Buffer.from(screen.data())))await once(ff.stdin,'drain');
 }
 ff.stdin.end();if((await done)[0]!==0)throw Error('ffmpeg');
}

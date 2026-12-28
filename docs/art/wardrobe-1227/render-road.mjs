import {readFileSync,writeFileSync,mkdirSync,existsSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import {createRequire} from 'node:module';
import {once} from 'node:events';
import {spawn} from 'node:child_process';
process.chdir(fileURLToPath(new URL('.',import.meta.url)));
const dir='../../../output/direction/wardrobe-1227/road/';
mkdirSync(dir,{recursive:true});
const {createCanvas,loadImage}=createRequire(process.cwd()+'/'+dir+'../eclipse/render/package.json')('@napi-rs/canvas');
const read=f=>readFileSync(f,'utf8');
const imgs=await Promise.all(['men-A','men-B','roster','courier'].map(n=>loadImage('../reference/hd-pixel-1227/images/'+n+'.png')));
const parts=read('parts.js').replace(/const canvas=.*?;/,'const canvas=(w=size,h=size)=>createCanvas(w,h);');
const assembleTeam=new Function('createCanvas','imgs',parts+`
 cuts.forEach(([n],i)=>cut(imgs[n],i));
 return [1,9,8,11].map(who=>{
   const suit=who===11?0:who;
   return {image:assemble({who,suit,hair:0,eye:0,fabric:0}),foot:355+[658,655,659,658,661,661,661,661,662,662,661,661][suit]-cuts[suit][4]};
 });`);
const heroes=assembleTeam(createCanvas,imgs);
const stage=read('road-stage.js')+'\n'+read('road.js');
const {roads,roadStage}=new Function(stage+';return {roads,roadStage}')();
const files=Object.fromEntries(roads.map(([k])=>[k,k==='hearth'?'hearth/clearing':'road/'+k]));
Object.assign(files,{guardian:'hearth/guardian',sails:'eclipse/sails'});
const bytes=Object.fromEntries(Object.entries(files).map(([k,path])=>[k,readFileSync('scenery/'+path+'.png')]));
const art=Object.fromEntries(await Promise.all(Object.entries(bytes).map(async ([k,b])=>[k,await loadImage(b)])));
const screen=createCanvas(1920,1080),pen=screen.getContext('2d'),mini=createCanvas(640,360),thumb=mini.getContext('2d');
thumb.imageSmoothingQuality='high';
const video=process.argv.includes('--video'),htmlOnly=process.argv.includes('--html');
const ff=video&&spawn('ffmpeg',['-loglevel','error','-y','-f','rawvideo','-pix_fmt','rgba','-s','1920x1080','-r','24','-i','pipe:0','-pix_fmt','yuv420p','-c:v','libx264','-preset','veryfast','-crf','16','-movflags','+faststart','-an',dir+'atlas.mp4'],{stdio:['pipe','ignore','inherit']});
const done=video&&once(ff,'close');
const thumbs={};
const modes=[['field',0],['encounter',2],['squad',4]];
for(const [name] of modes)mkdirSync(dir+name,{recursive:true});
for(const [key] of roads){
 const view=roadStage(key,art,createCanvas,heroes);
 thumbs[key]={};
 for(const [name,count] of modes){
  view(pen,0,count);
  if(!htmlOnly)writeFileSync(dir+name+'/'+key+'.png',screen.toBuffer('image/png'));
  thumb.drawImage(screen,0,0,640,360);
  thumbs[key][count]='data:image/jpeg;base64,'+mini.toBuffer('image/jpeg',91).toString('base64');
 }
 console.log(key);
 if(video&&key!=='hearth')for(let k=0;k<96;k++){
  view(pen,k/24,2);
  if(!ff.stdin.write(Buffer.from(screen.data())))await once(ff.stdin,'drain');
 }
}
if(video){ff.stdin.end();if((await done)[0]!==0)throw Error('ffmpeg')}
const uri=b=>'data:image/png;base64,'+b.toString('base64');
if(existsSync('road.html')){
 const images=Object.fromEntries(Object.entries(bytes).map(([k,b])=>[k,uri(b)]));
 const team=heroes.map(a=>({image:uri(a.image.toBuffer('image/png')),foot:a.foot}));
 writeFileSync(dir+'index.html',read('road.html').replace('/*ART*/',()=>JSON.stringify({images,team,thumbs})).replace('/*STAGE*/',()=>stage));
}

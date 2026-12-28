import {readFileSync,writeFileSync,mkdirSync,existsSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import {createRequire} from 'node:module';
import {once} from 'node:events';
import {spawn} from 'node:child_process';
process.chdir(fileURLToPath(new URL('../',import.meta.url)));
const dir='../../../output/direction/wardrobe-1227/wind3d/';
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
const target='../../../Assets/Game/03.Resources/Art/WindStudy/';
for(const [i,h] of heroes.entries()){
 writeFileSync(target+'Hero'+i+'.png',h.image.toBuffer('image/png'));
 console.log(i,h.image.width,h.foot)
}

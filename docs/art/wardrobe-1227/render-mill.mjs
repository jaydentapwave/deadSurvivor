// Offline export: use the same renderer and source layers as the local viewer.
import {readFileSync,writeFileSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import {createRequire} from 'node:module';
import {once} from 'node:events';
import {spawn} from 'node:child_process';
process.chdir(fileURLToPath(new URL('.',import.meta.url)));
const dir='../../../output/direction/wardrobe-1227/eclipse/';
const {createCanvas,loadImage}=createRequire(process.cwd()+'/'+dir+'render/package.json')('@napi-rs/canvas');
const read=f=>readFileSync(f,'utf8');
const scenery=Object.fromEntries(await Promise.all(['terrace','slime','sails'].map(async k=>[k,await loadImage('scenery/eclipse/'+k+'.png')])));
const imgs=await Promise.all(['men-A','men-B','roster','courier'].map(n=>loadImage('../reference/hd-pixel-1227/images/'+n+'.png')));
const assets=JSON.parse(read('../../../Assets/Game/03.Resources/Resources/Data/Stage/stage_1_1.json'));
const layout={spots:assets.partySpots,lengths:[assets.zones[0].length],depth:assets.laneZMax-assets.laneZMin};
const parts=read('parts.js').replace(/const canvas=.*?;/,'const canvas=(w=size,h=size)=>createCanvas(w,h);');
const maps=read('maps.js').replace(/const foes=[\s\S]*?const unitScale/,'const unitScale').split('function drawWave')[0];
const teamFn=read('field.js').split('// Keep light')[0].split('function makeTeam()')[1];
const setup=new Function('createCanvas','imgs','scenery','layout',[
 parts,maps,read('mill.js'),
 'const mode="party",blank=who=>({who,suit:who,hair:0,eye:0,fabric:0,flip:false}),current={...blank(11),suit:0},output=assemble;',
 'function makeTeam()'+teamFn,
 'cuts.forEach(([n],i)=>cut(imgs[n],i));const view=millRenderer(scenery,canvas);return [view,view.actors(makeTeam(),meadowFormation(formation(0)),true)];'
].join('\n'));
const [view,units]=setup(createCanvas,imgs,scenery,layout);
const screen=createCanvas(1672,941),pen=screen.getContext('2d');
for(const [name,actors] of [['field',[]],['battle',units]]){
 view.frame(pen,0,actors);
 writeFileSync(dir+name+'.png',screen.toBuffer('image/png'));
}
if(process.argv.includes('--video')){
 const ff=spawn('ffmpeg',['-loglevel','error','-y','-f','rawvideo','-pix_fmt','rgba','-s','1672x941','-r','24','-i','pipe:0','-vf','pad=1672:942:0:0','-pix_fmt','yuv420p','-c:v','libx264','-preset','veryfast','-crf','16','-movflags','+faststart','-an',dir+'windmill.mp4'],{stdio:['pipe','ignore','inherit']});
 const done=once(ff,'close');
 for(let k=0;k<288;k++){
  view.frame(pen,k/24,units);
  if(!ff.stdin.write(Buffer.from(screen.data())))await once(ff.stdin,'drain');
 }
 ff.stdin.end();if((await done)[0]!==0)throw Error('ffmpeg');
}

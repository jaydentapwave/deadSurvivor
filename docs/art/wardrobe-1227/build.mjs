import {readFileSync,writeFileSync,mkdirSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
process.chdir(fileURLToPath(new URL('.',import.meta.url)));
const read=f=>readFileSync(f,'utf8'),png=f=>'data:image/png;base64,'+readFileSync(f+'.png').toString('base64');
const data=['men-A','men-B','roster','courier'].map(n=>png('../reference/hd-pixel-1227/images/'+n));
const plates=['scenery/','scenery/hd/'].map(dir=>['meadow','lake','maple','harbor'].map(n=>png(dir+n)));
const resources='../../../Assets/Game/03.Resources/';
const stage=JSON.parse(read(resources+'Resources/Data/Stage/stage_1_1.json'));
const rules=JSON.parse(read(resources+'Resources/Data/Lab/classless_rules.json'));
const zones=['z1','z2','z3','z4'].map(id=>stage.zones.find(z=>z.id===id));
plates.push(zones.map(z=>png('scenery/maps/'+z.background)));
const layout={
 spots:stage.partySpots, depth:stage.laneZMax-stage.laneZMin,
 lengths:zones.map(z=>z.length),
 waves:zones.map(z=>rules.battles.find(b=>b.id===z.id).waves.at(-1).enemies.flatMap(e=>Array(e.count).fill(e.monster))),
 sprites:Object.fromEntries(['slime','mushroom','boar'].map(k=>[k,png(resources+'Art/AIGenerated/Monsters/HD2D8/'+k+'_right')]))
};
const millSources=Object.fromEntries(['terrace','sails','slime'].map(k=>[k,png('scenery/eclipse/'+k)]));
const out=read('ui.html')
 .replace('</style>',()=>read('compact.css')+read('field.css')+'</style>')
 .replace('__FIELD__',()=>read('field.html'))
 .replace('__FOREST__',()=>png('forest'))
 .replace('__IMAGES__',()=>JSON.stringify(data))
 .replace('__PLATES__',()=>JSON.stringify(plates))
 .replace('__LAYOUT__',()=>JSON.stringify(layout))
 .replace('__MILL__',()=>JSON.stringify(millSources))
 .replace('__CODE__',()=>['parts.js','maps.js','mill.js','mill-ui.js','field.js','app.js'].map(read).join('\n'));
const dir='../../../output/direction/wardrobe-1227';
mkdirSync(dir,{recursive:true});writeFileSync(dir+'/index.html',out);

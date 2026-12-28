// From project root. One file for direct offline playback.
const fs=require('node:fs'),{createHash}=require('node:crypto');
const target='output/direction/forest-fx-ot-1228', base='Assets/Game/03.Resources/Art/AIGenerated/Resources/Art/';
const files={};
for(const zone of ['road','brook','mine','shrine','camp'])files[zone]=base+'ForestCast/fp_road'+(zone==='road'?'':'_'+zone)+'.png';
for(const person of ['guide','porter','gatherer','courier'])files[person]=base+'ForestMotion/motion_'+person+'.png';
for(const foe of ['marten','toad','mantis'])files[foe]=base+'ForestMotion/foe_'+foe+'.png';
const assets={},manifest=[];
for(const [key,file] of Object.entries(files)){
 const data=fs.readFileSync(file);
 assets[key]='data:image/png;base64,'+data.toString('base64');
 manifest.push(createHash('sha256').update(data).digest('hex')+'  '+file);
}
const read=name=>fs.readFileSync(__dirname+'/'+name,'utf8');
const page=read('view.html').replace('/*SOURCE*/',()=>read('../forest-fx-1228/effects.js')+'\n'+read('light.js')+'\n'+read('viewer.js')).replace('/*IMAGES*/',()=>JSON.stringify(assets));
fs.mkdirSync(target,{recursive:true});
fs.writeFileSync(target+'/index.html',page);
fs.writeFileSync(__dirname+'/inputs.sha256',manifest.join('\n')+'\n');
console.log('Built',target,Object.keys(files).length);

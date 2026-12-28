const fs=require('node:fs'),path=require('node:path');
const base='Assets/Game/03.Resources/Art/AIGenerated/Resources/Art/';
const input=[base+'ForestCast/fp_road',...['porter','guide','gatherer','courier'].map(k=>__dirname+'/../forest-rig-1228/baseline/motion_'+k)];
const data=input.map(n=>'data:image/png;base64,'+fs.readFileSync(n+'.png').toString('base64'));
const dest='output/direction/forest-motion-1228';
fs.mkdirSync(dest,{recursive:true});
fs.writeFileSync(dest+'/index.html',fs.readFileSync(path.join(__dirname,'view.html'),'utf8').replace('__FILES__',JSON.stringify(data)));

const fs=require('fs');
const base='Assets/Game/03.Resources/Art/AIGenerated/Resources/Art/';
const paths=['ForestCast/fp_road',...['marten','mantis','pangolin','toad','rail','ant'].map(k=>'ForestMotion/foe_'+k)];
const dest='output/direction/forest-live-1228';
fs.mkdirSync(dest,{recursive:true});
const files=paths.map(p=>'data:image/png;base64,'+fs.readFileSync(base+p+'.png').toString('base64'));
fs.writeFileSync(dest+'/index.html',fs.readFileSync(__dirname+'/foes.html','utf8').replace('__FILES__',JSON.stringify(files)));

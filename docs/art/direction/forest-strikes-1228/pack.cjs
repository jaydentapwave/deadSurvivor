const fs=require('node:fs'),crypto=require('node:crypto');
const dest='output/direction/forest-strikes-1228',root='Assets/Game/03.Resources/',art=root+'Art/AIGenerated/Resources/Art/';
const images={},stats=[],hash=[];
function read(file){
 const data=fs.readFileSync(file);
 hash.push(crypto.createHash('sha256').update(data).digest('hex')+'  '+file);
 return data;
}
for(const key of ['road','brook','shrine','camp','mine','porter','guide','courier','gatherer','marten','mantis','toad','pangolin']){
 const prefix=['road','brook','shrine','camp','mine'].includes(key)?'ForestCast/fp_road'+(key==='road'?'':'_'+key):
 'ForestMotion/'+(['marten','mantis','toad','pangolin'].includes(key)?'foe_':'motion_')+key;
 images[key]='data:image/png;base64,'+read(art+prefix+'.png').toString('base64');
}
for(const id of ['sword','axe','spear','mace','shortbow','firestaff']){
 const dir=root+'Resources/Data/'+(['mace','spear'].includes(id)?'Lab/':'')+'Item/';
 const {name,mode,interval}=JSON.parse(read(dir+id+'.json'));stats.push({id,name,mode,interval});
}
const local=n=>fs.readFileSync(__dirname+'/'+n,'utf8');
const html=local('index.html').replace('/*PACK*/',()=>'const images='+JSON.stringify(images)+',stats='+JSON.stringify(stats)+';\n'+local('marks.js')+'\n'+local('stage.js'));
fs.mkdirSync(dest,{recursive:true});fs.writeFileSync(dest+'/index.html',html);
fs.writeFileSync(__dirname+'/inputs.sha256',hash.join('\n')+'\n');

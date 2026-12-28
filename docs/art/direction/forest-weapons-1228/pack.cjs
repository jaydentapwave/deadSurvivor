const fs=require('node:fs'),crypto=require('node:crypto');
const dest='output/direction/forest-weapons-1228',root='Assets/Game/03.Resources/',art=root+'Art/AIGenerated/Resources/Art/';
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
const ids=['sword','axe','spear','mace','shortbow','firestaff',
 'greatsword','lighthammer','longbow','crossbow','repeater','throwingknife',
 'starorb','wand','stormtome','meteorstaff','relic','chalice','censer','harp'];
const {rows}=JSON.parse(read(root+'Resources/Data/Lab/weapon_basics.json'));
if(ids.slice().sort().join()!==rows.map(r=>r.itemId).sort().join())throw Error('Refresh weapon roster');
for(const id of ids){
 const lab=fs.existsSync(root+'Resources/Data/Lab/Item/'+id+'.json');
 const k=lab?'lab_weapon_'+id:id;
 images[id]='data:image/png;base64,'+read(root+'Art/AIGenerated/'+(lab?'LabWeapons/':'Items/')+k+'/'+k+'.png').toString('base64');
 const dir=root+'Resources/Data/'+(lab?'Lab/':'')+'Item/';
 const {name,mode,interval}=JSON.parse(read(dir+id+'.json'));const {tags}=rows.find(r=>r.itemId===id);
 const group=['melee','physical','magic','heal'].findIndex(tag=>tags.includes(tag));
 if(group<0)throw Error('Unknown family '+id);
 stats.push({id,name,mode,interval,group});
}
const hits={};
for(const key of ['lena','bruno','bolt','mira'])hits[key]=read(root+'Resources/Audio/Skills/'+key+'_impact.wav').toString('base64');
const local=n=>fs.readFileSync(__dirname+'/'+n,'utf8');
const html=local('index.html').replace('/*PACK*/',()=>'const images='+JSON.stringify(images)+',stats='+JSON.stringify(stats)+',hits='+JSON.stringify(hits)+';\n'+local('../forest-strikes-1228/marks.js')+'\n'+local('weapons.js')+'\n'+local('stage.js')+'\n'+local('impact.js')+'\n'+local('armory.js'));
fs.mkdirSync(dest,{recursive:true});fs.writeFileSync(dest+'/index.html',html);
fs.writeFileSync(__dirname+'/inputs.sha256',hash.join('\n')+'\n');

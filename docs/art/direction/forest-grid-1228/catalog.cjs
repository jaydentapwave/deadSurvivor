const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const r='Assets/Game/03.Resources/', read=p=>JSON.parse(fs.readFileSync(p,'utf8'));
const changes={
 firestaff:['1','1','1','1'],meteorstaff:['1','1','1'],wand:['1','1','1'],quiver:['1','1'],
 axe:['11','10','10'],banner:['11','10','10'],lantern:['11','11'],censer:['11','11'],
 leather:['111','010'],robe:['111','010'],vestment:['111','010']
};
const all=[];
const offers=read(r+'Resources/Data/Lab/classless_rules.json').offerItems;
for(const lab of [false,true]){
 const dir=r+'Resources/Data/'+(lab?'Lab/':'')+'Item/';
 for(const file of fs.readdirSync(dir).filter(s=>s.endsWith('.json')).sort()){
  const {id,name,mode,icon,shape}=read(dir+file);
  const folder=r+'Art/AIGenerated/'+(lab?'LabWeapons':'Items')+'/'+icon+'/';
  const png=folder+icon+'.png';
  all.push({id,name,mode,shape,offer:offers.includes(id),file:dir+file,png,source:folder+'source.txt'});
 }
}
const cells=rows=>rows.flatMap((s,y)=>[...s].flatMap((v,x)=>v==='1'?[{x,y}]:[]));
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const archive=__dirname+'/before.json';
if(require.main===module && !fs.existsSync(archive)){
 const before={};
 for(const id in changes){
  const {shape,file,png,source}=all.find(t=>t.id===id);
  before[id]={shape,original:fs.readFileSync(png).toString('base64'),files:[file,png,source].map(hash)};
 }
 fs.writeFileSync(archive,JSON.stringify(before,null,2)+'\n',{flag:'wx'});
}
module.exports={all,cells,changes,hash,archive};

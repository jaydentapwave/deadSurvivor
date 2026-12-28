const fs=require('node:fs'),assert=require('node:assert/strict');
const root=__dirname,prev=root+'/../forest-pack-grid/',v2=root+'/../forest-pack-4x4/';
const read=f=>fs.readFileSync(f,'utf8'),dataDir='Assets/Game/03.Resources/Resources/Data/';
const {fit,attack}=require(prev+'engine.js');
const {all}=require('../../art/direction/forest-grid-1228/catalog.cjs');
const basics=JSON.parse(read(dataDir+'Lab/weapon_basics.json')).rows;
const roles=require('./roles.json');
const doc=read(v2+'index.html');
const base=JSON.parse(doc.split('const {list,stats,portraits}=')[1].split(';\n')[0]);
const list=base.list.map(t=>{
 const current=all.find(a=>a.id===t.id),d=JSON.parse(read(current.file));
 const basic=basics.find(b=>b.itemId===t.id);
 assert.deepEqual([current.name,current.offer,d.mode,d.bonusNeedsAdjacent?d.bonusTarget:null],[t.name,t.offer,t.mode,t.target]);
 const [dim,role,reason]=roles[t.id];
 const effect=basic?'기본 위력 '+basic.power+' · 간격 '+basic.interval+'초 · 사거리 '+basic.range+'m':'';
 const cells=Array.from({length:t.w*t.h},(_,i)=>[i%t.w,Math.floor(i/t.w)]);
 return {...t,cells,initial:t.prior,prior:[t.w,t.h],w:+dim[0],h:+dim[1],role,reason,effect};
});
assert.equal(list.length,44);assert.equal(all.length,44);assert.equal(Object.keys(roles).length,44);
const offers=list.filter(t=>t.offer);
assert.equal(offers.length,13);
const stats=[];
for(const n of [4,5]){
 const sets=[];
 function visit(start,sel){
  if(sel.length===n){if(sel.some(attack))sets.push(sel);return}
  for(let i=start;i<offers.length;i++)visit(i+1,[...sel,offers[i]]);
 }
 visit(0,[]);
 const rows=[0,1,2].map(()=>({count:0,area:0,gain:0,loss:0}));
 for(const set of sets){
  const outcomes=[set,set,set.map(t=>t.id==='chainmail'?{...t,h:3}:t)].map((items,i)=>{
   if(items.reduce((a,t)=>a+(i?t.w*t.h:t.cells.length),0)<=16)rows[i].area++;
   const ok=!!fit(items,!!i,4,false);
   if(ok)rows[i].count++;
   return ok;
  });
  for(const i of [1,2]){
   if(outcomes[i]&&!outcomes[i-1])rows[i].gain++;
   if(!outcomes[i]&&outcomes[i-1])rows[i].loss++;
  }
 }
 stats.push({n,total:sets.length,rows});
}
const source=read(prev+'app.js'),portrait=source.slice(source.indexOf('function portrait('),source.indexOf('Promise.all(list.map'));
const old=read(v2+'app.js'),compact=old.slice(old.indexOf('function compact('),old.indexOf('function renderGroups('));
const data=JSON.stringify({list,stats,portraits:base.portraits});
const bg='data:image/png;base64,'+fs.readFileSync('Assets/Game/03.Resources/Art/AIGenerated/Resources/Art/ForestCast/fp_road.png').toString('base64');
const page=read(root+'/view.html').replace('__BG__',()=>bg).replace('__DATA__',()=>data)
 .replace('__ENGINE__',()=>read(prev+'engine.js')).replace('__APP__',()=>portrait+compact+read(root+'/app.js'));
fs.writeFileSync(root+'/index.html',page);
fs.writeFileSync(root+'/counts.json',JSON.stringify(stats,null,2)+'\n');
console.log(JSON.stringify(stats));

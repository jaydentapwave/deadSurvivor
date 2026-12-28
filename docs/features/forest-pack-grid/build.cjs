const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const {all}=require('../../art/direction/forest-grid-1228/catalog.cjs'),{fit,attack}=require('./engine.js');
const root=__dirname, read=p=>fs.readFileSync(p,'utf8'),url=p=>'data:image/png;base64,'+fs.readFileSync(p).toString('base64');
const dimensions={
 '11':'ring amulet crystal feather whetstone pierce',
 '12':'throwingknife quiver split rosary',
 '13':'sword wand mace scope',
 '14':'firestaff meteorstaff spear greatsword',
 '22':'ironshield gauntlet helmet hat lantern censer bell orb spellbook scripture relic chalice starorb stormtome lighthammer harp',
 '23':'axe banner shortbow crossbow repeater chainmail leather robe vestment',
 '24':'longbow'
};
const list=[];
for(const [sz,ids] of Object.entries(dimensions)){
 for(const id of ids.split(' ')){
  const t=all.find(a=>a.id===id),d=JSON.parse(read(t.file));
  const {name,offer,mode,shape}=t;
  list.push({id,name,offer,mode,w:+sz[0],h:+sz[1],cells:shape.map(a=>[a.x,a.y]),target:d.bonusNeedsAdjacent?d.bonusTarget:null,png:url(t.png)});
 }
}
assert.equal(new Set(list.map(t=>t.id)).size,44);assert.equal(list.length,44);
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
 const rows=[[false,4,true],[true,4,false],[true,4,true],[true,5,false],[true,5,true],[true,6,false],[true,6,true]].map(([rect,width,rotate])=>{
  let count=0,area=0;
  for(const set of sets){
    if(set.reduce((a,t)=>a+(rect?t.w*t.h:t.cells.length),0)<=width*4)area++;
    if(fit(set,rect,width,rotate))count++;
  }
  return {rect,width,rotate,count,area};
 });
 stats.push({n,total:sets.length,rows});
 console.log(n,sets.length,rows.map(t=>[t.count,t.area]));
}
fs.writeFileSync(root+'/counts.json',JSON.stringify(stats,null,2)+'\n');
if(!fs.existsSync(root+'/view.html'))process.exit(0);
const cast='Assets/Game/03.Resources/Art/AIGenerated/Resources/Art/ForestCast/';
const portraits=['porter','guide','gatherer','courier'].map(name=>url(cast+'fp_'+name+'.png'));
const sword=url(path.join(root,'../../art/direction/forest-gear-1228/icons/sword.png'));
list.find(t=>t.id==='sword').sample=sword;
const data=JSON.stringify({list,stats,portraits});
const html=read(root+'/view.html').replace('__BG__',()=>url(cast+'fp_road.png')).replace('__DATA__',()=>data)
 .replace('__ENGINE__',()=>read(root+'/engine.js')).replace('__APP__',()=>read(root+'/app.js'));
fs.writeFileSync(root+'/index.html',html);

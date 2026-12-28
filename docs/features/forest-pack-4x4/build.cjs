const fs=require('node:fs'),assert=require('node:assert/strict');
const root=__dirname,prev=root+'/../forest-pack-grid/';
const read=f=>fs.readFileSync(f,'utf8'),image=f=>'data:image/png;base64,'+fs.readFileSync(f).toString('base64');
const html=read(prev+'index.html');
const base=JSON.parse(html.split('const {list,stats,portraits}=')[1].split(';\n')[0]);
const sizes=require('./sizes.json');
const list=[];
for(const [dim,names] of Object.entries(sizes)){
 for(const id of names.split(' ')){
  const t=base.list.find(e=>e.id===id);
  const cells=Array.from({length:t.w*t.h},(_,i)=>[i%t.w,Math.floor(i/t.w)]);
  list.push({...t,cells,prior:[t.w,t.h],w:+dim[0],h:+dim[1]});
 }
}
assert.equal(list.length,44);assert.equal(new Set(list.map(t=>t.id)).size,44);
const {fit,attack}=require(prev+'engine.js');
const stats=[];
for(const n of [4,5]){
 const offers=list.filter(t=>t.offer),sets=[];
 function visit(start,sel){
  if(sel.length===n){if(sel.some(attack))sets.push(sel);return}
  for(let i=start;i<offers.length;i++)visit(i+1,[...sel,offers[i]]);
 }
 visit(0,[]);
 const rows=[false,true].map(rect=>{
  let count=0,area=0;
  for(const set of sets){
   if(set.reduce((a,t)=>a+(rect?t.w*t.h:t.cells.length),0)<=16)area++;
   if(fit(set,rect,4,false))count++;
  }
  return {rect,count,area};
 });
 stats.push({n,total:sets.length,rows});
}
console.log(JSON.stringify(stats));
const source=read(prev+'app.js'),portrait=source.slice(source.indexOf('function portrait('),source.indexOf('Promise.all(list.map'));
const data=JSON.stringify({list,stats,portraits:base.portraits});
const bg=image('Assets/Game/03.Resources/Art/AIGenerated/Resources/Art/ForestCast/fp_road.png');
const page=read(root+'/view.html').replace('__BG__',()=>bg).replace('__DATA__',()=>data)
 .replace('__ENGINE__',()=>read(prev+'engine.js')).replace('__APP__',()=>portrait+read(root+'/app.js'));
fs.writeFileSync(root+'/index.html',page);
fs.writeFileSync(root+'/counts.json',JSON.stringify(stats,null,2)+'\n');

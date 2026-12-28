'use strict';
// Entries have one starting orientation. Board coordinates use the top left as the origin.
function footprint(item,rect,rotation=0){
 let points=rect?Array.from({length:item.w*item.h},(_,i)=>[i%item.w,Math.floor(i/item.w)]):item.cells;
 for(let i=0;i<rotation;i++){
  const bottom=Math.max(...points.map(a=>a[1]));
  points=points.map(([x,y])=>[bottom-y,x]);
 }
 return {points,w:Math.max(...points.map(a=>a[0]))+1,h:Math.max(...points.map(a=>a[1]))+1};
}
function choices(item,rect,width,rotate){
 const out=[],seen=new Set();
 for(let r=0;r<(rotate?4:1);r++){
  const {points,w,h}=footprint(item,rect,r);
  for(let y=0;y<=4-h;y++)for(let x=0;x<=width-w;x++){
   const mask=points.reduce((m,[i,j])=>m|(1<<((y+j)*width+x+i)),0);
   if(!seen.has(mask)){seen.add(mask);out.push({x,y,r,mask})}
  }
 }
 return out;
}
// Exhaustive for the illustrated combinations. Memoization merges identical occupied cells.
function fit(items,rect,width,rotate){
 const rows=items.map(t=>({id:t.id,n:rect?t.w*t.h:t.cells.length,opts:choices(t,rect,width,rotate)}))
   .sort((a,b)=>a.opts.length-b.opts.length||b.n-a.n);
 if(rows.reduce((s,t)=>s+t.n,0)>width*4)return null;
 const failed=rows.map(()=>new Set()),result={};
 function visit(i,mask){
  if(i===rows.length)return true;
  if(failed[i].has(mask))return false;
  for(const {x,y,r,mask:m} of rows[i].opts){
   if(!(m&mask)&&visit(i+1,mask|m)){result[rows[i].id]={x,y,r};return true}
  }
  failed[i].add(mask);return false;
 }
 return visit(0,0)?result:null;
}
function canDrop(items,board,id,pos,rect,width){
 const hit=new Set();
 for(const [key,p] of Object.entries(board)){
  if(key===id)continue;
  for(const [x,y] of footprint(items[key],rect,p.r).points)hit.add((p.y+y)*width+p.x+x);
 }
 for(const [x,y] of footprint(items[id],rect,pos.r).points){
  const a=pos.x+x,b=pos.y+y;
  if(a<0||b<0||a>=width||b>=4||hit.has(b*width+a))return false;
 }
 return true;
}
function attack(t){return !['passive','heal','healArea'].includes(t.mode)}
function adjacent(items,board,rect){
 const cells=Object.entries(board).map(([id,p])=>[items[id],footprint(items[id],rect,p.r).points.map(([u,v])=>[p.x+u,p.y+v])]);
 const links=[];
 for(const [a,pa] of cells)if(a.target)for(const [b,pb] of cells){
  if(a.id===b.id||!(a.target==='attack'?attack(b):a.target===b.mode))continue;
  if(pa.some(([x,y])=>pb.some(([u,v])=>Math.abs(x-u)+Math.abs(y-v)===1)))links.push([a.id,b.id]);
 }
 return links;
}
if(typeof module!=='undefined')module.exports={footprint,fit,choices,canDrop,attack,adjacent};

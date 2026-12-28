const bank={},parts=[];
const ready=(async()=>{parts.push(...(await (await fetch("patterns.json")).json()).parts);
await Promise.all(['mix','town','roam'].map(async k=>{bank[k]=new Image;bank[k].src=k+'.png';await bank[k].decode()}))})();
function piece(ctx,n,dx=0,dy=0,split=0){
const p=parts[n],pts=p.points;
ctx.save();ctx.translate(dx,dy);
if(split){ctx.beginPath();ctx.rect(split===1?0:196,0,196,724);ctx.clip()}
ctx.beginPath();for(let i=0;i<pts.length;i+=2){const x=pts[i];ctx.lineTo(n<4&&x===0?-18:n<4&&x===396?414:x,pts[i+1])}ctx.closePath();ctx.clip();
ctx.drawImage(bank[p.sheet],-p.x,0);
ctx.restore()
}

const bank={},parts=[];
const ready=(async()=>{parts.push(...(await (await fetch("patterns.json")).json()).parts);
await Promise.all(['mix','town','roam'].map(async k=>{bank[k]=new Image;bank[k].src=k+'.png';await bank[k].decode()}))})();
function piece(ctx,n,dx=0,dy=0,split=0){
const p=parts[n],pts=p.points;
ctx.save();ctx.translate(dx,dy);
if(split){ctx.beginPath();ctx.rect(split===1?0:196,0,196,724);ctx.clip()}
ctx.beginPath();for(let i=0;i<pts.length;i+=2)ctx.lineTo(pts[i],pts[i+1]);ctx.closePath();ctx.clip();
ctx.drawImage(bank[p.sheet],-p.x,0);
ctx.restore()
}
function paint(ctx,str){
const [h,t,b,f]=Array.from(str,Number);
const ankle=[[132,252],[136,246],[149,251],[134,245]][b],shoe=[[132,252],[136,246],[149,251],[137,250]][f];
const dy=[0,0,0,0][b]-[0,0,0,0][f];
piece(ctx,16,ankle[0]-136,0);piece(ctx,17,ankle[1]-250,0);
if(b===0)piece(ctx,18,0,-40);piece(ctx,b+8);
piece(ctx,f+12,ankle[0]-shoe[0],dy,1);piece(ctx,f+12,ankle[1]-shoe[1],dy,2);
piece(ctx,t+4);piece(ctx,h);
}

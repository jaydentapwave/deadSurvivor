// Full poses on a 20 Hz timeline. Offsets are in native sprite pixels.
// Moving layers are placed, never stretched. Boots and leg silhouettes stay planted.
function sample(i,tick){
 const {cycles,offsets,frames,blinks}=motion;
 const key=Math.floor(((tick+offsets[i])%cycles[i])*24/cycles[i]);
 let lid=0;
 for(let j=3*i;j<3*i+3;j++){
  const t=tick%240-blinks[j];
  if(t>=0&&t<4)lid=t===0||t===3?1:2;
 }
 return {key,lid,pose:frames.slice(6*key,6*key+6)};
}
function idle(ctx,str,i,tick){
 const [h,t,b,f]=Array.from(str,Number);
 const {lid,pose:[tx,ty,hx,hy,bx,by]}=sample(i,tick);
 const ankle=[[132,252],[136,246],[149,251],[134,245]][b],shoe=[[132,252],[136,246],[149,251],[137,250]][f];
 ctx.clearRect(0,0,432,724);ctx.save();ctx.translate(18,0);
 ctx.drawImage(insets,0,b*181,396,181,0,423,396,181);
 piece(ctx,16,ankle[0]-136);piece(ctx,17,ankle[1]-250);
 if(b===0)piece(ctx,18,0,-48);

 piece(ctx,b+8);
 piece(ctx,f+12,ankle[0]-shoe[0],0,1);piece(ctx,f+12,ankle[1]-shoe[1],0,2);
 // Extra overlap under the shoulder keeps the strap joined during the follow-through.
 ctx.save();ctx.beginPath();ctx.rect(0,370+by,101+bx,139);ctx.clip();piece(ctx,4+t,bx,by);ctx.restore();
 ctx.fillStyle='#643527';ctx.fillRect(183+tx,323+ty,57,24);
 piece(ctx,4+t,tx,ty);piece(ctx,h,hx,hy);
 if(lid)ctx.drawImage(eyes,(lid-1)*188,h*90,188,90,140+hx,210+hy,188,90);
 ctx.restore();
}

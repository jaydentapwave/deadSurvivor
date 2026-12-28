// Run from the Unity project root. Evaluation only, no Assets writes.
const fs=require('fs'),path=require('path'),assert=require('node:assert/strict');
const {actors,split,joints,order}=require('./parts.cjs'),{skeleton,clips:originalClips,fullClips}=require('./motion.cjs');
const party=process.argv.includes('--party');
const clips=party?fullClips:originalClips;
if(party)Object.assign(actors,require('./cast.cjs'));
const rows=Math.ceil(Object.values(clips).flat().length/8);
const tools=path.resolve('output/verification/forest-rig-1228'),work=party?tools+'/party':tools;
const out=party?'output/direction/forest-party-rig-1228':'output/direction/forest-rig-1228';
const base='Assets/Game/03.Resources/Art/AIGenerated/Resources/Art';
const {PNG}=require(tools+'/node_modules/pngjs');
const load=file=>PNG.sync.read(fs.readFileSync(file)),save=(file,p)=>fs.writeFileSync(file,PNG.sync.write(p));
const colors=fs.readFileSync(__dirname+'/../forest-motion-1228/actions.js','utf8').match(/const palette='([^']+)'/)[1].split(' ');
const palette=Object.fromEntries(colors.map((s,i)=>['0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcd'[i],parseInt(s+'ff',16)]));
const W=96,H=88;
function pack(key,img,parts){
 const a=actors[key],atlas=new PNG({width:256,height:320}),attachments={};
 let text=key+'.png\nsize: 256,320\nfilter: Nearest,Nearest\npma: false\n';
 for(const [i,[name,p]] of Object.entries(parts).entries()){
  let l=p.width,r=0,t=p.height,b=0;
  for(let j=0;j<p.width*p.height;j++)if(p.data[4*j+3]){
   const x=j%p.width,y=Math.floor(j/p.width);
   l=Math.min(l,x);r=Math.max(r,x);t=Math.min(t,y);b=Math.max(b,y);
  }
  const width=r-l+1,height=b-t+1,tx=i%4*64+2,ty=Math.floor(i/4)*80+2;
  assert(width>0&&height>0);
  const crop=new PNG({width,height});
  PNG.bitblt(p,crop,l,t,width,height,0,0);
  save(out+'/'+key+'/images/'+name+'.png',crop);
  PNG.bitblt(crop,atlas,0,0,width,height,tx,ty);
  text+=name+'\nbounds: '+[tx,ty,width,height].join(',')+'\n';
  const slot=name==='blink'?'head':name, [x,y]=a.pivots[joints.indexOf(slot)];
  (attachments[slot]??={})[name]={x:l+width/2-x,y:y-t-height/2,width,height};
 }
 const data={skeleton:{spine:'4.2.00',images:'./images/'},...skeleton(a,img,clips),
  slots:order.map(name=>({name,bone:name,attachment:name})),skins:[{name:'default',attachments}]};
 const prefix=out+'/'+key+'/'+key;
 save(prefix+'.png',atlas);fs.writeFileSync(prefix+'.atlas',text);fs.writeFileSync(prefix+'.json',JSON.stringify(data,null,1));
}
// Spine computes all world transforms and resolves slot changes. Sample at pixel
// centres using a nearest-neighbour CPU pass to keep the exact FP1 palette.
function draw(skel,texture){
 const frame=new PNG({width:W,height:H}),points={};
 for(const slot of skel.drawOrder){
  const a=slot.getAttachment(),b=slot.bone,reg=a.region;
  const ox=48+b.worldX,oy=82-b.worldY;
  points[b.data.name]=[+ox.toFixed(2),+oy.toFixed(2)];
  for(let y=0;y<H;y++)for(let x=0;x<W;x++){
   const u=x+.5-ox,v=oy-y-.5;
   const sx=Math.floor(b.a*u+b.c*v-a.x+a.width/2),sy=Math.floor(a.height/2+a.y-b.b*u-b.d*v);
   if(sx<0||sy<0||sx>=reg.width||sy>=reg.height)continue;
   const src=4*(reg.x+sx+(reg.y+sy)*texture.width);
   if(texture.data[src+3])frame.data.writeUInt32BE(texture.data.readUInt32BE(src),4*(x+y*W));
  }
 }
 return {frame,points};
}
function render(S,key,img){
 const dir=out+'/'+key+'/',prefix=dir+key,folder=work+'/'+key;
 fs.mkdirSync(folder,{recursive:true});
 const atlas=new S.TextureAtlas(fs.readFileSync(prefix+'.atlas','utf8'));
 atlas.pages[0].setTexture(new S.FakeTexture({width:256,height:320}));
 const json=new S.SkeletonJson(new S.AtlasAttachmentLoader(atlas));
 const data=json.readSkeletonData(fs.readFileSync(prefix+'.json','utf8')),skel=new S.Skeleton(data);
 const texture=load(prefix+'.png');
 const master=new PNG({width:W,height:H});
 PNG.bitblt(img,master,0,0,img.width,img.height,48-Math.floor(img.width/2),82-img.height);
 save(folder+'/ref.png',master);
 const raw=new PNG({width:8*W,height:H*rows});
 const sheet=new PNG({width:8*W,height:H*rows}),list=[];
 for(const [name,durations] of Object.entries(clips)){
  const anim=data.findAnimation(name);
  let time=0;
  for(const [idx,ms] of durations.entries()){
   skel.setToSetupPose();
   anim.apply(skel,-1,party?Math.fround(time):time+.00001,false,[],1,S.MixBlend.setup,S.MixDirection.mixIn);
   skel.updateWorldTransform(S.Physics.update);
   const {frame,points}=draw(skel,texture);
   const number=list.length;
   save(folder+'/raw'+String(number).padStart(2,'0')+'.png',frame);
   PNG.bitblt(frame,raw,0,0,W,H,number%8*W,Math.floor(number/8)*H);
   require('./polish.cjs')(frame,points,name,idx,palette,key);
   if(!number)assert(master.data.equals(frame.data),'Rest pose mismatch');
   save(folder+'/f'+String(number).padStart(2,'0')+'.png',frame);
   PNG.bitblt(frame,sheet,0,0,W,H,number%8*W,Math.floor(number/8)*H);
   list.push({name,idx,ms,points});
   time+=ms/1000;
  }
  assert(Math.abs(anim.duration-time)<.0001);
 }
 save(dir+'poses.png',sheet);save(dir+'raw.png',raw);
 fs.writeFileSync(dir+'poses.json',JSON.stringify(list));
 console.log(key,data.bones.length,'bones',data.slots.length,'slots',list.length,'samples. Rest matches.');
 return list;
}
(async()=>{
 const S=await import('file://'+tools+'/node_modules/@esotericsoftware/spine-core/dist/index.js');
 const items={};
 for(const key of Object.keys(actors)){
  fs.mkdirSync(out+'/'+key+'/images',{recursive:true});
  const img=load(base+'/ForestCast/fp_'+key+'.png');
  pack(key,img,split(key,img,palette,PNG));
  items[key]=render(S,key,img);
 }
 const template=__dirname+(party?'/party.html':'/view.html');
 if(fs.existsSync(template)){
  const urls=[base+'/ForestCast/fp_road.png',...Object.keys(items).flatMap(k=>[k==='sol'?out+'/sol/raw.png':__dirname+'/baseline/motion_'+k+'.png',out+'/'+k+'/poses.png',out+'/'+k+'/raw.png'])].map(p=>'data:image/png;base64,'+fs.readFileSync(p).toString('base64'));
  fs.writeFileSync(out+'/index.html',fs.readFileSync(template,'utf8').replace('__DATA__',JSON.stringify({items,urls,clips})));
 }
})().catch(e=>{console.error(e);process.exitCode=1});

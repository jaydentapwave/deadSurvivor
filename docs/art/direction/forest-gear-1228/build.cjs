const fs=require('node:fs'),path=require('node:path'),base=__dirname;
const read=p=>fs.readFileSync(p,'utf8');
const folder='output/direction/forest-gear-1228';
const embed=p=>'data:image/png;base64,'+fs.readFileSync(p).toString('base64');
const reference=read('output/direction/forest-cast-1228/index.html');
const extract=(s,e)=>{const x=reference.indexOf(s),y=reference.indexOf(e,x);if(x<0||y<x)throw Error(s);return reference.slice(x,y)};
const render=extract('function shadow(','const gridSize=')+'\nconst gridSize=2;\n'+extract('const {sin,cos,exp,floor,tan,PI}', 'const [modes,options,stage,place,center,help]');
const items=['sword','shortbow','firestaff','relic','chainmail'].map((id,i)=>{
 const {name,shape}=JSON.parse(read('Assets/Game/03.Resources/Resources/Data/Item/'+id+'.json'));
 const images=[folder+'/body'+i+'.png',base+'/held/'+id+'.png',base+'/icons/'+id+'.png','Assets/Game/03.Resources/Art/AIGenerated/Items/'+id+'/'+id+'.png'].map(embed);
 if(id==='firestaff'){
   const old=require('../forest-grid-1228/before.json').firestaff;
   images[2]=images[3];
   images[3]='data:image/png;base64,'+old.original;
   return {id,name,shape,oldShape:old.shape,images};
 }
 return {id,name,shape,images};
});
const back=embed('docs/art/wardrobe-1227/forestpixel/baseline/wide.png');
const html=read(base+'/view.html').replace('__RENDER__',()=>render).replace('__ASSETS__',()=>JSON.stringify({items,back}));
fs.writeFileSync(folder+'/index.html',html);

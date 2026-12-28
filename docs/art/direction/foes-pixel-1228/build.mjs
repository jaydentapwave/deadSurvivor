import {readFileSync, writeFileSync} from 'node:fs';
const dir=new URL('.',import.meta.url),out=new URL('../../../../output/direction/foes-pixel-1228/',dir);
const read=p=>readFileSync(new URL(p,dir),'utf8');
const crew=JSON.parse(read('../empty-hands-1228/crew.json')).filter((_,i)=>[0,2,3,4].includes(i));
const species=JSON.parse(read('../woodland-foes-1228/foes.json'));
const sheets=JSON.parse(read('boxes.json'));
const files=[new URL('../../wardrobe-1227/forestpixel/baseline/wide.png',dir),
 ...crew.map(t=>new URL('../empty-hands-1228/'+t.file,out)),
 ...species.map(t=>new URL('../woodland-foes-1228/'+t.file,out)),
 ...sheets.map(s=>new URL(s.file,out))];
const images=files.map((file,i)=>{
 const png=readFileSync(file);
 if(i && png[25]!==6)throw Error('Expected RGBA '+file);
 return 'data:image/png;base64,'+png.toString('base64');
});
const old=read('../woodland-foes-1228/view.html');
const lighting=old.slice(old.indexOf('function shadow('),old.indexOf('function paint('));
const html=read('view.html').replace('__LIGHT__',lighting)
 .replace('__DATA__',JSON.stringify({images,crew,species,sheets}));
writeFileSync(new URL('index.html',out),html);

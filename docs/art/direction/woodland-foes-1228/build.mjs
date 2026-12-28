import {readFileSync,writeFileSync} from 'node:fs';
const dir=new URL('.',import.meta.url);
const local=new URL('../../../../output/direction/woodland-foes-1228/',dir);
const text=path=>readFileSync(new URL(path,dir),'utf8');
const foes=JSON.parse(text('foes.json'));
const crew=JSON.parse(text('../empty-hands-1228/crew.json')).filter((_,i)=>[0,2,3,4].includes(i));
const files=[new URL('../../wardrobe-1227/forestpixel/baseline/wide.png',dir),
 ...foes.map(({file})=>new URL(file,local)),...crew.map(({file})=>new URL('../empty-hands-1228/'+file,local))];
const art=files.map((url,i)=>{
 const buf=readFileSync(url);
 if(i&&buf[25]!==6)throw Error('Expected RGBA '+url);
 return 'data:image/png;base64,'+buf.toString('base64');
});
const page=text('view.html').replace('__ART__',JSON.stringify(art))
 .replace('__FOES__',JSON.stringify(foes)).replace('__PARTY__',JSON.stringify(crew));
writeFileSync(new URL('index.html',local),page);

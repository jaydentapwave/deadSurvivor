import {readFileSync,writeFileSync} from 'node:fs';
const dir=new URL('.',import.meta.url);
const local=new URL('../../../../output/direction/sol-party-1228/',dir);
const paths=[new URL('../../wardrobe-1227/forestpixel/baseline/wide.png',dir),
 new URL('../forest-mix-1228/a.png',local),
 ...['01','02','03','04','05'].map(id=>new URL(id+'.png',local)),new URL('../forest-casual-1228/pair.png',local)];
const sources=paths.map((p,i)=>{
 const data=readFileSync(p);
 if(i&&data[25]!==6)throw Error('Expected RGBA '+p);
 return 'data:image/png;base64,'+data.toString('base64');
});
const page=readFileSync(new URL('view.html',dir),'utf8')
 .replace('__ART__',JSON.stringify(sources))
 .replace('__CREW__',readFileSync(new URL('crew.json',dir),'utf8'));
writeFileSync(new URL('index.html',local),page);

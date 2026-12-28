import {readFileSync,writeFileSync} from 'node:fs';
const dir=new URL('.',import.meta.url);
const local=new URL('../../../../output/direction/empty-hands-1228/',dir);
const crew=JSON.parse(readFileSync(new URL('crew.json',dir),'utf8'));
const paths=[new URL('../../wardrobe-1227/forestpixel/baseline/wide.png',dir),
 ...crew.map(({file})=>new URL(file,local)),new URL('../forest-casual-1228/pair.png',local)];
const sources=paths.map((p,i)=>{
 const data=readFileSync(p);
 if(i&&data[25]!==6)throw Error('Expected RGBA '+p);
 return 'data:image/png;base64,'+data.toString('base64');
});
// Share the same forest camera, exposure and placement as the previous study.
const page=readFileSync(new URL('../sol-party-1228/view.html',dir),'utf8')
 .replaceAll('솔과 숲길의 동료들','배낭을 멘 솔과 동료들')
 .replace('A 후속','빈손 시안')
 .replace('첫 칸은 A 원본입니다.','A와 01은 같은 솔의 두 복장입니다.')
 .replace('__ART__',JSON.stringify(sources))
 .replace('__CREW__',JSON.stringify(crew));
writeFileSync(new URL('index.html',local),page);

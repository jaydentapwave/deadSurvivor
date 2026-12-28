import {readFileSync,writeFileSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
const here = new URL('.',import.meta.url);
const local = new URL('../../../../output/direction/forest-casual-1228/',here);
const background = new URL('../../wardrobe-1227/forestpixel/baseline/wide.png',here);
const sources=[background,new URL('pair.png',local),new URL('../forest-duel-1228/b.png',local)];
// Bounding boxes of nontransparent pixels (alpha > 128) in the two source sheets.
const cuts=[
 [[126,131,554,674],[982,312,690,492]],
 [[85,338,427,489],[710,68,1032,767]]
];
const encoded=sources.map((url,i)=>{
 const data=readFileSync(url);
 if(data.readUInt32BE(16)!==(i?1774:1920)||data.readUInt32BE(20)!==(i?887:1080))throw Error(fileURLToPath(url));
 return 'data:image/png;base64,'+data.toString('base64');
});
const page=readFileSync(new URL('template.html',here),'utf8')
 .replace('__IMAGES__',JSON.stringify(encoded)).replace('__CUTS__',JSON.stringify(cuts));
writeFileSync(new URL('index.html',local),page);

import {readFileSync, writeFileSync} from 'node:fs';
const dir = new URL('.',import.meta.url);
const output = new URL('../../../../output/direction/bruno-forest-1228/',dir);
const files=[
 ['../../wardrobe-1227/forestpixel/baseline/wide.png',1920,1080],
 ...['mill','bridge'].map(region=>[new URL('../wardrobe-1227/regions/'+region+'/wide.png',output),1920,1080]),
 [new URL('../forest-casual-1228/pair.png',output),1774,887],
 [new URL('bruno.png',output),1254,1254]
];
const src=files.map(([file,w,h])=>{
 const data=readFileSync(new URL(file,dir));
 if(data.readUInt32BE(16)!==w||data.readUInt32BE(20)!==h)throw Error(String(file));
 return 'data:image/png;base64,'+data.toString('base64');
});
const page=readFileSync(new URL('view.html',dir),'utf8').replace('__ART__',JSON.stringify(src));
writeFileSync(new URL('index.html',output),page);

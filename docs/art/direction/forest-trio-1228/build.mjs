import {readFileSync,writeFileSync} from 'node:fs';
const here=new URL('.',import.meta.url),out=new URL('../../../../output/direction/forest-trio-1228/',here);
const read=p=>readFileSync(new URL(p,here),'utf8'),json=p=>JSON.parse(read(p));
const trio=json('sets.json'),sol=json('../empty-hands-1228/crew.json')[0];
const species=json('../woodland-foes-1228/foes.json').slice(0,2),sheets=json('../foes-pixel-1228/boxes.json').slice(0,1);
const files=[new URL('../../wardrobe-1227/forestpixel/baseline/wide.png',here),
 new URL('../empty-hands-1228/00.png',out),new URL('../foes-pixel-1228/shade.png',out),
 ...trio.map(s=>new URL(s.file,out))];
const images=files.map((f,i)=>{
 const png=readFileSync(f);
 if(i&&png[25]!==6)throw Error('Expected RGBA '+f);
 return 'data:image/png;base64,'+png.toString('base64');
});
const old=read('../woodland-foes-1228/view.html'),pixel=read('../foes-pixel-1228/view.html');
const oldRender=old.slice(old.indexOf('function shadow('),old.indexOf('function paint('))+
 pixel.slice(pixel.indexOf('const cache='),pixel.indexOf('function render(')).replaceAll('art[11+k]','art[2]');
const html=read('view.html').replace('__OLD__',oldRender).replace('__DATA__',JSON.stringify({trio,images,species,sheets,sol}));
writeFileSync(new URL('index.html',out),html);

import {readFileSync,writeFileSync,mkdirSync} from 'node:fs';
const here=new URL('.',import.meta.url),out=new URL('../../../../output/direction/forest-cast-1228/',here);
const read=p=>readFileSync(new URL(p,here),'utf8');
const {sheets,cast,pairs}=JSON.parse(read('cast.json'));
const files=['../../wardrobe-1227/forestpixel/baseline/wide.png',...sheets];
const images=files.map((p,i)=>{
 const buf=readFileSync(new URL(p,here));
 if(i && buf[25]!==6)throw Error('Expected RGBA '+p);
 return 'data:image/png;base64,'+buf.toString('base64');
});
// Read only the selected trio's renderer. Keep palette, alpha sampling,
// foot shadows and camera equations identical across both previews.
function part(path,a,b){
 const text=read(path),start=text.indexOf(a),end=text.indexOf(b,start+1);
 if(start<0||end<=start)throw Error('Missing renderer section '+a);
 return text.slice(start,end);
}
const shadow=part('../woodland-foes-1228/view.html','function shadow(','function actor(');
const renderer=part('../forest-trio-1228/view.html','const gridSize=', 'const get=id=>');
if(!renderer.includes('src=art[3+s]'))throw Error('Check the sprite input mapping');
const display=shadow+renderer.replace('src=art[3+s]','src=art[1+cast[j].src]');
const html=read('view.html').replace('__DISPLAY__',display)
 .replace('__DATA__',JSON.stringify({images,cast,pairs}));
mkdirSync(out,{recursive:true});
writeFileSync(new URL('index.html',out),html);

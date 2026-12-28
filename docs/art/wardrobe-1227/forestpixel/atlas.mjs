// Original, tileable palette patterns for ForestPixel. Coordinates start at the top left.
import {writeFileSync,mkdirSync} from 'node:fs';
import {deflateSync,crc32} from 'node:zlib';
import {fileURLToPath} from 'node:url';
const target=new URL('../../../../Assets/Game/03.Resources/Art/ForestPixel/',import.meta.url);
mkdirSync(target,{recursive:true});
const width=512,height=256,N=128,rgb=Buffer.alloc(width*height*3);
let seed=27122026;
function roll(n){seed=(Math.imul(seed,1664525)+1013904223)>>>0;return Math.floor(n*seed/4294967296)}
const swatch=hex=>hex.split(' ').map(c=>parseInt(c,16));
const oak=swatch('221824 41232a 62332a 81412b 9b5631 bd743e d49453 f2be70');
const granite=swatch('242334 383542 514952 655b59 837364 a38e73 c5b083 e7ce93');
const cedar=swatch('281c29 40262b 583128 75472f 995532 b8703f d9894b efb76b');
const lichen=swatch('26272b 303b29 46522a 60702d 7d8939 9ca64c b9bc56 dad975');
const soil=swatch('38292b 553a32 674636 77543e 916945 a67c50 c79a62 d9b57d');
const plaster=swatch('573934 82543b a37551 b78659 cb9f6b deb57e e7c48b fadd9c');
let id=0;
function dot(x,y,c){
 let off=3*((id>>2)*N*width+(y&127)*width+(id&3)*N+(x&127));
 rgb.writeUIntBE(c,off,3);
}
function line(x,y,x1,y1,c){
 let steps=Math.max(1,Math.abs(x1-x),Math.abs(y1-y));
 for(let i=0;i<=steps;i++)dot(Math.round(x+(x1-x)*i/steps),Math.round(y+(y1-y)*i/steps),c);
}
function stamp(x,y,rows,pal){
 rows.forEach((s,b)=>[...s].forEach((v,a)=>{if(v!=='.')dot(x+a,y+b,pal[Number(v)])}));
}
function fill(pal,mid){
 for(let y=0;y<N;y++) for(let x=0;x<N;x++) dot(x,y,pal[mid]);
 for(let i=0;i<1800;i++){
  let x=roll(N),y=roll(N);
  line(x,y,x+roll(5),y,pal[mid+roll(3)-1]);
 }
}
function moss(x,y,n){
 for(let i=0;i<n;i++){
  let X=x+roll(9)+roll(9)-8,Y=y+roll(5)+roll(5)-4;
  stamp(X,Y,roll(2)?['.65.','5443','.322']:['5.','43'],lichen);
 }
}
// 0. Long split oak planks. Bent grain wraps around distinctive knots.
for(let b=0;b<8;b++){
 let Y=16*b,K=roll(120),base=[4,3,4,4,3,4,3,4][b];
 for(let x=0;x<N;x++){
  let arc=Math.sin((x+13*b)*Math.PI/32),dx=((x-K+192)&127)-64;
  for(let y=0;y<16;y++){
   let d=Math.abs(y-8);
   let ring=Math.floor(y+.82*arc+Math.sign(8-y)*Math.max(0,5-Math.abs(dx)*.43-d*.29));
   let index=base+[0,0,-1,0,1,0,-1,-1,0,1,0,0,0,-1,0,0][ring&15];
   if(!y)index=1; else if(y===1)index=roll(7)?6:4;else if(y===15)index=2;
   dot(x,Y+y,oak[index]);
  }
 }
 stamp(K-7,Y+4,['...554444455...','.5422222222245.','421133334433124','213455222254313','214321111123312','432233433332234','.6542222222456.','...65555555....'],oak);
 for(let i=0;i<11;i++){
  let x=roll(128),y=Y+3+roll(10),a=roll(11)+2;
  line(x,y,x+a,y,oak[roll(2)?5:2]);
  line(x+a+1,y-1,x+a+4,y-1,oak[3]);
 }
 let x=roll(128);line(x,Y+1,x,Y+15,oak[1]);line(x+1,Y+2,x+1,Y+13,oak[5]);
 for(let a of [-3,4])stamp(x+a,Y+6,['65','21'],oak);
}
// 1. Hand-cut stone courses with irregular widths, chipped lips, inset mortar.
id=1;fill(granite,1);
const courses=[[24,35,18,30,21],[41,24,26,37],[15,32,23,29,29],[34,32,38,24]];
for(let j=0;j<8;j++){
 let X=(j*13)%38,Y=j*16;
 for(let w of courses[j%4]){
  let c=3+roll(3),chip=1+roll(4),slope=roll(4);
  for(let y=1;y<16;y++)for(let x=1;x<w;x++){
   if(x+y<=chip||x+16-y<3||w-x+y<3||w-x+16-y<=slope)continue;
   let k=c;
   if(y===1||x+y===chip+1)k=6;
   else if(y>=14||x>=w-2)k=c-2;
   else if(x===1||y===2)k=c+1;
   else if(y>11-(x>>3)%2)k=c-1;
   dot(X+x,Y+y,granite[k]);
  }
  for(let i=0;i<13;i++){let x=2+roll(w-7),y=4+roll(9);line(X+x,Y+y,X+x+roll(4),Y+y,granite[c+roll(3)-1])}
  if(roll(3))stamp(X+3+roll(w-10),Y+1,['..16.','.16..','16...','.1...','..1..','..1..','..3..'],granite);
  if(roll(6)===0)moss(X+w,Y+2,4);
  X+=w;
 }
}
// 2. Overlapping curved roof tiles, edge nicks and restrained moss patches.
id=2;fill(cedar,1);
function shingle(X,Y,c,pal){
 for(let x=0;x<16;x++){
  let edge=Math.min(x,15-x),length=16-Math.max(0,3-edge)-(roll(21)===0?1:0);
  let ridge=edge===2?1:edge<1?-2:edge===1?-1:0;
  for(let y=0;y<=length;y++){
   let k=c+ridge;
   if(y<3)k-=1;if(y===length)k=1;
   if(y===length-1)k=5+roll(2);
   if(y===length-2)k=4;
   if(y>2&&y<length-2&&roll(18)===0)k--;
   dot(X+x,Y+y,pal[Math.max(0,k)]);
  }
 }
 if(roll(2))stamp(X+4+roll(5),Y+4,['.5','.2','25','2.','2.'],pal);
}
for(let j=0;j<=8;j++)for(let i=0;i<8;i++)shingle(i*16+(j%2)*8,j*16,3+roll(2),cedar);
for(let i=0;i<25;i++)moss(roll(128),roll(128),4+roll(9));
// 3. Vertical bark, deep fissures and climbing moss.
id=3;fill(oak,2);
for(let i=0;i<27;i++){
 let X=i*5;
 for(let y=0;y<128;y++){
  let x=X+Math.round(2.21*Math.sin(y*Math.PI/32+X)+.81*Math.sin(y*Math.PI/8+X));
  for(let a=0;a<5;a++)dot(x+a,y,oak[[1,2,4,3,3][a]+(roll(12)===1?1:0)]);
 }
}
for(let i=0;i<99;i++){
 let x=roll(128),y=roll(128);
 line(x,y,x-1,y+3+roll(16),oak[roll(3)?1:5]);
 if(i%5===0)moss(x,y,6);
}
// 4. End grain, bark ring and radial splits on individual cut logs.
id=4;
for(let y=0;y<N;y++)for(let x=0;x<N;x++){
 let u=x-58,v=y-69,r=Math.sqrt(u*u+v*v),a=Math.atan2(v,u),s=r+1.7*Math.sin(a*5)+.9*Math.sin(a*9);
 let k=s<5?2:s>59?1:s>54?3:(Math.floor(s+Math.sin(r*.83))%10<2?3:5);
 if(roll(14)===0)k++;
 dot(x,y,oak[k]);
}
for(let a of [.55,2.16,3.06,4.58,5.55]){
 let len=17+roll(24);
 for(let t=len;t<59;t++)dot(58+Math.round(t*Math.cos(a)+.7*Math.sin(t*.5)),69+Math.round(t*Math.sin(a)),oak[2]);
}
// 5. Worn plaster with exposed brickwork.
id=5;fill(plaster,4);
for(let i=0;i<21;i++){
 let X=roll(N),Y=roll(N);
 for(let m=0;m<1+roll(4);m++){
  let x=X+roll(2)*11+(m%2)*5,y=Y+m*5;
  stamp(x,y,['.22222222.','2554444432','2443333332','233332222.','.1111111..'],plaster);
 }
}
// 6. Split flags. Single slab faces are selected by the shader.
id=6;fill(granite,4);
for(let i=0;i<105;i++){
 let x=roll(N),y=roll(N);
 stamp(x,y,roll(2)?['..666.','.54432','..32..']:['.32.','2234','..5.'],granite);
}
for(let i=0;i<21;i++){
 let x=roll(N),y=roll(N);
 for(let n=0;n<3+roll(7);n++){
  stamp(x,y,['.36','25.','2..'],granite);x-=roll(3);y+=2;
 }
}
// 7. Compacted earth, pebbles and tracks.
id=7;fill(soil,4);
for(let i=0;i<344;i++){
 let x=roll(128),y=roll(128);
 line(x,y,x+roll(11),y,soil[3+roll(3)]);
 if(i%4===0)stamp(x,y,['.66..','54432','.222.'],soil);
}
const u32=n=>{const b=Buffer.alloc(4);b.writeUInt32BE(n);return b};
function chunk(kind,d){const t=Buffer.concat([Buffer.from(kind),d]);return Buffer.concat([u32(d.length),t,u32(crc32(t))]);}
const rows=Array.from({length:height},(_,i)=>Buffer.concat([Buffer.from([0]),rgb.subarray(i*width*3,(i+1)*width*3)]));
const png=Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',Buffer.concat([u32(width),u32(height),Buffer.from([8,2,0,0,0])])),chunk('IDAT',deflateSync(Buffer.concat(rows))),chunk('IEND',Buffer.alloc(0))]);
writeFileSync(new URL('Palette.png',target),png);
console.log(fileURLToPath(target),png.length);

// Original lid and lash cels. Coordinates refer to a 396 x 724 costume head.
// Draw into a small transparent atlas, 188 x 90 per pose. No image resampling.
const {createCanvas, Path2D} = require('@napi-rs/canvas');
const fs=require('node:fs');
const canvas=createCanvas(376,360), g=canvas.getContext('2d');
const designs=[
 [
  ['M156 254 L157 249 L162 244 L169 240 L172 236 L179 237 L182 233 Q208 231 220 238 L232 246 L232 282 L216 290 L188 286 L171 274 Z',158,230,253,274],
  ['M272 246 L280 236 Q295 225 304 228 L310 226 L309 231 L314 233 L309 244 L303 256 L301 279 L284 286 L271 273 Z',275,310,249,270]
 ],[
  ['M164 260 L166 245 L173 238 L174 235 L181 234 L185 229 L193 230 Q213 223 230 234 L239 241 L238 282 L212 289 L184 282 L175 274 Z',165,235,255,274],
  ['M276 242 Q286 220 305 222 L310 219 L310 225 L315 225 L314 231 L319 232 L313 243 L308 252 L306 277 L288 284 L276 275 Z',278,313,248,269]
 ],[
  ['M155 252 L159 244 L170 238 L170 235 L178 235 L180 230 Q207 229 222 237 L230 246 L228 281 L213 286 L184 281 L169 269 Z',156,226,251,271],
  ['M271 247 Q279 228 301 227 L304 225 L308 227 L313 228 L311 232 L316 235 L309 245 L305 255 L302 277 L280 284 L270 268 Z',274,310,248,268]
 ],[
  ['M152 262 L157 252 L161 247 L168 246 L168 242 L176 241 L178 237 L192 236 Q205 235 216 241 L227 250 L228 289 L198 293 L171 282 Z',153,224,259,279],
  ['M269 251 Q273 235 294 232 L298 230 L303 232 L306 231 L306 237 L313 238 L311 245 L305 256 L301 279 L286 290 L268 281 Z',271,308,254,275]
 ]];
for(let h=0;h<4;h++)for(let closed=0;closed<2;closed++){
 g.save(); g.translate(188*closed-140,90*h-210);
 for(let side=0;side<2;side++){
  const [p,x,r,y,bottom]=designs[h][side], w=r-x;
  const fill=g.createLinearGradient(0,y-23,0,bottom+14);
  fill.addColorStop(0,'#f6b797');fill.addColorStop(.44,'#ffcaab');fill.addColorStop(1,'#ffd2b4');
  const path=new Path2D(p);
  const l=y+(closed?10:0),end=l+(side?-4:5), bend=closed?11:1;
  g.save();g.clip(path);
  if(!closed){g.beginPath();g.moveTo(x-8,l-2);g.quadraticCurveTo(x+.5*w,l+bend,r+5,end);
    g.lineTo(r+9,200);g.lineTo(x-8,200);g.closePath();g.clip()}
  g.fillStyle=fill;g.fillRect(140,210,188,90);
  g.beginPath();g.moveTo(x+6,l-14);g.quadraticCurveTo(x+w*.45,l-22,r-7,end-13);
  g.strokeStyle='#df907280';g.lineCap='round';g.lineWidth=2.1;g.stroke();g.restore();
  const arch=(l+end)/2+bend;
  g.beginPath();g.moveTo(x,l-3);g.quadraticCurveTo(x+.48*w,arch-4,r,end-3);
  g.quadraticCurveTo(x+.54*w,arch+5,x+3,l+3);g.closePath();g.fillStyle='#351f20';g.fill();
  g.beginPath();g.moveTo(x+2,l-1);g.quadraticCurveTo(x+.45*w,arch-2,r-1,end-1);
  g.strokeStyle='#281c20';g.lineWidth=2.5;g.stroke();
  if(h%2===1){const a=side?r:x, dir=side?1:-1, z=side?end:l;
    g.beginPath();g.moveTo(a-dir*10,z+1);g.lineTo(a+dir*3,z-6);g.lineTo(a-dir*2,z+1);g.fill()}
 }
 g.restore();
}
fs.writeFileSync(process.argv[2],canvas.toBuffer('image/png'));
// Small underlayers for areas behind the wrists exposed on the inhaled pose.
const seams=createCanvas(396,724), c=seams.getContext('2d');
[
 ['#412e2c','M151 466 L268 466 L282 508 L278 541 L139 548 L129 563 L120 560 Z'],
 ['#434559','M165 452 L256 454 L301 548 L305 561 L97 566 L95 547 L131 487 Z'],
 ['#19363a','M171 470 L261 469 L297 547 L299 562 L117 565 L117 541 Z'],
 ['#4d3028','M158 463 L259 463 L292 553 L287 567 L119 565 L116 543 Z']
].forEach(([color,path],i)=>{
 c.save();c.translate(0,181*i-423);c.fillStyle=color;c.fill(new Path2D(path));c.restore();
});
fs.writeFileSync(process.argv[3],seams.toBuffer('image/png'));

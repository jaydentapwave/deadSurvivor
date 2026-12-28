#ifndef FOREST_PIXEL_TILES
#define FOREST_PIXEL_TILES
// Palette coordinates are in pixels, starting at the upper left of a 128-pixel tile.
float3 ink(float tile,float2 pixel){
 float2 origin=float2(fmod(tile,4.),floor(tile*.25))*128.;
 float2 p=origin+floor(frac(pixel/128.)*128.)+.5;
 return SAMPLE_TEXTURE2D_LOD(_MainTex,sampler_MainTex,float2(p.x/512.,1.-p.y/256.),0).rgb;
}
float edgeShade(float2 st,float2 size){
 float2 sides=min(st,1.-st)*size;
 float edge=min(sides.x,sides.y);
 return edge<.65?.61:(edge<1.55?1.32:1.);
}
// FormFrame packs six rectangular faces into a 3 by 2 UV grid with a .004 gutter.
// Convert each chart to metres along the part so rolling spokes retain their grain.
void timberFrame(float2 st,float3 local,out float2 uv,out float2 dims,out float2 seed){
 float2 ux=ddx(st),uy=ddy(st);
 float3 px=ddx(local),py=ddy(local);
 float det=ux.x*uy.y-uy.x*ux.y;
 float inv=(det<0?-1.:1.)/max(abs(det),1e-11);
 float3 a=(px*uy.y-py*ux.y)*inv;
 float3 b=(py*ux.x-px*uy.x)*inv;
 float2 size=clamp(float2(length(a),length(b)),.02,10.);
 size=floor(size*128.+.5)/128.;
 float3 center=local+a*(.5-st.x)+b*(.5-st.y);
 seed=floor(center.xy*1.715+center.z*.92)*float2(29.,13.);
 uv=size.x>size.y?st:st.yx;
 dims=size.x>size.y?size:size.yx;
}
float3 surfaceInk(float k,float3 p,float3 local,float3 n,float2 st,float3 tint,float mottling){
 float2 face=floor(st*float2(3.,2.));
 float2 chart=saturate((st-face/float2(3.,2.)-.004)/(1./float2(3.,2.)-.008));
 float2 uv,extent,key;
 timberFrame(chart,local,uv,extent,key);
 float3 absN=abs(n);
 float2 plane=absN.y>.69?p.xz:(absN.x>absN.z?p.zy:p.xy);
 float3 c=tint;
 // Arch voussoirs were built from the board primitive, identified here by their original finish.
 bool surround=k==6 && (distance(tint,float3(150.,116.,86.)/255.)<.007||distance(tint,float3(148.,116.,86.)/255.)<.007);
 if(surround){
  float2 stoneCoord=uv*extent*59.+key;
  float3 block=ink(6.,stoneCoord);
  c=lerp(float3(.59,.498,.385),block*float3(1.19,1.13,1.01),.72);
  c*=lerp(1.,edgeShade(uv,extent*39.),.63);
 }else if(k==6){
  float2 size=float2(extent.x*39.,clamp(extent.y*44.,8.,80.));
  float2 v=uv*size+float2(key.x,16.*floor(key.y)+3.);
  float3 grainColor=ink(0.,v);
  // Keep dark iron straps and bright fittings close to their source palette.
  if(max(tint.r,max(tint.g,tint.b))>.28){
   c=lerp(tint,grainColor*float3(.995,.993,.95),.62);
   c*=lerp(.58,1.36,tint.r)*lerp(1.,edgeShade(uv,extent*50.),saturate(extent.y*3.5));
  }
 }else if(k==5){
  float2 bark=float2(st.x*164.,-p.y*21.);
  c=lerp(tint,ink(3.,bark)*float3(.77,.895,.966),.62);
  c*=.95+.24*mottling;
 }else if(k==16 && st.y>.75){
  float2 logEnd=(st-float2(st.x<.5?.25:.75,.875))/.242+.5;
  c=lerp(tint,ink(4.,clamp(logEnd,.001,.999)*128.),.91);
 }else if(k==1){
  float2 v=plane*float2(47.,-47.);
  bool steps=p.z>4.4&&p.z<7.9&&p.x< -4.75&&p.x> -7.;
  bool arch=p.x>3.51&&p.x<5.75&&p.z>9.45&&p.z<10.48&&p.y>1.3;
  if(steps||arch){
   float3 slab=ink(6.,v);
   c=lerp(tint,slab,.62);
   if(steps&&extent.x>1.4&&extent.y>.15)c=lerp(c,ink(1.,float2(p.x*40.,-uv.y*15.+15.+16.*floor(p.z*2.12))),.69);
   c*=edgeShade(uv,extent*46.);
   if(arch)c*=float3(1.17,1.09,.981);
  }else{
   float3 blocks=ink(1.,v);
   if(absN.y>.7)blocks=ink(6.,v);
   c=lerp(tint,blocks,.82);
  }
 }else if(k==2){
  if(tint.b>tint.r)c=tint*(.92+.18*mottling);
  else c=lerp(tint,ink(5.,plane*float2(35.,-35.))*(.53+tint.r*.78),.66);
 }else if(k==3||k==18){
  float2 tex=float2((p.x-5.09)*34.5+7.,(6.23-p.y)*46.-(p.z-12.)*6.5);
  if(k==3 && (p.x<.6||p.z<11.04))tex=float2(p.z*39.,-p.y*42.);
  float3 shingle=ink(2.,tex);
  float moss=step(shingle.r,shingle.g);
  float3 red=shingle*float3(1.19,1.13,1.08);
  float3 olive=shingle*float3(.76,1.56,.95);
  c=lerp(tint,lerp(red,olive,smoothstep(.36,.75,mottling)*.88*(1.-moss)),.88);
  if(k==18&&n.y<.35)c*=.947;
 }
 return c;
}
#endif

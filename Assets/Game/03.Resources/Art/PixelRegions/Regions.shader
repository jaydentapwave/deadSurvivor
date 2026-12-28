Shader "PixelRegions/Surface" {
 Properties { _MainTex("FP1 Palette",2D)="white"{} _Clock("Time",Float)=0 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
 Cull Off
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "../ForestLight/Canopy.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 #include "../ForestPixel/MaterialTiles.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float _Clock;
 CBUFFER_END
 struct App {float3 p:POSITION;float3 n:NORMAL;float4 c:COLOR;float2 uv:TEXCOORD0;};
 struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float4 c:COLOR;float2 uv:TEXCOORD2;float3 local:TEXCOORD3;};
 float hash(float2 p){float3 r=frac(float3(p.xyx)*float3(.1031,.103,.0973));r+=dot(r,r.yzx+33.33);return frac((r.x+r.y)*r.z);}
 float noiseAt(float2 p){
  float2 i=floor(p),u=smoothstep(0.,1.,frac(p));
  return lerp(lerp(hash(i),hash(i+float2(1,0)),u.x),lerp(hash(i+float2(0,1)),hash(i+1.),u.x),u.y);
 }
 V vert(App a){
  V o;
  o.p=TransformObjectToWorld(a.p);o.n=TransformObjectToWorldNormal(a.n);
  o.c=a.c;o.uv=a.uv;o.local=a.p;
  float k=round(a.c.w*255);
  float phase=_Clock*1.57079633+o.p.x*1.53+o.p.z*.8;
  if(k==10||k==19||k==11)o.p.x+=sin(phase)*.047*(k==11?1.:a.uv.y);
  if(k==27)o.p.z+=sin(_Clock*3.14159+o.p.x*7.)*(1.-a.uv.y)*.12;
  if(k==23){
   o.p.y+=.193*sin(5.236*_Clock+o.p.x*23.)*a.uv.y;
   o.p.x+=.102*sin(6.283185*_Clock+o.p.z*32.)*a.uv.y;
  }
  if(k>=40&&k<48){
   float amt=k==47?1.:(k==46?.66667:(k==43?-1.33333:0.));
   float t=_Clock*.52359878;
   o.p.y-=8.*floor((o.p.y-a.uv.y*.064+1.-_Clock*amt)/8.);
   o.p.y-=_Clock*amt;
   o.p.x+=sin(t*2.+o.p.z)*.43+sin(t+o.p.x*.68)*.34;
   if(amt==0.)o.p.y+=sin(t*3.+o.p.x+o.p.z)*.33;
  }
  o.pos=TransformWorldToHClip(o.p);return o;
 }
 void cut(float k,float2 st){
   if(k==10){
    float x=st.x*4.,f=frac(x)-.5;
    float y=st.y+abs(floor(x)-1.5)*.138;
    clip(1.-y);clip(.345*(1.-.74*y)-abs(f+.14*sin(y*3.+floor(x))));
   }
   if(k==19||k==23)clip(.51*sin(3.14159*pow(st.y,.71))+.074-abs(st.x-.5));
   if(k==11||k>=40)clip(.227-dot(st-.5,st-.5));
 }
 ENDHLSL
 Pass {
 Tags{"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 float3 pavement(float k,float3 p,float2 q,float n,float d,float a){
   float2 v=q*float2(1.17,1.53);
   float row=floor(v.y);
   v.x+=.5*fmod(abs(row),2.)+hash(row.xx)*.33;
   float2 f=frac(v);
   float seed=hash(floor(v));
   float2 edge=min(f,1.-f)*float2(28.,24.);
   float r=min(edge.x,edge.y)+n*1.26;
   float3 slate=ink(6.,q*float2(38.,-38.)+floor(seed*49.));
   float3 c=slate*(.72+.294*seed+.16*d)*lerp(.54,1.,smoothstep(.66,1.62,r));
   c*=1.+.21*step(f.y,.093)*step(1.52,r);
   if(k==31)c*=float3(.94,1.08,1.04);
   if(k==35)c*=float3(.49,.67,.99);
   if(k==34)c*=float3(.66,.72,.88);
   if(k==36)c*=float3(1.29,1.12,.97);
   if(k==37){
     float2 board=q*float2(.36,2.52);
     board.x+=hash(floor(board.y).xx);
     float2 uv=frac(board);
     float3 wood=ink(0.,q*float2(27.,36.)+floor(board.y)*17.);
     c=wood*float3(.745,.857,1.023)*(.74+.37*hash(floor(board)));
     if(min(uv.y,1.-uv.y)<.053||min(uv.x,1.-uv.x)<.008)c*=.52;
     if(uv.y<.13&&uv.y>.062)c*=1.24;
     c=lerp(c,float3(.65,.76,.89),smoothstep(4.,6.85,abs(p.z)+d*1.33)*smoothstep(.28,.77,n));
   }
   if(k==30||k==32||k==33||k==34){
     float3 earth=ink(7.,q*float2(29.,-26.))*(.71+.34*d+.27*n);
     float3 tint=k==30?float3(1.32,1.22,1.12):k==32?float3(.84,.94,.84):float3(1.13,.88,.82);
     float grass=smoothstep(2.78,5.87,abs(p.z)+1.42*(d-.5)+.57*(a-.5));
     if(k==32)grass=max(grass,smoothstep(.59,.85,n)*.75);
     if(k==34)c=lerp(c,earth*float3(.52,.73,1.12),.76);
     else c=lerp(earth*tint,float3(.23,.293,.118)*(.67+.63*n),grass*(k==33?.22:.86));
   }
   return c;
 }
 float4 frag(V o):SV_Target{
   float k=round(o.c.w*255.);
   float3 p=o.p,n=normalize(o.n),paint=o.c.rgb;
   cut(k,o.uv);
   if(k==22){
    float2 st=o.uv-.5;
    float radius=length(st);
    clip(.16-radius);
    clip(.04*(1.-radius/.16)-hash(floor(o.uv*136.)));
    return float4(paint*1.14,1.);
   }
   if(k==48){
     float glint=sin(o.p.x*6.+o.p.y*17.+_Clock*3.14159);
     clip(glint-.51);
     return float4(paint*(glint-.29),1.);
   }
   if(k>=40){
    float s=.5+.5*sin(_Clock*2.0944+p.z*16.);
    return float4(paint*paint*(.32+s*1.67)*smoothstep(.05,1.94,p.y),1.);
   }
   bool road=k>=30;
   float2 plane=road?p.xz:abs(n.y)>.7?p.xz:abs(n.x)>.72?p.zy:p.xy;
   float2 q=floor(plane*32.)/32.;
   float a=hash(q*32.),b=noiseAt(q*4.71),d=noiseAt(q*1.23);
   float fine=(a-.5)*.087+(b-.5)*.121+(d-.5)*.137;
   if(road)paint=pavement(k,p,q,b,d,a);
   if(k==5||k==6)paint=surfaceInk(k,p,o.local,n,o.uv,paint,d);
   if(k==25){
     float3 stone=ink(6.,q*float2(47.,-47.));
     paint=lerp(paint,stone,.47);
     float2 chart=saturate((frac(o.uv*float2(3.,2.))-.004*float2(3.,2.))/(1.-.008*float2(3.,2.)));
     float2 e=min(chart,1.-chart);
     if(min(e.x,e.y)<.042)paint*=.69;
   }
   if(k==19||k==10)paint*=.59+.57*o.uv.y;
   if(k==21)return float4(float3(3.1,1.33,.244)*(.954+.046*sin(_Clock*3.14159+p.x)),1.);
   if(k==23)return float4(lerp(float3(4.,2.24,.39),float3(1.79,.123,.012),o.uv.y),1.);
   if(k==28){
    float3 c=paint*paint*(.26+.74*saturate(n.y+.39)+.18*sin(_Clock*2.094+p.x));
    if(paint.r>.34)c*=.35+1.2*o.uv.y+.29*b;
    return float4(c,1.);
   }
   if(k==29)return float4(paint*1.3,1.);
   float sun=glade(p),leaves=dapple(p);
   float lit=saturate(.43+.57*dot(n,normalize(float3(-1.06,1.,-.386))));
   float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(p+n*.031));
   float3 albedo=pow(max(.013,paint+fine*.57),2.2);
   float3 light=float3(1.31,1.06,.674);
   if(k==31||k==34||k==35||k==37)light=float3(.59,.88,1.31);
   if(k==33)light=float3(1.42,.56,.33);
   float3 ambient=lerp(float3(.17,.19,.28),float3(.46,.55,.71),lit);
   float3 c=albedo*(ambient+light*(.25+.92*sun)*lit*(.51+.66*leaves)*(.19+.81*shade));
   if(k==10||k==19||k==7||k==11)c+=albedo*(.31+.49*leaves);
   if(road){
    c*=.42+.58*(1.-smoothstep(2.26,7.1,abs(p.z)));
    float streak=noiseAt(q*float2(2.1,19.))*.76+.33*a;
    if(k==31||k==35||k==37){
      float moon=exp(-pow(abs(p.x+2.1)*.451,2.));
      c+=float3(.134,.221,.369)*moon*pow(streak,4.)*.66;
      float lamps=k==37?abs(p.x-7.5*round(p.x/7.5)):abs(abs(p.x)-(k==35?4.84:9.68));
      c+=float3(.434,.212,.04)*exp(-lamps*lamps*.92)*pow(streak,3.)*smoothstep(-4.,5.,p.z);
    }
    if(k==33||k==34){
     float gap=k==33?min(abs(abs(p.x)-8.8),min(abs(p.x+2.73),abs(p.x-5.7))):abs(abs(p.x)-7.81);
     c+=(k==33?float3(.58,.132,.026):float3(.217,.047,.356))*exp(-gap*gap*.51)*smoothstep(-.75,5.6,p.z)*(.65+.28*b+.07*sin(_Clock*3.14159));
    }
   }
   if(k==25) c*=.78+.3*d;
   if(k==19||k==10)c*=1.+.51*smoothstep(4.,7.,-p.z);
   c*=1.-.77*smoothstep(3.7,6.7,-p.z);
   c+=airLight(_WorldSpaceCameraPos,p,_Clock)*.39;
   return float4(c,1.);
 }
 ENDHLSL
 }
 Pass {
 Tags{"LightMode"="ShadowCaster"}
 ColorMask 0
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment shadow
 half4 shadow(V o):SV_Target{cut(round(o.c.w*255.),o.uv);return 0;}
 ENDHLSL
 }
 }
}

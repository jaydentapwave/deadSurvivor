Shader "WindStudy/Valley" {
 Properties { _MainTex("Distant ridge",2D)="white"{} _Clock("Wind", Float)=0 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
 Cull Off
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 CBUFFER_START(UnityPerMaterial)
 float _Clock;
 CBUFFER_END
 struct App {float3 p:POSITION;float3 n:NORMAL;float4 c:COLOR;float2 uv:TEXCOORD0;};
 struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float4 c:COLOR;float2 uv:TEXCOORD2;};
 float hash(float2 p){float3 r=frac(float3(p.xyx)*float3(.1031,.103,.0973)); r+=dot(r,r.yzx+33.33);return frac((r.x+r.y)*r.z);}
 float grain(float2 p){
  float2 i=floor(p),u=smoothstep(0.,1.,frac(p));
  return lerp(lerp(hash(i),hash(i+float2(1,0)),u.x),lerp(hash(i+float2(0,1)),hash(i+1.),u.x),u.y);
 }
 V vert(App a){
  V o;
  o.p=TransformObjectToWorld(a.p);o.n=TransformObjectToWorldNormal(a.n);
  o.c=a.c;o.uv=a.uv;
  float k=round(a.c.w*255);
  if(k>=9&&k<12) {
   float wind=sin(_Clock*2.617994+o.p.x*1.25+o.p.z*.84)+.48*sin(_Clock*3.665191+o.p.x*3.5-o.p.z*.35);
   o.p.x+=a.uv.y*(k==9?.108:.043)*wind;
  }
  o.pos=TransformWorldToHClip(o.p);return o;
 }
 void trim(float k,float2 st){
  if(k==9||k==10){
   float x=st.x*3.,f=frac(x)-.5; float y=st.y+abs(floor(x)-1.)*.16;
   clip(1.-y);clip((k==9&&y>.62 ? .38:.32*(1.-.72*y))-abs(f+.09*sin(y*4.+floor(x))));
  }
  if(k==11){float2 q=floor(st*6.)-2.5;clip(9.-dot(q,q));}
 }
 ENDHLSL
 Pass {
 Tags{"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 float4 frag(V o):SV_Target {
  float k=round(o.c.w*255.);
  float3 P=o.p;
  if(k==12){
   float2 t=o.uv;
   float u=.555+(t.x-.5)*.574;
   u=.754-abs(abs(u-.4)-.354);
   float v=clamp((.545-t.y)*.61,.003,.231);
   float3 c=SAMPLE_TEXTURE2D_LOD(_MainTex,sampler_MainTex,float2(u,1-v),.4).rgb;
   c=lerp(c,float3(.51,.684,.78),smoothstep(.08,.205,v)*.36);
   return float4(c,1);
  }
  trim(k,o.uv);
  float3 N=normalize(o.n);
  float2 xy=k==0?P.xz:float2(P.x+.63*P.z,P.y+P.z*.39);
  float2 texel=floor(xy*32.);
  float2 q=texel/32.;
  float a=hash(texel),b=grain(q*4.7),d=grain(q*1.2);
  float3 paint=o.c.rgb;
  float fine=(a-.5)*.12+(b-.5)*.14+(d-.5)*.18;
  if(k==0) {
   float edge=smoothstep(2.6,5.15,abs(P.z)+1.4*(d-.5)+.56*(a-.5));
   float3 soil=lerp(float3(.42,.264,.191),float3(.726,.54,.366),.26+.54*grain(q*float2(.54,1.2))+.2*b);
   float3 grass=lerp(float3(.29,.34,.123),float3(.656,.637,.22),.62*b+.38*d);
   paint=lerp(soil,grass,edge);
   fine+=.085*(grain(q*float2(3,16))-.55);
   if(a>.86&&b>.55)fine+=.125;
   if(P.z>6.)paint=lerp(paint,float3(.74,.57,.19),.55);
   N=float3(0,1,0);
  }
  if(k==2||k==3||k==1) {
   float2 brick=q*float2(k==3?6.:2.65,k==3?8.5:5.);
   brick.x+=step(.5,frac(floor(brick.y)*.5))*.5;
   fine+=(hash(floor(brick))-.5)*.135;
   if(min(frac(brick).x,frac(brick).y)<.066)fine-=.092;
  }
  if(k==6) {
   fine+=.13*(grain(q*float2(2.,17.))-.5);
   if(P.x>8.9&&P.z<4.6)fine+=.15*(grain(q*float2(12.,1.4))-.5);
  }
  if(k==7||k==8){
   fine+=floor((grain(floor(q*18.)*.38)+a*.33)*3.)*.089-.088;
   if(k==8&&a<.105)discard;
  }
  if(k==9||k==10){
   float h=o.uv.y;
   paint*=.41+.47*h;if(k==9&&h>.63)paint+=float3(.106,.08,.046);
   fine+=.045*sin(P.x*36); N=float3(-.2,.78,-.4);
  }
  float lit=saturate(.45+.55*dot(N,normalize(float3(-.7,1.,-.38))));
  float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(P+N*.029));
  float canopy=grain(q*.53)+.25*grain(q*1.81);
  float stain=smoothstep(.24,.72,canopy+.21-.45*smoothstep(4.,10.,abs(P.x)));
  if(k==0 || k==10 || k==11) {
   float pool=saturate(smoothstep(3.,10.,abs(P.x)+d*1.6)+smoothstep(2.6,6.,abs(P.z)));
   shade*=lerp(1.,.31+.41*stain,pool);
   paint*=1.-.27*pool;
  }
  float3 color=max(.012,paint+fine);
  color*=lerp(float3(.54,.608,.72),float3(1.18,1.08,.94),lit*(.14+.86*shade));
  if(k==4)color=float3(1.55,1.02,.48);
  if(k==5)color*=1.25;
  if(k==11)color*=1.35;
  float fog=(1.-exp(-max(0.,P.z-7.)*.052));
  color=lerp(color,float3(.64,.757,.804),fog);
  return float4(pow(max(0.,color),2.2),1);
 }
 ENDHLSL
 }
 Pass {
 Tags{"LightMode"="ShadowCaster"}
 ColorMask 0
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment shadow
 half4 shadow(V o):SV_Target{float k=round(o.c.w*255.);trim(k,o.uv);return 0;}
 ENDHLSL
 }
 }
}

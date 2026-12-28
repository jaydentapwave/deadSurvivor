Shader "ForestStudy/Woodland" {
 Properties { _MainTex("Unused",2D)="white"{} _Clock("Wind", Float)=0 }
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
  if(k==8||k==9||k==10||k==11||k==15) {
   float wave=sin(1.57079633*_Clock+o.p.x*1.53+o.p.z*.8)+.32*cos(2.617994*_Clock+o.p.x*4.5);
   o.p.x+=wave*(k==15?.055:(k==8?.124:.057)*a.uv.y);
   if(k==8||k==9)o.p.y+=wave*a.uv.y*.048;
  }
  o.pos=TransformWorldToHClip(o.p);return o;
 }
 void trim(float k,float2 st){
  if(k==8||k==9){
   float2 uv=floor(st*float2(32.,48.))/float2(32.,48.);
   float s=abs(uv.x-.5)*2.;
   float t=uv.y+.19*s;
   float bend=1.-pow(uv.y,1.51);
   float barb=frac(t*(k==9?15.:9.)+step(.5,uv.x)*.46);
   float cutoff=(.43+.57*barb)*bend;
   if(k==8)cutoff+=(hash(uv)-.51)*.45;
   clip(max(.035,cutoff)-s);
  }
  if(k==10){
   float x=st.x*4.,f=frac(x)-.5;
   float y=st.y+abs(floor(x)-1.5)*.138;
   clip(1.-y);clip(.345*(1.-.74*y)-abs(f+.14*sin(y*3.+floor(x))));
  }
  if(k==11){float2 q=floor(st*6.)-2.5;clip(8.-dot(q,q));}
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
  float opening=exp(-pow(abs(P.x+1.4)*.218,2.));
  float3 mist=lerp(float3(.119,.173,.256),float3(.337,.452,.584),opening);
  if(k==12)return float4(mist*.49,1.);
  trim(k,o.uv);
  float3 N=normalize(o.n);
  float2 xy=k==0?P.xz:float2(P.x+.53*P.z,P.y+P.z*.44);
  float2 pixel=floor(xy*32.);
  float2 q=pixel/32.;
  float a=hash(pixel),b=grain(q*4.71),d=grain(q*1.2);
  float3 paint=o.c.rgb;
  float fine=(a-.5)*.087+(b-.5)*.121+(d-.5)*.137;
  if(k==0) {
   float side=smoothstep(2.59,5.31,abs(P.z)+1.42*(d-.5)+.57*(a-.5));
   float path=1.-smoothstep(1.2,2.1,abs(P.x+.62-.27*(P.z-6.))+.72*(b-.5));
   side*=1.-path*smoothstep(3.,6.,P.z);
   float3 soil=lerp(float3(.383,.29,.213),float3(.608,.481,.338),.34+.56*grain(q*float2(.53,1.64))+.1*b);
   float3 grass=lerp(float3(.133,.193,.118),float3(.449,.495,.218),.62*b+.38*d);
   paint=lerp(soil,grass,side);
   fine*=.68; fine+=.052*(grain(q*float2(3,16))-.55);
   if(a>.91&&b>.62)fine+=.13;
   N=float3(0,1,0);
  }
  if(k==1||k==2||k==3){
   float2 bricks=q*float2(k==3?4.55:2.3,k==3?5.2:4.);
   bricks.x+=step(.5,frac(floor(bricks.y)*.5))*.5;
   fine+=(hash(floor(bricks))-.5)*.132;
   if(min(frac(bricks).x,frac(bricks).y)<.07)fine-=.075;
   if(k==3)paint=lerp(paint,float3(.484,.536,.216),smoothstep(.51,.73,d+.33*(b-.5)+.17*(a-.5)));
  }
  if(k==5||k==6){
   float2 grainDir=k==5?float2(14.,.9):float2(2.,15.);
   fine+=.16*(grain(q*grainDir)-.5);
   if(k==5)paint=lerp(paint,float3(.296,.35,.113),smoothstep(.52,.79,d+.24*b)*saturate(1.-P.y*.3));
  }
  if(k==7||k==8||k==9||k==10){
   fine+=floor((grain(floor(q*20.)*.42)+a*.38)*3.)*.067-.094;
   if(k!=7)paint*=.66+.56*o.uv.y;
  }
  if(k==17){
   float flow=grain(float2(floor(P.x*65.),floor(P.y*26.)*.23+3.*sin(_Clock*1.0472)));
   float ripple=frac(P.y*2.1+_Clock*1.5+flow*.31);
   if(N.y<.9&&a<.18)discard;
   paint*=.64+.45*flow;
   if(ripple>.88||P.y<1.26)paint+=.31;
  }
  if(k==16)fine+=.062*sin(length(o.uv-.5)*44.);
  float lit=saturate(.51+.49*dot(N,normalize(float3(-.68,1.,-.37))));
  float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(P+N*.026));
  float sunX=P.x+.72*P.y+.32*P.z;
  float shaft=exp(-pow(abs(sunX-1.84)*.237,2.));
  float patch=grain(floor((P.xz+float2(.69,.28)*P.y)*26.)*.019)+.33*b;
  float glint=smoothstep(.37,.98,patch+.18*shaft);
  float clearing=1.-smoothstep(2.2,6.3,abs(P.z));
  float light=lerp(.11,.93,shaft)*(.32+.68*glint);
  light+=.19*clearing;
  float3 albedo=pow(max(.019,paint+fine),2.2);
  float3 amb=lerp(float3(.14,.19,.273),float3(.33,.394,.51),lit);
  float3 color=albedo*(amb+float3(1.02,.91,.716)*light*lit*(.25+.75*shade));
  if(k==0)color*=.69+.32*clearing;
  if(k==11)color*=.84;
  if(P.z<0.)color*=1.-.71*smoothstep(3.4,6.55,-P.z);
  if(k==0)color*=.68+.21*shaft;
  if(k==4)color=float3(1.08,.547,.127)*lerp(1.,.42,smoothstep(11.,18.,P.z))*(.97+.055*sin(3.14159*_Clock+P.x));
  if(P.z>6. && P.z<15.){
   float3 lamp=P-float3(3.31,3.43,9.91);
   color+=float3(.218,.092,.021)*exp(-dot(lamp,lamp)*2.8);
  }
  float depth=max(0.,P.z-5.);
  float fog=1.-exp(-depth*(.043+.024*opening));
  float lowMist=exp(-pow(abs(P.y-1.85)*.69,2.))*smoothstep(5.,14.,P.z);
  fog+=.21*lowMist*(1.-fog);
  if(k==4)color*=.74;
  if(k==6&&P.z<6.5)color*=.57;
  color=lerp(color,mist*(.62+.075*d),fog);
  color*=1.-.52*smoothstep(19.,42.,P.z);
  return float4(color,saturate(depth/22.));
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

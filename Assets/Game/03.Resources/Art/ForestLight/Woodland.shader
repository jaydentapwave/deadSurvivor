Shader "ForestLight/Woodland" {
 Properties { _MainTex("Unused",2D)="white"{} _Clock("Wind", Float)=0 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
 Cull Off
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "Canopy.hlsl"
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
  if(k==8||k==9||k==10||k==11||k==15||k==19) {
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
  if(k==19){
   float2 l=floor(st*float2(9.,11.))/float2(8.,10.);
   clip(.48*sin(3.14159*pow(l.y,.71))+.084-abs(l.x-.5));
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
  if(k==12)return float4(mist*.37+airLight(_WorldSpaceCameraPos,P,_Clock),1.);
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
   if(N.y<.9&&a<.274)discard;
   paint*=.53+.29*flow;
   if(ripple>.88||P.y<1.26)paint+=.19;
  }
  if(k==18){
   float v=frac(P.x*27.+.23*sin(P.y*19.));
   fine+=(v-.5)*.062;
   paint=lerp(paint,float3(.418,.46,.185),smoothstep(.565,.751,d+.27*b-.109*a));
   if(N.y<.35)paint*=.68;
  }
  if(k==19){
   paint*=.64+.66*o.uv.y;
   fine+=.083*step(abs(o.uv.x-.5),.048);
  }
  if(k==16)fine+=.062*sin(length(o.uv-.5)*44.);
  float lit=saturate(.39+.61*dot(N,normalize(float3(-1.06,1.,-.386))));
  float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(P+N*.031));
  float shaft=glade(P);
  float canopy=dapple(P);
  float light=(.18+.97*shaft)*(.48+.79*canopy);
  float3 albedo=pow(max(.013,paint+fine),2.2);
  float3 ambient=lerp(float3(.166,.194,.252),float3(.37,.487,.647),lit);
  float3 color=albedo*(ambient+float3(1.31,1.06,.674)*light*lit*(.22+.78*shade));
  if(k==0){
   float edge=1.-smoothstep(2.24,6.44,abs(P.z));
   color*=.47+.48*edge;
   color*=.66+.34*smoothstep(.06,1.42,length((P.xz-float2(-3.49,4.876))*float2(.72,1.)));
  }
  if(k==5||k==6)color*=.93;
  if(k==11)color*=.72;
  if(k==7||k==19||k==9||k==8||k==10){
   float tip=(k==7?.62:o.uv.y);
   color+=albedo*float3(.95,.86,.31)*tip*(.15+.72*canopy);
  }
  if(P.z<0.)color*=1.-.73*smoothstep(3.4,6.55,-P.z);
  // Shingle lips, eave occlusion and a pool of amber around each wick.
  if(P.z>8.8&&P.z<13.&&P.x>1.){
   float eave=1.-smoothstep(.02,.91,abs(P.y-3.756));
   if(k!=18&&k!=3&&k!=19)color*=1.-.48*eave;
   if(k==18||k==3||k==15)color*=float3(1.65,1.325,1.04);
   if(k==1||k==2||k==6)color*=1.37;
  }
  if(k==4)color=float3(1.52,.702,.172)*(.81+.24*o.uv.y)*lerp(1.,.26,smoothstep(10.,18.,P.z))*(.972+.057*sin(3.14159*_Clock+P.x));
  if(k==4){
   float2 inset=saturate(min(o.uv,1.-o.uv)*9.);
   color*=.51+.49*inset.x*inset.y;
  }
  if(k==21)color=float3(2.43,1.12,.204)*(.58+.55*o.uv.y);
  float3 lights[3]={float3(3.308,3.34,9.904),float3(-6.824,1.435,5.68),float3(1.836,2.046,7.22)};
  if(P.z>2.&&P.z<14.){
   [unroll]for(int i=0;i<3;i++){
    float3 dif=lights[i]-P;
    float rr=dot(dif,dif);
    float flicker=.96+.044*sin(_Clock*3.66519+6.*i)+.04*cos(_Clock*6.806784+i);
    float incident=saturate(dot(N,dif*rsqrt(.001+rr))*.73+.37);
    float3 amber=float3(1.,.363,.064)*flicker;
    color+=amber*(.056+albedo*2.46)*incident*exp(-rr*.558)/(rr+.18);
   }
  }
  float depth=max(0.,P.z-6.);
  float fog=1.-exp(-depth*(.034+.019*opening));
  float lowMist=exp(-pow(abs(P.y-1.79)*.67,2.))*smoothstep(6.,17.,P.z);
  fog+=.16*lowMist*(1.-fog);
  color=lerp(color,mist*(.483+.05*d),fog);
  color*=1.-.45*smoothstep(19.,42.,P.z);
  color+=airLight(_WorldSpaceCameraPos,P,_Clock);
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

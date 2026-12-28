Shader "Hidden/Expedition/CloverCostume" {
 Properties {
 _MainTex("Sprite",2D)="white"{}
 _Rect("UV bounds",Vector)=(0,0,1,1)
 _Size("Size",Vector)=(1,1,0,0)
 _Mode("Mode",Float)=1
 _Kind("Role",Float)=0
 _Map("Field",Float)=0
 _Project("Ground",Float)=0
 }
 SubShader {
 Tags{"Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"}
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Assets/Game/03.Resources/Art/ForestLight/Canopy.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 CBUFFER_START(UnityPerMaterial)
 float4 _Rect,_Size;
 float _Mode,_Kind,_Map,_Project;
 CBUFFER_END
 struct In {float3 p:POSITION;float2 uv:TEXCOORD0;};
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 ws:TEXCOORD1;};
 V vert(In a){
   V o;
   float3 p=TransformObjectToWorld(a.p);
   o.ws=p;
   if(_Project>.5){
     p.xz+=max(p.y,0.)*float2(.82,.62);
     p.y=.017;
   }
   o.pos=TransformWorldToHClip(p);o.uv=a.uv;return o;
 }
 float4 fetch(float2 uv){
   float4 c=SAMPLE_TEXTURE2D_LOD(_MainTex,sampler_MainTex,clamp(uv,_Rect.xy,_Rect.zw),0);
   c.rgb*=c.a;return c;
 }
 float4 frag(V o):SV_Target {
   float2 span=_Rect.zw-_Rect.xy;
   float2 local=(o.uv-_Rect.xy)/span;
   float2 units=span/_Size.xy;
   float sun=glade(o.ws),leaf=dapple(o.ws);
   float shaft=(.18+.97*sun)*(.48+.79*leaf);
   float flying=step(1.5,_Kind);
   if(_Project>.5){
     float2 radius=units*(.018+.031*saturate(o.ws.y)+.047*flying);
     float a=0;
     [unroll]for(int k=0;k<16;k++){
       float2 dir=float2(cos(k*2.4),sin(k*2.4))*sqrt((k+.5)/16.);
       a+=fetch(o.uv+radius*dir).a;
     }
     return float4(.009,.01,.019,(a/16.)*(.34+.31*sun)*(1.-.14*flying));
   }
   float h=saturate(local.y),hero=1.-step(.5,_Kind);
   float2 uv=o.uv;
   float2 cell=units/55.;
   if(_Mode>1.5) {
     float2 p=(o.uv-_Rect.xy)/cell;
     uv=_Rect.xy+(floor(p)+.5)*cell;
   }
   float4 t=0;
   float2 footprint=units*(_Mode>1.5?.018:.0025);
   [unroll]for(int i=0;i<4;i++) [unroll]for(int j=0;j<4;j++)
     t+=fetch(uv+footprint*((float2(i,j)+.5)*.25-.5));
   t/=16.;
   clip(t.a-.055);
   float3 albedo=t.rgb/max(.055,t.a);
   float y=dot(albedo,float3(.2126,.7152,.0722));
   float3 sky=float3(.61,.685,.81);
   float3 warm=float3(1.31,1.06,.674);
   if(_Map>.5 && _Map<1.5)sky=float3(.77,.77,.735);
   if(_Map>1.5)sky=float3(.58,.73,.78);
   // Ambient bounce and key color shared by both sides of this encounter.
   if(_Map>2.5){sky=float3(.59,.72,.71);warm=float3(1.22,1.11,.78);}
   if(_Map>3.5){sky=float3(.61,.46,.50);warm=float3(1.55,.78,.37);}
   if(_Map>4.5){sky=float3(.40,.46,.76);warm=float3(.74,1.09,1.38);}
   if(_Map>5.5){sky=float3(.43,.54,.83);warm=float3(.88,1.04,1.48);}
   if(_Map>6.5){sky=float3(.78,.67,.67);warm=float3(1.35,.99,.65);}
   if(_Map>7.5){sky=float3(.71,.80,.93);warm=float3(1.03,1.07,1.17);}
   float2 towardLight=float2(-.018,.021)*units;
   float edge=saturate(1.-.55*fetch(uv+towardLight).a-.45*fetch(uv+towardLight*1.93).a);
   float3 paint=lerp(albedo,y.xxx,.045+.084*hero);
   float3 ambient=sky*(.73+.37*h);
   float3 direct=warm*shaft*(.33+.57*h);
   float3 reflected=lerp(float3(.138,.088,.044),float3(.046,.094,.11),step(1.5,_Map))*(1.-h);
   if(_Map>2.5 && _Map<3.5)reflected=float3(.079,.101,.067)*(1.-h);
   if(_Map>3.5 && _Map<4.5)reflected=float3(.17,.057,.021)*(1.-h);
   if(_Map>6.5 && _Map<7.5)reflected=float3(.15,.083,.062)*(1.-h);
   float faceLight=saturate(.58+.72*(.5-local.x)+.26*(h-.5));
   float3 c=paint*(ambient*(.72+.42*faceLight)+direct*(.42+faceLight)+reflected);
   c*=1.-.20*(1.-flying)*(1.-smoothstep(.005,.24,o.ws.y));
   c+=smoothstep(.50,.93,h)*faceLight*float3(.07,.042,.011)*sqrt(y)*(.6+shaft);
   c+=float3(.005,.006,.01)*(1.-y);
   c+=warm*edge*(.107+.61*shaft)*smoothstep(.03,.63,h);
   c+=airLight(_WorldSpaceCameraPos,o.ws,0)*.57;
   return float4(c,smoothstep(.06,.94,t.a));
 }
 ENDHLSL
 }
 }
}

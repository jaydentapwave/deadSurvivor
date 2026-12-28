Shader "ForestLight/Cast" {
 Properties { _MainTex("Sprite",2D)="white"{} _Shadow("Contact",Float)=0 }
 SubShader{
 Tags{"Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"}
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Canopy.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 CBUFFER_START(UnityPerMaterial)
 float _Shadow;
 CBUFFER_END
 struct In {float3 p:POSITION;float2 uv:TEXCOORD0;};
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 ws:TEXCOORD1;};
 V vert(In a){
  V o;
  if(_Shadow>.1)a.p.x+=.31*a.uv.y;
  o.ws=TransformObjectToWorld(a.p);o.pos=TransformWorldToHClip(o.ws);o.uv=a.uv;return o;
 }
 float4 frag(V o):SV_Target{
  float2 q=o.uv-.5;
  if(_Shadow>.1){
   float2 core=(q+float2(.124,.05))*float2(2.55,3.11);
   float sh=.69*pow(saturate(1.-dot(q,q)*4.),.58)+.48*saturate(1.-dot(core,core));
   return float4(.005,.004,.011,saturate(sh));
  }
  float4 t=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,o.uv);
  float edge=1.-SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,o.uv+float2(-.009,.013)).a;
  float sun=glade(o.ws)*(.53+.47*dapple(o.ws));
  t.rgb*=lerp(float3(.67,.68,.749),float3(1.136,1.074,.992),o.uv.y);
  t.rgb*=1.+sun*float3(.58,.321,.14);
  t.rgb+=edge*(.15+.84*sun)*smoothstep(.13,.61,o.uv.y)*float3(1.,.68,.29);
  return t;
 }
 ENDHLSL
 }
 }
}

Shader "WindStudy/Actor"{
 Properties { _MainTex("Sprite",2D)="white"{} _Shadow("Contact",Float)=0 }
 SubShader{
 Tags{"Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"}
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 CBUFFER_START(UnityPerMaterial)
 float _Shadow;
 CBUFFER_END
 struct In {float3 p:POSITION;float2 uv:TEXCOORD0;};
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(In a){V o;o.pos=TransformObjectToHClip(a.p);o.uv=a.uv;return o;}
 float4 frag(V o):SV_Target{
  float2 q=o.uv-.5;
  if(_Shadow>.1)return float4(.019,.012,.022,.94*pow(saturate(1.-dot(q,q)*4.),.75));
  float4 t=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,o.uv);
  t.rgb*=lerp(float3(.72,.71,.76),float3(1.24,1.09,.95),o.uv.y);
  return t;
 }
 ENDHLSL
 }
 }
}

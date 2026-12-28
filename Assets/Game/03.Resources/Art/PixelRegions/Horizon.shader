Shader "PixelRegions/Horizon" {
 Properties { _MainTex("Original concept",2D)="white"{} }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
 Cull Off
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 struct V {float4 p:SV_POSITION;float3 ws:TEXCOORD0;};
 V vert(float3 p:POSITION){V o;o.ws=TransformObjectToWorld(p);o.p=TransformWorldToHClip(o.ws);return o;}
 float4 frag(V o):SV_Target{
   // Project from the FP1 reference lens into a fixed world-space scenic flat.
   // Its perspective changes with the spectator, independently of the nearer meshes.
   float3 pos=o.ws-float3(0,2.48,0);
   float d=30.+dot(pos.yz,float2(-.17364818,.98480775));
   float2 uv=float2(.5625*pos.x,dot(pos.yz,float2(.98480775,.17364818)))/(.375028*d)+.5;
   // Ease the last 6% into shaded wings at the two orbit limits.
   float wing=max(0.,abs(uv.x-.5)-.44);
   float sx=.5+sign(uv.x-.5)*(min(.44,abs(uv.x-.5))+.06*(1.-exp(-wing/.06)));
   float2 sampleUV=float2(sx,1.-(1.-uv.y)*.955);
   float3 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,sampleUV).rgb;
   c*=1.-.92*smoothstep(.012,.116,wing);
   c*=1.-.52*smoothstep(.45,.52,1.-sampleUV.y);
   return float4(c*1.14,1.);
 }
 ENDHLSL
 }
 }
}

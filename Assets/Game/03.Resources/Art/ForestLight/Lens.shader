Shader "ForestLight/Lens" {
 Properties { _MainTex("Camera",2D)="white"{} _Clock("Time",Float)=0 }
 SubShader{ Cull Off ZWrite Off ZTest Always
 Pass {
 HLSLPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _Clock;
 float hash(float2 x){return frac(sin(dot(x,float2(91.47,331.19)))*42583.15);}
 float cone(float x,float w){return exp(-x*x*w*w);}
 float4 frag(v2f_img i):SV_Target{
  float2 uv=i.uv,p=float2(uv.x,1.-uv.y);
  float4 raw=tex2D(_MainTex,uv);
  float blur=2.6*(1.-smoothstep(.0,.625,p.y))+13.*smoothstep(.79,1.,p.y);
  float3 acc=raw.rgb*2., bloom=max(raw.rgb-.61,0.);
  [unroll] for(int n=0;n<15;n++){
   float2 dir=float2(cos(n*2.4)*.5625,sin(n*2.4))*(n+2.)/17.;
   acc+=tex2D(_MainTex,uv+dir*blur/1080.).rgb;
   bloom+=max(tex2D(_MainTex,uv+dir*.027).rgb-.61,0.);
  }
  float3 c=acc/17.+bloom*.040;
  float2 cell=uv*float2(27.,15.)-float2(2.,1.)*(_Clock/12.);
  float2 ix=floor(cell);float id=hash(float2(ix.x-2.*ix.y,frac(ix.x*.5)));
  float2 pt=.25+.5*float2(id,frac(id*43.));
  pt.x+=.097*sin(1.04719755*_Clock+id*6.28);
  float r=length(frac(cell)-pt);
  c+=float3(.99,.8,.48)*step(.74,id)*(.52+.48*sin(_Clock*2.094395+id*180.))*exp(-r*r*1000.)*(1.-smoothstep(.62,.85,p.y));
  float vignette=smoothstep(.19,.73,length((uv-.5)*float2(1.09,1.21)));
  c=lerp(c,float3(.0025,.005,.012),saturate(.634*vignette+.35*smoothstep(.79,1.,p.y)));
  return float4(c/(.965+.432*c),1);
 }
 ENDHLSL
 }
 }
}

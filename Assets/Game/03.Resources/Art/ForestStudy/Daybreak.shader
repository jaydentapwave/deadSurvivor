Shader "ForestStudy/Daybreak" {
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
  float blur=3.9*(1.-smoothstep(.0,.63,p.y))+13.*smoothstep(.78,1.,p.y);
  float3 acc=raw.rgb*2., bloom=max(raw.rgb-.55,0.);
  [unroll] for(int n=0;n<15;n++){
   float2 dir=float2(cos(n*2.4)*.5625,sin(n*2.4))*(n+2.)/17.;
   acc+=tex2D(_MainTex,uv+dir*blur/1080.).rgb;
   bloom+=max(tex2D(_MainTex,uv+dir*.023).rgb-.55,0.);
  }
  float3 c=acc/17.+bloom*.071;
  float b=(p.x-.213-.49*p.y)/(1.+p.y*.42)+.004*sin(_Clock*.523599);
  float ray=cone(b-.035,13.)*.33+cone(b-.069,59.)*.203+cone(b-.121,39.)*.14+cone(b+.026,83.)*.114;
  ray*=.70+.096*sin(b*151.)+.018*sin(617.*b);
  float haze=cone(p.x-.46,4.3)*cone(p.y-.43,4.84);
  c+=float3(1.,.951,.89)*ray*(.26+.67*cone(p.y-.38,3.12))*(1.-smoothstep(.5,.71,p.y));
  c+=float3(.88,.909,1.)*.086*haze;
  float2 cell=uv*float2(27.,15.)-float2(2.,1.)*(_Clock/12.);
  float2 ix=floor(cell);float id=hash(float2(ix.x-2.*ix.y,frac(ix.x*.5)));
  float2 pt=.25+.5*float2(id,frac(id*43.));
  pt.x+=.097*sin(1.04719755*_Clock+id*6.28);
  float r=length(frac(cell)-pt);
  c+=float3(.99,.8,.48)*step(.74,id)*(.52+.48*sin(_Clock*2.094395+id*180.))*exp(-r*r*1000.)*(1.-smoothstep(.62,.85,p.y));
  float vignette=smoothstep(.19,.73,length((uv-.5)*float2(1.09,1.21)));
  c=lerp(c,float3(.004,.007,.021),saturate(.69*vignette+.35*smoothstep(.79,1.,p.y)));
  return float4(c/(.94+.327*c),1);
 }
 ENDHLSL
 }
 }
}

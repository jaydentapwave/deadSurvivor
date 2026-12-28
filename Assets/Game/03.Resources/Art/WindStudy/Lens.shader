Shader "WindStudy/Lens" {
 Properties { _MainTex("Camera",2D)="white"{} _Clock("Sun",Float)=0 }
 SubShader{Cull Off ZWrite Off ZTest Always
 Pass {
 HLSLPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _Clock;
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float4 frag(v2f_img i):SV_Target{
  float2 uv=i.uv, p=float2(uv.x,1.-uv.y);
  float blur=3.8*(1.-smoothstep(.0,.53,p.y))+12.*smoothstep(.79,1.,p.y);
  float3 c=tex2D(_MainTex,uv).rgb;
  float3 acc=c*2., bloom=max(c-.65,0.);
  [unroll]for(int n=0;n<12;n++){
   float2 dir=float2(cos(n*2.4)*.5625,sin(n*2.4))*(n+2.)/14.;
   acc+=tex2D(_MainTex,uv+dir*blur/1080.).rgb;
   bloom+=max(tex2D(_MainTex,uv+dir*.016).rgb-.6,0.);
  }
  c=acc/14.+bloom*.047;
  float beam=p.x-.47*p.y+.009*sin(_Clock*.523599);
  float light=(.65+.28*sin(44*beam)+.14*cos(107*beam)+.11*sin(220*beam));
  light*=exp(-pow(abs(beam-.092)*5.,2.2))*(1.-smoothstep(.1,.91,p.y));
  c+=float3(1,.813,.51)*light*.205;
  float2 cell=uv*float2(25.,12.)-float2(2.,1.)*(_Clock/12.);
  float2 ix=floor(cell);float id=hash(float2(ix.x-2.*ix.y,frac(ix.x*.5)));float2 center=.25+.5*float2(id,frac(id*43.));
  float r=length(frac(cell)-center);
  c+=float3(.9,.72,.34)*step(.69,id)*(.52+.48*sin(_Clock*2.094395+id*180.))*exp(-r*r*1150.)*(1.-smoothstep(.63,.85,p.y));
  float vignette=smoothstep(.22,.74,length((uv-.5)*float2(1.08,1.13)));
  c=lerp(c,float3(.006,.012,.019),.71*vignette+.33*smoothstep(.78,1.,p.y));
  return float4(c/(.96+.19*c),1);
 }
 ENDHLSL
 }
 }
}

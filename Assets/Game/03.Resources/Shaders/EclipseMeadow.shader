Shader "Game/Eclipse Meadow"
{
    Properties
    {
        _MainTex("Artwork", 2D) = "white" {}
        [Enum(Base,0,Rotor,1,Streamer,2,Reeds,3,Grass,4,Contact,5)] _Part("Layer", Float) = 0
        _Wind("Phase, strength, shade", Vector) = (0,1,1,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Wind;
                float _Part;
            CBUFFER_END
            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; float2 local : TEXCOORD1; };
            struct Output { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; float2 local : TEXCOORD1; half light : TEXCOORD2; };

            Output Vert(Input i)
            {
                Output o;
                float3 p = i.vertex.xyz;
                float x = i.local.x;
                float t = _Wind.x;
                float gust = _Wind.y * (.78 + .22*cos(t) + .08*cos(t*3));
                o.light = 1;
                if (_Part == 2)
                {
                    // 매듭과 첫 주름을 고정하고 꼬리에만 큰 파동을 전달한다.
                    float weight = smoothstep(.07, .96, x);
                    float fold = sin(11*x-7*t) + .36*sin(21*x-11*t);
                    p.y += weight * gust * (.158*fold + .105*sin(4*x-3*t));
                    p.x -= weight * gust * .068 * (1 - cos(11*x-7*t));
                    o.light += .15 * weight * gust * cos(11*x-7*t);
                }
                if (_Part == 3 || _Part == 4)
                {
                    float nearGrass = step(3.5, _Part);
                    float tip = smoothstep(.10, 1, i.local.y);
                    float wave = .61*sin(18*x-5*t) + .29*sin(39*x-7*t) + .10*sin(93*x-12*t);
                    float bend = tip*gust*(.14 + wave);
                    p.x += lerp(.192,.465,nearGrass)*bend;
                    p.y -= lerp(.057,.144,nearGrass)*bend;
                    o.light += .115 * tip * gust * sin(18*x-5*t+.65);
                }
                o.vertex = TransformObjectToHClip(p);
                o.uv = i.uv;
                o.local = i.local;
                return o;
            }

            half4 Frag(Output i) : SV_Target
            {
                float2 q = i.local;
                if (_Part == 5)
                {
                    float2 d = q*2-1;
                    return half4(.045,.022,.027, .44*(1-smoothstep(.04,1,dot(d,d))));
                }
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                if (_Part == 1)
                {
                    // 천의 매듭과 날개 끝은 아틀라스의 같은 열 일부를 사용한다.
                    if (i.uv.x > .598 && abs(i.uv.y-.49)<.18) discard;
                }
                if (_Part == 0)
                {
                    float t = _Wind.x;
                    float band = smoothstep(.09,.23,q.y) * (1-smoothstep(.53,.60,q.y));
                    float s = q.x * 9.4 - t + q.y * 5;
                    float body = .62*sin(s) + .28*sin(2*s+q.y*19) + .16*cos(3*s-q.y*8);
                    float shade = band * smoothstep(-.36,.94,body) * _Wind.y * _Wind.z;
                    c.rgb *= 1-half3(.205,.172,.119)*shade;
                }
                return half4(c.rgb*i.light, c.a);
            }
            ENDHLSL
        }
    }
}

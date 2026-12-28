Shader "DeadSurvivor/ForestActor"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite", 2D) = "white" {}
        [HideInInspector] _BodyHeight("Body height", Float) = 72
        [HideInInspector] _FrameRows("Animation rows", Float) = 1
        [HideInInspector] _Color("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Assets/Game/03.Resources/Art/ForestLight/Canopy.hlsl"
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_OUTPUTS half4 color : COLOR; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _FrameRows;
                float _BodyHeight;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 texel = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                clip(texel.a - .5);
                float frameHeight = _MainTex_TexelSize.w / _FrameRows;
                float t = frac(i.uv.y * _FrameRows);
                // Full-body cels have six pixels below the foot and headroom for the stride.
                if (_FrameRows > 1) t = saturate((t * frameHeight - 6) / _BodyHeight);
                float2 screen = GetNormalizedScreenSpaceUV(i.positionCS) - .5;
                // Project onto the wider battle road. Both sides sample the same canopy.
                float3 canopyPos = float3(screen.x * 20, t * (_FrameRows > 1 ? _BodyHeight : frameHeight) / 48, 4 - screen.y * 20);
                float light = glade(canopyPos) * (.53 + .47 * dapple(canopyPos));
                float2 diagonal = i.uv + float2(-1, 1) * _MainTex_TexelSize.xy;
                float edge = 1 - SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, diagonal).a;
                float vignette = smoothstep(.19, .73, length(screen * float2(1.09,1.21)));
                float3 c = texel.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    c = LinearToSRGB(c);
                #endif
                float3 tone = float3(.67,.68,.749) + t * float3(.466,.394,.243);
                c = lerp(c, dot(c, float3(.25,.65,.1)).xxx, .09);
                c *= sqrt(tone * (1 + light * float3(.58,.321,.14))) * (.96 - .17 * vignette);
                float3 rim = edge * smoothstep(.13,.61,t) * (8 + light * 37) * float3(1,.72,.37);
                c += (rim + pow(1-t,3) * float3(6,4,2) + float3(3,3,5) + light*t*6) / 255;
                #ifndef UNITY_COLORSPACE_GAMMA
                    c = SRGBToLinear(c);
                #endif
                return half4(c, texel.a) * i.color;
            }
            ENDHLSL
        }
    }
}

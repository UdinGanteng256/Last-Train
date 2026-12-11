Shader "Last Train/Moving Windows"
{
    Properties
    {
        _SkyTint ("Sky Tint", Color) = (0.08, 0.11, 0.19, 1)
        _Travel ("Travel", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _SkyTint;
                float _Travel;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float3 pos : TEXCOORD0; };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings result;
                result.pos = TransformObjectToWorld(positionOS);
                result.positionCS = TransformWorldToHClip(result.pos);
                return result;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float y = saturate((input.pos.y - 0.68) / 1.8);
                float x = input.pos.z * 0.83 - _Travel * 3.7;
                float segment = floor(x);
                float seed = frac(sin(segment * 14.37) * 131.17);
                float skyline = step(y, seed * 0.48 + 0.12) * step(frac(x), 0.88);
                float stripe = step(0.92, frac(x * 2.4)) * step(0.82, seed);
                float railLamp = stripe * smoothstep(0.08, 0.17, y) * (1.0 - smoothstep(0.21, 0.41, y));
                float farLight = step(0.91, frac(x * 0.45)) * (1.0 - smoothstep(0.03, 0.18, abs(y - 0.52)));
                half3 sky = _SkyTint.rgb * (0.46 + y * 0.54);
                sky = lerp(sky, sky * 0.27, skyline * 0.78);
                sky += railLamp * _SkyTint.rgb * 1.35 + farLight * _SkyTint.rgb * 0.16;
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}

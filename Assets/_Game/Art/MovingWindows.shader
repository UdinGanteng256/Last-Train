Shader "Last Train/Moving Windows"
{
    Properties
    {
        _SkyTint ("Sky Tint", Color) = (0.08, 0.11, 0.19, 1)
        _Travel ("Travel", Float) = 0
        _Fracture ("Memory fracture", Range(0,1)) = 0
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
                float _Fracture;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float3 pos : TEXCOORD0; };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings result;
                result.pos = TransformObjectToWorld(positionOS);
                result.positionCS = TransformWorldToHClip(result.pos);
                return result;
            }

            float Noise(float n)
            {
                return frac(sin(n * 19.83) * 4333.19);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float y = saturate((input.pos.y - 0.83) / 1.20);
                float dawn = saturate((_SkyTint.r - _SkyTint.b) * 2.4);
                float dark = saturate((_SkyTint.b - 0.02) * 3.1 + dawn);
                // Sections of the same skyline lose alignment. The bands stay fixed in
                // carriage space so there is no random flicker when the camera turns.
                float slice = floor(y * 18.0);
                float shift = Noise(slice + 4.0) - 0.5;
                float seam = step(0.23, abs(shift)) * _Fracture;
                float z = input.pos.z + shift * seam * 3.4;
                float farX = z * 0.68 + _Travel * 0.41;
                float midX = z * 0.95 + _Travel * 1.04;
                float postX = z * 0.26 + _Travel * 0.92;
                float skyline = 0.17 + 0.34 * Noise(floor(farX));
                half3 sky = _SkyTint.rgb * lerp(1.25, 0.48, y);
                sky += dawn * half3(0.34, 0.16, 0.063) * exp(-5.3 * abs(y - 0.5));
                half3 landscape = _SkyTint.rgb * (0.14 + dawn * 0.17);
                sky = lerp(landscape, sky, smoothstep(skyline, skyline + 0.015, y));

                float row = floor(y * 20);
                float lit = step(0.76, Noise(floor(farX * 6) + row * 17.1));
                lit *= step(0.38, frac(farX * 6)) * step(0.60, frac(y * 20));
                lit *= step(0.11, y) * step(y + 0.025, skyline);
                sky += lit * half3(0.68, 0.42, 0.19) * dark * (1.0 - dawn * 0.8);
                float trees = 0.10 + 0.24 * Noise(floor(midX * 2.5));
                sky = lerp(sky, landscape * 0.67, (1.0 - smoothstep(trees, trees + 0.035, y)) * 0.84);
                float post = 1.0 - smoothstep(0.024, 0.049, abs(frac(postX) - 0.13));
                sky = lerp(sky, landscape * 0.44, post * 0.94);
                float lamp = exp(-110.0 * abs(frac(postX) - 0.28) - 48.0 * abs(y - 0.63));
                sky += lamp * half3(1.0, 0.70, 0.36) * dark * (1.0 - dawn * 0.88);
                sky += half3(0.026, 0.045, 0.063) * seam * (0.35 + abs(shift));
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}

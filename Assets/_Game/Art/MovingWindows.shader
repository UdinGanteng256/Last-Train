Shader "Last Train/Moving Windows"
{
    Properties
    {
        _SkyTint ("Sky Tint", Color) = (0.08, 0.11, 0.19, 1)
        [HideInInspector] _Far ("Far facade", Float) = 0
        _Travel ("Travel", Float) = 0
        _Fracture ("Memory fracture", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull Back
        Pass
        {
            HLSLPROGRAM
            #pragma multi_compile_instancing
            #pragma shader_feature_local _CITY_FACADE
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _SkyTint;
                float _Far;
                float _Travel;
                float _Fracture;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float3 pos : TEXCOORD0; };

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes v)
            {
                Varyings result;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 world = TransformObjectToWorld(v.positionOS);
                result.positionCS = TransformWorldToHClip(world);
                #if defined(_CITY_FACADE)
                    float3 origin = TransformObjectToWorld(float3(0,0,0));
                    float u = abs(v.normalOS.x) > .5 ? v.positionOS.z : v.positionOS.x;
                    float seed = floor(origin.x * 11. + origin.y * 17.);
                    result.pos = float3((u + .5) * lerp(6., 9., _Far), world.y * .76 + .43, seed);
                #else
                    result.pos = world;
                #endif
                return result;
            }

            float Noise(float n)
            {
                n = frac(n * .1031);
                n *= n + 33.33;
                return frac(n * (n + n));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                #if defined(_CITY_FACADE)
                float2 grid = input.pos.xy;
                float2 cell = floor(grid);
                float2 d = abs(frac(grid) - .5);
                float2 aa = clamp(fwidth(grid) * .65, .025, .27);
                float2 pane = 1. - smoothstep(float2(.31,.22) - aa, float2(.31,.22) + aa, d);
                float pick = Noise(cell.x + cell.y * 13.7 + input.pos.z);
                float lit = smoothstep(.69, .76, pick);
                half3 lamp = lerp(half3(.28,.48,.79), half3(1.,.65,.32), step(.86,pick));
                float glow = saturate(1. - dot(d,d) * 4.);
                half3 wall = _SkyTint.rgb * (.68 + .32 * saturate(grid.y * .24));
                wall += half3(.012,.021,.039) * _Far;
                float visibility = lerp(.76, .31, _Far) * (1. - smoothstep(.25,.9, fwidth(grid.x)));
                return half4(wall + lamp * lit * visibility * (pane.x * pane.y * .73 + glow * glow * .13), 1);
                #else
                // The backdrop sits 22.5 m away, well beyond the 1.2 m high window aperture.
                float y = saturate((input.pos.y + 4.5) / 14.);
                float dawn = saturate((_SkyTint.r - _SkyTint.b) * 2.4);
                float dark = saturate((_SkyTint.b - 0.02) * 3.1 + dawn);
                // Sections of the same skyline lose alignment. The bands stay fixed in
                // carriage space so there is no random flicker when the camera turns.
                float slice = floor(y * 18.0);
                float shift = Noise(slice + 4.0) - 0.5;
                float seam = step(0.23, abs(shift)) * _Fracture;
                float z = input.pos.z + shift * seam * 3.4;
                float farX = z * 0.18 + _Travel * 0.41;
                float midX = z * 0.29 + _Travel * 1.04;
                float postX = z * 0.26 + _Travel * 0.92;
                float skyline = 0.17 + 0.34 * Noise(floor(farX));
                half3 sky = _SkyTint.rgb * lerp(1.25, 0.48, y);
                sky += dawn * half3(0.34, 0.16, 0.063) * exp(-5.3 * abs(y - 0.5));
                half3 landscape = _SkyTint.rgb * (0.14 + dawn * 0.17);
                sky = lerp(landscape, sky, smoothstep(skyline, skyline + 0.015, y));

                float row = floor(y * 20);
                float lit = step(0.76, Noise(floor(farX * 6) + row * 17.1));
                float2 lens = frac(float2(farX * 6., y * 20.)) - .5;
                float radius2 = dot(lens,lens);
                lit *= .68 * (1. - smoothstep(.022,.086,radius2)) + .16 * saturate(1. - radius2 * 4.);
                lit *= step(0.11, y) * step(y + 0.025, skyline);
                sky += lit * half3(0.68, 0.42, 0.19) * dark * (1.0 - dawn * 0.8);
                float trees = 0.10 + 0.24 * Noise(floor(midX * 2.5));
                sky = lerp(sky, landscape * 0.67, (1.0 - smoothstep(trees, trees + 0.035, y)) * 0.84);
                float post = 1.0 - smoothstep(0.024, 0.049, abs(frac(postX) - 0.13));
                sky = lerp(sky, landscape * 0.44, post * 0.94);
                float lamp = exp(-110.0 * abs(frac(postX) - 0.28) - 48.0 * abs(y - 0.63));
                sky += lamp * half3(1.0, 0.70, 0.36) * dark * (1.0 - dawn * 0.88);
                sky += half3(0.026, 0.045, 0.063) * seam * (0.35 + abs(shift));
                // Faint stationary overhead bands reflected in the glass.
                float band = abs(y - .68 + .016 * frac(input.pos.z * .15));
                sky += half3(.024,.028,.038) * (1. - smoothstep(.004,.029,band)) * dark;
                return half4(sky, 1);
                #endif
            }
            ENDHLSL
        }
    }
}

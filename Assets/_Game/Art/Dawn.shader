Shader "Last Train/Dawn"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings { float4 positionCS : SV_POSITION; float2 plane : TEXCOORD0; };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS);
                o.plane = positionOS.xy * float2(1.7, 2.6);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.plane;
                float2 sun = p - float2(-0.28, 0.31);
                float r = length(sun);
                half3 color = lerp(half3(1,0.57,0.30), half3(0.46,0.48,0.83), smoothstep(0.04,1.11,p.y));
                color += half3(0.62,0.50,0.30) * exp(-r*3.2);
                color += half3(0.72,0.81,0.95) * (1-smoothstep(.085,.094,r));
                float ridge = -.07 + .041*sin(9*p.x) + .02*sin(18*p.x+.7);
                color = lerp(half3(.84,.43,.34), color, smoothstep(ridge-.012,ridge+.005,p.y));
                float water = 1-smoothstep(-.185,-.173,p.y);
                float ripple = sin(153*p.y+sin(17*p.x))*sin(91*p.y-8*p.x);
                half3 lake = lerp(half3(.29,.27,.46),half3(.98,.62,.44),saturate(p.y+1.13));
                lake += half3(.75,.60,.40)*exp(-abs(sun.x+.045*ripple)*12)*(.66+.34*ripple);
                return half4(lerp(color,lake,water),1);
            }
            ENDHLSL
        }
    }
}

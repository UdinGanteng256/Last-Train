Shader "Last Train/Carriage Patina"
{
    Properties { _Wear("Wear", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-20" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off
            Offset -1,-1
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Wear;
            CBUFFER_END
            struct V { float4 clip:SV_POSITION; float3 p:TEXCOORD0; };
            V Vert(float3 p:POSITION)
            {
                V v;
                v.p=TransformObjectToWorld(p);
                v.clip=TransformWorldToHClip(v.p);
                return v;
            }
            float hash(float2 p)
            {
                float3 q=frac(p.xyx * float3(.1031,.1030,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float field(float2 p)
            {
                float2 i=floor(p), f=frac(p);
                f=f*f*(3.-2.*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                    lerp(hash(i+float2(0,1)),hash(i+1.),f.x),f.y);
            }
            half4 Frag(V v):SV_Target
            {
                float3 n=abs(cross(ddx(v.p),ddy(v.p)));
                float2 uv=n.y>max(n.x,n.z) ? v.p.xz : (n.z>n.x ? v.p.xy : v.p.zy);
                float stain=field(uv*float2(5,2));
                float streak=field(uv*float2(53,6)+stain*.8);
                float grit=field(uv*93.);
                float edge=smoothstep(.47,.8,stain*.54+streak*.25+grit*.21);
                float split=step(.81,hash(float2(floor(v.p.y*13),1.)));
                float tear=split*smoothstep(.32,.60,streak)*.115;
                half3 rust=lerp(half3(.012,.009,.008),half3(.13,.045,.011),grit*stain);
                rust+=tear*half3(.29,.34,.21);
                return half4(rust,saturate(_Wear*(.29+edge*.84+tear)));
            }
            ENDHLSL
        }
    }
}

Shader "Hell/SchoolArchitecture"
{
    Properties { _MainTex ("School surface", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            struct Input
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };
            struct Varying
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half shade : TEXCOORD1;
                half fog : TEXCOORD2;
            };
            Varying vert(Input v)
            {
                Varying o;
                o.position = TransformObjectToHClip(v.vertex.xyz);
                o.uv = v.uv;
                float3 normal = TransformObjectToWorldNormal(v.normal);
                // Fixed mild facing contrast. No point lights, bloom or gameplay effects.
                o.shade = 0.90 + 0.05 * normal.x + 0.03 * normal.z;
                o.fog = ComputeFogFactor(o.position.z);
                return o;
            }
            half4 frag(Varying i) : SV_Target
            {
                half3 color = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb * i.shade;
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}

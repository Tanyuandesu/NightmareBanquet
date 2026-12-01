Shader "Hell/SchoolArchitectureLighting"
{
    Properties { _HellPaintSurface ("Paint surface", Float)=0  _MainTex ("School surface", 2D) = "white" {} }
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
            #include "HellSchoolLighting.hlsl"
            float _HellPaintSurface;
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
                float3 world : TEXCOORD3;
                float3 normal : TEXCOORD4;
            };
            Varying vert(Input v)
            {
                Varying o;
                o.position = TransformObjectToHClip(v.vertex.xyz);
                o.uv = v.uv;
                o.world=TransformObjectToWorld(v.vertex.xyz);
                o.normal=TransformObjectToWorldNormal(v.normal);
                float3 normal = TransformObjectToWorldNormal(v.normal);
                // Fixed mild facing contrast. No point lights, bloom or gameplay effects.
                o.shade = 0.90 + 0.05 * normal.x + 0.03 * normal.z;
                o.fog = ComputeFogFactor(o.position.z);
                return o;
            }
            half4 frag(Varying i) : SV_Target
            {
                half3 color = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb * i.shade;
                float illumination=HellSchoolLight(i.world,normalize(i.normal));
                // Palette slot 9 is the physical tube, whose dimming is supplied by the E1 tube overlay.
                bool tube=_HellPaintSurface>.5 && abs(i.uv.x-9.5/16.0)<.025 && i.normal.y<-.5;
                if(tube && _HellLightingEnabled>.5)illumination=1.25;
                return half4(MixFog(color*illumination,i.fog),1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}

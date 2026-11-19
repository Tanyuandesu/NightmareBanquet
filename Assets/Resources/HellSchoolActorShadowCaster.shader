Shader "Hidden/Hell/SchoolActorShadowCaster"
{
    Properties
    {
        _Silhouette ("Silhouette atlas", 2D) = "white" {}
        _SilhouetteUV ("Atlas scale and offset", Vector) = (1,1,0,0)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            TEXTURE2D(_Silhouette);
            SAMPLER(sampler_Silhouette);

            CBUFFER_START(UnityPerMaterial)
            float4 _SilhouetteUV;
            CBUFFER_END

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                float3 worldPosition = TransformObjectToWorld(input.positionOS.xyz);
                float3 worldNormal = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirection = normalize(_LightPosition - worldPosition);
                #else
                    float3 lightDirection = _LightDirection;
                #endif
                // The card casts on both sides. Face the bias normal toward the lamp.
                worldNormal *= dot(worldNormal, lightDirection) < 0 ? -1 : 1;
                float4 clipPosition = TransformWorldToHClip(ApplyShadowBias(worldPosition, worldNormal, lightDirection));
                Varyings output;
                output.positionCS = ApplyShadowClamping(clipPosition);
                output.uv = input.uv * _SilhouetteUV.xy + _SilhouetteUV.zw;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half opacity = SAMPLE_TEXTURE2D(_Silhouette, sampler_Silhouette, input.uv).a;
                clip(opacity - 0.5h);
                return 0;
            }
            ENDHLSL
        }
    }
    Fallback Off
}

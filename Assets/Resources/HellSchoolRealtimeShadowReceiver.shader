Shader "Hell/SchoolRealtimeShadowReceiver"
{
    Properties { _HellPaintSurface ("Paint surface", Float)=0  _MainTex ("School surface", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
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
            half3 LocalLight(Varying input, half3 surfaceColor, half3 styledColor)
            {
                #if defined(_ADDITIONAL_LIGHTS) || USE_FORWARD_PLUS
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.world;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.position);
                    float3 surfaceNormal = normalize(input.normal);
                    float directCoverage = 0;
                    half3 directColor = 0;
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light schoolLight = GetAdditionalLight(lightIndex, inputData.positionWS, half4(1, 1, 1, 1));
                        #if defined(_LIGHT_LAYERS)
                            if (!IsMatchingLightLayer(schoolLight.layerMask, 2u)) continue;
                        #endif
                        float diffuse = saturate(dot(surfaceNormal, schoolLight.direction));
                        float strength = saturate(diffuse * schoolLight.distanceAttenuation * 3.1);
                        float lampFade = saturate(max(schoolLight.color.r, max(schoolLight.color.g, schoolLight.color.b)) / 1.35);
                        directCoverage += strength * lampFade;
                        directColor += schoolLight.color * (strength * schoolLight.shadowAttenuation);
                    LIGHT_LOOP_END
                    // Substitute part of the local baked contribution. The shadow map gates only direct light.
                    // Keep a readable C Dramatic ambient floor, but give actual shadow maps
                    // enough local contrast to remain visible during normal FPS movement.
                    // The overlap clamp prevents two active fixtures from washing the image out.
                    return styledColor * (1.0 - .68 * saturate(directCoverage)) +
                        surfaceColor * min(directColor / max(1, directCoverage), 1.12h);
                #else
                    return styledColor;
                #endif
            }

            half4 frag(Varying i) : SV_Target
            {
                half3 color = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb * i.shade;
                float illumination=HellSchoolLight(i.world,normalize(i.normal));
                // Palette slot 9 is the physical tube, whose dimming is supplied by the E1 tube overlay.
                bool tube=_HellPaintSurface>.5 && abs(i.uv.x-9.5/16.0)<.025 && i.normal.y<-.5;
                if(tube && _HellLightingEnabled>.5)illumination=1.25;
                half3 styledColor = color * illumination;
                if (!tube) styledColor = LocalLight(i, color, styledColor);
                return half4(MixFog(styledColor,i.fog),1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}

Shader "Hell/NightmareEnemy"
{
    Properties
    {
        [MainTexture] _BaseMap ("Original silhouette atlas", 2D) = "white" {}
        [MainColor] _BaseColor ("School light and hit tint", Color) = (1,1,1,1)
        _NightmareFrame ("Atlas frame UV bounds", Vector) = (0,0,1,1)
        _NightmareStyle ("Role", Float) = 0
        _NightmareFacing ("0 forward, -1/1 in profile, 2 away", Float) = 0
        _NightmarePixelLab ("Track the face in the atlas", Float) = 0
        _NightmareShot ("Preserve baked muzzle flash", Float) = 0
        [HideInInspector] _SrcBlend ("Source Blend", Float) = 1
        [HideInInspector] _DstBlend ("Destination Blend", Float) = 0
        [HideInInspector] _ZWrite ("Depth Write", Float) = 1
        [HideInInspector] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_TexelSize;
                float4 _BaseColor;
                float4 _NightmareFrame;
                float _NightmareStyle;
                float _NightmareFacing;
                float _NightmarePixelLab;
                float _NightmareShot;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float fog : TEXCOORD1;
                float2 face : TEXCOORD2;
            };

            float2 FrameUV(float2 withinFrame)
            {
                float2 inset = .5 * _BaseMap_TexelSize.xy;
                return clamp(lerp(_NightmareFrame.xy, _NightmareFrame.zw, withinFrame),
                    _NightmareFrame.xy + inset, _NightmareFrame.zw - inset);
            }

            // Four vertices evaluate the same frame. Read just its upper third, from
            // the highest row down, so clothing and low hands cannot become eye marks.
            float2 FindFace()
            {
                float2 weightedFace = 0;
                float faceWeight = 0;
                float headTop = 0;
                float highestFace = 0;
                [loop] for (int row = 0; row < 12; row++)
                {
                    float y = .94 - row * .031;
                    if (highestFace > 0 && highestFace - y > .08) break;
                    float centralAlpha = 0;
                    [loop] for (int col = 0; col < 11; col++)
                    {
                        float x = .25 + col * .05;
                        float4 source = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, FrameUV(float2(x,y)), 0);
                        if (source.a < .5) continue;
                        if (col >= 3 && col <= 7) centralAlpha += 1;
                        // Warm source pixels locate the face. The rendered body never uses their color.
                        if (source.r < .19 || source.r - source.g < .018 ||
                            source.g - source.b < .012 || source.b < source.r * .19) continue;
                        highestFace = max(highestFace, y);
                        float weight = 1 - abs(x - .5) * 1.9;
                        faceWeight += weight;
                        weightedFace += float2(x,y) * weight;
                    }
                    if (headTop == 0 && centralAlpha >= 3) headTop = y;
                }
                if (faceWeight > 0) return weightedFace / faceWeight + float2(0,.008);
                return float2(.5, headTop > 0 ? headTop - .085 : 0);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                o.face = float2(.51,.875);
                if (_NightmareFacing > 1.5 || _NightmareStyle == 5) o.face.y = 0;
                else if (_NightmarePixelLab > .5) o.face = FindFace();
                return o;
            }

            // The rim is drawn inside the original cutout and cannot bleed into adjacent atlas frames.
            float AlphaAt(float2 uv)
            {
                if (any(uv < _NightmareFrame.xy) || any(uv >= _NightmareFrame.zw)) return 0;
                return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a;
            }

            half3 Palette(float3 displayRGB)
            {
                #if defined(UNITY_COLORSPACE_GAMMA)
                    return displayRGB;
                #else
                    return SRGBToLinear(displayRGB);
                #endif
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = clamp(i.uv, FrameUV(float2(0,0)), FrameUV(float2(1,1)));
                half4 source = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
                clip(source.a - .5);
                float2 frameUV = (uv - _NightmareFrame.xy) / (_NightmareFrame.zw - _NightmareFrame.xy);
                bool boss = _NightmareStyle == 4;
                bool weapon = _NightmareStyle == 5;
                bool drawnShooterWeapon = _NightmarePixelLab < .5 && _NightmareStyle == 1 &&
                    frameUV.x >= .67 && frameUV.y > .50 && frameUV.y < .62 && source.b - source.r > .19;
                float radius = _NightmarePixelLab > .5 || weapon ? 2 : 1;
                float2 edgeOffset = _BaseMap_TexelSize.xy * radius;
                float neighborAlpha = min(
                    min(AlphaAt(uv + float2(edgeOffset.x,0)), AlphaAt(uv - float2(edgeOffset.x,0))),
                    min(AlphaAt(uv + float2(0,edgeOffset.y)), AlphaAt(uv - float2(0,edgeOffset.y))));
                float rim = 1 - step(.5, neighborAlpha);

                // A flat, near-black body suppresses uniforms and faces. Retain some
                // source value contrast on held objects so swings and casts still read.
                float grain = frac(dot(floor(uv * _BaseMap_TexelSize.zw), float2(.75487766,.56984029)));
                float3 fill = boss ? float3(.065,.035,.092) : float3(.034,.042,.057);
                fill += (.024 * frameUV.y + .014 * grain) * float3(.75,.9,1);
                if (!weapon && grain > .975 && abs(frameUV.x - .45) < .1 && abs(frameUV.y - .53) < .14)
                    fill += float3(.033,.041,.054);
                if (weapon || drawnShooterWeapon)
                    fill = lerp(float3(.096,.110,.142),float3(.27,.32,.40),
                        sqrt(saturate(dot(source.rgb, float3(.2126,.7152,.0722)))));

                float3 edge = boss ? float3(.54,.30,.72) : float3(.28,.34,.43);
                if (weapon) edge = float3(.35,.41,.50);
                float side = lerp(.74,1,saturate(frameUV.x + frameUV.y * .5));
                half3 color = lerp(Palette(fill), Palette(edge * side), rim);

                if (i.face.y > 0)
                {
                    bool profile = abs(_NightmareFacing) > .5;
                    float separation = _NightmarePixelLab > .5 ? .024 : .08;
                    float dx = frameUV.x - i.face.x;
                    float eyeX = profile ? abs(dx - _NightmareFacing * separation) : abs(abs(dx) - separation);
                    float eyeWidth = _NightmarePixelLab > .5 ? .018 : .026;
                    float eyeHeight = _NightmarePixelLab > .5 ? .012 : .016;
                    float eyes = step(eyeX,eyeWidth) * step(abs(frameUV.y - i.face.y),eyeHeight);
                    float3 iris = float3(.89,.92,1);
                    if (_NightmareStyle == 0 || _NightmareStyle == 2) iris = float3(1,.72,.74);
                    if (_NightmareStyle == 3 || boss) iris = float3(.90,.76,1);
                    color = lerp(color,Palette(iris),eyes);
                }

                // Use the existing school lighting tint, with a floor on the dark palette.
                // The source tint also carries the existing hit or blink flash.
                half3 lightTint = max(_BaseColor.rgb, .62h);
                float hit = saturate((_BaseColor.r - _BaseColor.g) * 3);
                half3 reaction = Palette(boss ? float3(.88,.53,1) : float3(1,.63,.68));
                color = lerp(color * lightTint, reaction, hit * lerp(.33,.68,rim));
                // The procedural Boss's retreat brow is an existing phase cue.
                if (boss && _NightmarePixelLab < .5 && frameUV.y > .865 && frameUV.y < .93 &&
                    source.r > .65 && source.b - source.r > .06)
                    color = lerp(color, Palette(float3(.60,.39,.78)), .65);
                if (_NightmareShot > .5 && frameUV.x > .77 && frameUV.y > .49 &&
                    source.r > .8 && source.r - source.b > .23)
                    color = source.rgb;
                return half4(MixFog(color,i.fog), source.a * _BaseColor.a);
            }
            ENDHLSL
        }
    }
}

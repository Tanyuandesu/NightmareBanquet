Shader "Hell/SchoolDynamic"
{
 Properties { _Strength ("Strength", Float)=0 _Progress ("Progress", Float)=0 _Kind ("Kind", Float)=0 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" "RenderType"="Transparent" }
  Pass
  {
   Tags { "LightMode"="SRPDefaultUnlit" }
   Blend DstColor Zero
   ZWrite Off
   ZTest LEqual
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float _Strength, _Progress, _Kind;
   CBUFFER_END
   struct In {float4 position:POSITION;float2 uv:TEXCOORD0;};
   struct Out {float4 position:SV_POSITION;float2 uv:TEXCOORD0;};
   Out vert(In v){Out o;o.position=TransformObjectToHClip(v.position.xyz);o.uv=v.uv;return o;}
   half4 frag(Out i):SV_Target
   {
    // Tube UVs are negative, ceiling uses [0,1], shadow band travels inside its reserved wall envelope.
    float tube=step(i.uv.x,-.1);
    float ceiling=pow(saturate(1-length((i.uv-.5)*2)),2);
    float band=1-smoothstep(.025,.115,abs(i.uv.x-lerp(.13,.87,_Progress)));
    band*=smoothstep(0,.2,i.uv.y)*(1-smoothstep(.8,1,i.uv.y));
    float dim=_Kind<.5?lerp(.055*ceiling,.22,tube):.105*band;
    return half4((1-dim*_Strength).xxx,1);
   }
   ENDHLSL
  }
 }
 Fallback Off
}

Shader "Hell/SchoolProps"
{
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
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
   struct In {float4 position:POSITION;float3 normal:NORMAL;half4 color:COLOR;};
   struct Out {float4 position:SV_POSITION;half4 color:COLOR;half fog:TEXCOORD0;};
   Out vert(In v){Out o;o.position=TransformObjectToHClip(v.position.xyz);
    float3 n=TransformObjectToWorldNormal(v.normal);
    o.color=half4(v.color.rgb*(.86+.10*n.y-.04*n.x),1);
    o.fog=ComputeFogFactor(o.position.z);return o;}
   half4 frag(Out i):SV_Target{return half4(MixFog(i.color.rgb,i.fog),1);}
   ENDHLSL
  }
 }
 Fallback Off
}

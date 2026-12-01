Shader "Hell/BossAnomaly"
{
    Properties
    {
        _MainTex ("Body alpha", 2D) = "white" {}
        _Tint ("Tint", Color) = (0.3,0.1,0.5,0.6)
        _FrameRect ("Atlas cell", Vector) = (0,0,1,1)
        _CellPixels ("Cell pixels", Vector) = (124,124,0,0)
        _OutlinePx ("Outline pixels", Float) = 1.5
        _Mode ("0 outline, 1 echo, 2 mesh", Float) = 0
        _FlipX ("Source quad handedness", Float) = 1
        _Gap ("Temporary ring gap", Float) = -1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Tint, _FrameRect, _CellPixels;
            float _OutlinePx, _Mode, _FlipX, _Gap;
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct Varying { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
            Varying vert(Input v)
            {
                Varying o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; return o;
            }
            float Alpha(float2 cellUV)
            {
                // Samples outside THIS cell are transparent, never neighbors.
                if(any(cellUV<0) || any(cellUV>1)) return 0;
                float2 inset=0.5/_CellPixels.xy;
                float2 uv=lerp(_FrameRect.xy,_FrameRect.zw,clamp(cellUV,inset,1-inset));
                return step(0.5,tex2D(_MainTex,uv).a);
            }
            float4 frag(Varying i):SV_Target
            {
                if(_Mode>1.5)
                {
                    if(_Gap>=0 && abs(i.uv.x-_Gap)<0.035) discard;
                    return _Tint;
                }
                float2 uv=i.uv; if(_FlipX>0.5) uv.x=1-uv.x;
                float center=Alpha(uv), a=center;
                if(_Mode<0.5)
                {
                    float2 d=_OutlinePx/_CellPixels.xy;
                    a=max(max(Alpha(uv+float2(d.x,0)),Alpha(uv-float2(d.x,0))),
                          max(Alpha(uv+float2(0,d.y)),Alpha(uv-float2(0,d.y))));
                    a=max(a,max(max(Alpha(uv+d),Alpha(uv-d)),
                        max(Alpha(uv+float2(d.x,-d.y)),Alpha(uv+float2(-d.x,d.y)))));
                    a*=1-center;
                }
                clip(a-0.01);
                return float4(_Tint.rgb,_Tint.a*a);
            }
            ENDHLSL
        }
    }
}

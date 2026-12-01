#ifndef HELL_SCHOOL_LIGHTING
#define HELL_SCHOOL_LIGHTING
TEXTURE2D(_HellLightField); SAMPLER(sampler_HellLightField);
TEXTURE2D(_HellDynamicField); SAMPLER(sampler_HellDynamicField);
float4 _HellLightBounds, _HellDynamicBounds, _HellLightingParams;
float _HellLightingEnabled, _HellLightingChannel, _HellLampDim;
float4 HellField(float3 world, float4 bounds, bool dynamicField)
{
    float2 grid=float2(world.x,-world.z)-bounds.xy;
    if(any(grid<0) || any(grid>=bounds.z))return 0;
    float2 cell=floor(grid);
    // Keep filtering within one walkable cell, so a bilinear footprint cannot cross an opaque wall.
    float2 texel=cell*2+clamp(frac(grid)*2,.5,1.5);
    float2 uv=texel/bounds.w;
    if(dynamicField)return SAMPLE_TEXTURE2D(_HellDynamicField,sampler_HellDynamicField,uv);
    return SAMPLE_TEXTURE2D(_HellLightField,sampler_HellLightField,uv);
}
float HellChannel(float4 fieldValue)
{
    return _HellLightingChannel < 0.5 ? fieldValue.r : (_HellLightingChannel < 1.5 ? fieldValue.g : fieldValue.b);
}
float HellSchoolLight(float3 world,float3 normal)
{
    if(_HellLightingEnabled<.5)return 1;
    float3 sampleWorldPos=world+normal*.025;
    float4 field=HellField(sampleWorldPos,_HellLightBounds,false);
    float irradiance=HellChannel(field)*8;
    if(_HellLampDim>0)irradiance-=HellChannel(HellField(sampleWorldPos,_HellDynamicBounds,true))*8*_HellLampDim;
    float nearFloor=1-smoothstep(.06,.35,world.y);
    float ao=field.a*lerp(.55,1,nearFloor);
    float orientation=normal.y>.5?1:normal.y<-.5?.78:.90;
    return (_HellLightingParams.x+_HellLightingParams.y*(1.4*(1-exp(-max(0,irradiance)*1.2)))*orientation)*
        (1-_HellLightingParams.z*ao);
}
#endif

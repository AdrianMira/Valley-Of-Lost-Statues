#ifndef GET_MAIN_LIGHT_SHADOW_INCLUDED
#define GET_MAIN_LIGHT_SHADOW_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

void GetMainLightShadow_float(float3 WorldPos, out float Shadow)
{
    float4 shadowCoord = TransformWorldToShadowCoord(WorldPos);
    Light mainLight = GetMainLight(shadowCoord);
    Shadow = mainLight.shadowAttenuation;
}

#endif


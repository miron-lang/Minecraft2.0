#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

float3 BlockShadowBias(float3 positionWS, float3 normalWS, float3 lightDirection)
{
    float normalScale = 1.0 - saturate(dot(lightDirection, normalWS));
    float2 bias = clamp(_ShadowBias.xy, -0.00390625, 0.00390625);// Смещение меньше пикселя блока
    return positionWS + lightDirection * bias.x + normalWS * (normalScale * bias.y);
}

#define ApplyShadowBias BlockShadowBias
#include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
#undef ApplyShadowBias

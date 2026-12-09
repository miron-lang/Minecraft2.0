#ifndef CLOUD_SHADOWS_INCLUDED
#define CLOUD_SHADOWS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

TEXTURE2D_ARRAY(_CloudShadowLayers);
float4 _CloudShadowSettings;// Макс толщина, размер пикселя, сила тени, слои
float4 _CloudShadowMapSize;
float4 _CloudLayerHeights[5];
float4 _CloudLayerOffsets[5];
float4 _CloudLightDirection;

half CloudRayCoverage(float2 startPoint, float2 endPoint, int layer, float startHeight, float endHeight)
{
    float pixelSize = max(1, _CloudShadowSettings.y);
    float2 start = startPoint / pixelSize;
    float2 end = endPoint / pixelSize;
    float2 ray = end - start;
    float2 cell = floor(start);
    float2 cellStep = sign(ray);
    float2 crossingStep = 1.0 / max(abs(ray), 1e-20);
    float2 boundaryDistance = lerp(frac(start), 1.0 - frac(start), step(0, ray));
    float2 nextCrossing = boundaryDistance * crossingStep;
    float2 endCell = floor(end);
    int cells = 1 + (int)(abs(endCell.x - cell.x) + abs(endCell.y - cell.y));
    float cellEntry = 0;
    [loop]
    for (int i = 0; i < cells; i++)
    {
        float2 uv = (cell + 0.5) * _CloudShadowMapSize.zw;
        float4 cloud = SAMPLE_TEXTURE2D_ARRAY_LOD(_CloudShadowLayers, sampler_PointRepeat, uv, layer, 0);
        if (cloud.a > 0.5 && lerp(startHeight, endHeight, cellEntry) <= cloud.r) return 1;
        if (nextCrossing.x <= nextCrossing.y)
        {
            cellEntry = saturate(nextCrossing.x);
            cell.x += cellStep.x;
            nextCrossing.x += crossingStep.x;
        }
        else
        {
            cellEntry = saturate(nextCrossing.y);
            cell.y += cellStep.y;
            nextCrossing.y += crossingStep.y;
        }
    }
    return 0;
}

half CloudShadow(float3 positionWS)
{
    float3 sunDirection = _CloudLightDirection.w > 0 ? _CloudLightDirection.xyz : _MainLightPosition.xyz;
    if (_CloudShadowSettings.z <= 0 || sunDirection.y <= 0.02) return 1;
    half coverage = 0;
    [loop]
    for (int layer = 0; layer < 5; layer++)
    {
        float bottom = _CloudLayerHeights[layer].x;
        float top = bottom + _CloudLayerHeights[layer].y;
        if (_CloudLayerHeights[layer].w <= 0 || positionWS.y >= top) continue;
        float startDistance = max(0, (bottom - positionWS.y) / sunDirection.y);
        float endDistance = (top - positionWS.y) / sunDirection.y;
        float2 startPoint = positionWS.xz + sunDirection.xz * startDistance - _CloudLayerOffsets[layer].xy;
        float2 endPoint = positionWS.xz + sunDirection.xz * endDistance - _CloudLayerOffsets[layer].xy;
        coverage = max(coverage, CloudRayCoverage(startPoint, endPoint, layer, max(0, positionWS.y - bottom), top - bottom));
        if (coverage >= 0.999h) break;
    }

    half daylight = smoothstep(0.02, 0.12, sunDirection.y);
    return 1.0h - coverage * _CloudShadowSettings.z * daylight;// Облачные тени светлее обычных
}

half MainLightCloudShadow(float4 shadowCoord, float3 positionWS, half4 shadowMask, half4 occlusionProbeChannels)
{
#if defined(_RECEIVE_SHADOWS_OFF)
    return 1;
#else
    half4 shadowParams = GetMainLightShadowParams();
    half visible = 1;
    half fade = 1;
#if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    if (!(BEYOND_SHADOW_FAR(shadowCoord)))
    {
        float depth = SAMPLE_TEXTURE2D_LOD(_MainLightShadowmapTexture, sampler_PointClamp, shadowCoord.xy, 0).r;
#if UNITY_REVERSED_Z
        visible = step(depth, shadowCoord.z);
#else
        visible = step(shadowCoord.z, depth);
#endif
        fade = GetMainLightShadowFade(positionWS);
    }
#endif
    half realtimeShadow = lerp(1, visible, shadowParams.x);
#if defined(CALCULATE_BAKED_SHADOWS)
    half bakedShadow = BakedShadow(shadowMask, occlusionProbeChannels, shadowParams);
#else
    half bakedShadow = 1;
#endif
    half blockShadow = MixRealtimeAndBakedShadows(realtimeShadow, bakedShadow, fade);
    if (visible < 0.5h || fade >= 1) return blockShadow;// За блоком нет прямого света от солнца
    return min(blockShadow, lerp(CloudShadow(positionWS), 1, fade));
#endif
}

#endif

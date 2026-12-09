#ifndef PIXEL_BLOCK_FORWARD_PASS_INCLUDED
#define PIXEL_BLOCK_FORWARD_PASS_INCLUDED

#include "CloudShadows.hlsl"
#define MainLightShadow MainLightCloudShadow
#include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
#undef MainLightShadow

float3 BlockPixelPosition(float3 positionWS, float2 uv)
{
    float3 positionDx = ddx(positionWS);
    float3 positionDy = ddy(positionWS);
    float2 uvDx = ddx(uv);
    float2 uvDy = ddy(uv);
    float determinant = uvDx.x * uvDy.y - uvDx.y * uvDy.x;
    if (abs(determinant) < 1e-20) return positionWS;

    float3 positionU = (positionDx * uvDy.y - positionDy * uvDx.y) / determinant;
    float3 positionV = (positionDy * uvDx.x - positionDx * uvDy.x) / determinant;
    float2 shadowGrid = max(1.0, round(float2(length(positionU), length(positionV)) * 16.0));// 16 пикселей на сторону блока
    float2 pixelUV = (floor(uv * shadowGrid) + 0.5) / shadowGrid;
    float2 offset = pixelUV - uv;
    return positionWS + positionU * offset.x + positionV * offset.y;// Центр квадрата тени на блоке
}

void PixelBlockFragment(
    Varyings input
    , out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

#if defined(_PARALLAXMAP)
#if defined(REQUIRES_TANGENT_SPACE_VIEW_DIR_INTERPOLATOR)
    half3 viewDirTS = input.viewDirTS;
#else
    half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
    half3 viewDirTS = GetViewDirectionTangentSpace(input.tangentWS, input.normalWS, viewDirWS);
#endif
    ApplyPerPixelDisplacement(viewDirTS, input.uv);
#endif

    float3 pixelPosition = BlockPixelPosition(input.positionWS, input.uv);
    SurfaceData surfaceData;
    InitializeStandardLitSurfaceData(input.uv, surfaceData);

#ifdef LOD_FADE_CROSSFADE
    LODFadeCrossFade(input.positionCS);
#endif

    InputData inputData;
    InitializeInputData(input, surfaceData.normalTS, inputData);
    SETUP_DEBUG_TEXTURE_DATA(inputData, UNDO_TRANSFORM_TEX(input.uv, _BaseMap));

#if defined(_DBUFFER)
    ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);
#endif

    InitializeBakedGIData(input, inputData);

#if !defined(LIGHTMAP_ON) && !defined(DYNAMICLIGHTMAP_ON) && !defined(PROBE_VOLUMES_L1) && !defined(PROBE_VOLUMES_L2)
    half probeLight = dot(abs(unity_SHAr) + abs(unity_SHAg) + abs(unity_SHAb), half4(1, 1, 1, 1));
    if (probeLight < 0.00001h)// Если освещение неба ещё не рассчитано
    {
        half3 verticalAmbient = inputData.normalWS.y >= 0 ? unity_AmbientSky.rgb : unity_AmbientGround.rgb;
        inputData.bakedGI = lerp(unity_AmbientEquator.rgb, verticalAmbient, abs(inputData.normalWS.y));// Берём цвета освещения сцены
    }
#endif

    half side = 1.0h - saturate(abs(inputData.normalWS.y));
    inputData.bakedGI *= 1.0h + side;// Бока светлее в два раза по свету неба

    inputData.positionWS = pixelPosition;
#if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    inputData.shadowCoord = TransformWorldToShadowCoord(pixelPosition);
    uint cascade = 0;
#if defined(_MAIN_LIGHT_SHADOWS_CASCADE)
    cascade = ComputeCascadeIndex(pixelPosition);
#endif
    float3 shadowDx = mul((float3x3)_MainLightWorldToShadow[cascade], ddx(input.positionWS));
    float3 shadowDy = mul((float3x3)_MainLightWorldToShadow[cascade], ddy(input.positionWS));
    float shadowDeterminant = shadowDx.x * shadowDy.y - shadowDx.y * shadowDy.x;
    if (abs(shadowDeterminant) > 1e-20)
    {
        float2 depthGradient = float2(shadowDx.z * shadowDy.y - shadowDy.z * shadowDx.y,
            shadowDy.z * shadowDx.x - shadowDx.z * shadowDy.x) / shadowDeterminant;
        float2 sampleUV = (floor(inputData.shadowCoord.xy * _MainLightShadowmapSize.zw) + 0.5) * _MainLightShadowmapSize.xy;
        inputData.shadowCoord.z += dot(depthGradient, sampleUV - inputData.shadowCoord.xy);// Глубина от той же точки грани
        inputData.shadowCoord.xy = sampleUV;
    }
#endif

#if defined(_SCREEN_SPACE_OCCLUSION)
    float2 pixelScreenUV = ComputeNormalizedDeviceCoordinates(pixelPosition, GetWorldToHClipMatrix());
    TransformNormalizedScreenUV(pixelScreenUV);
    inputData.normalizedScreenSpaceUV = saturate(pixelScreenUV);// Затенение в углах тоже по пикселям
#endif

    half4 color = UniversalFragmentPBR(inputData, surfaceData);
    color.rgb = MixFog(color.rgb, inputData.fogCoord);
    color.a = OutputAlpha(color.a, IsSurfaceTypeTransparent(_Surface));
    outColor = color;

#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}

#endif

Shader "Minecraft/Sky"
{
    Properties
    {
        [NoScaleOffset] _SunTex("Sun", 2D) = "black" {}
        [NoScaleOffset] _MoonTex("Moon", 2D) = "black" {}
        [NoScaleOffset] _MoonPhase0("Full moon", 2D) = "black" {}
        [NoScaleOffset] _MoonPhase1("Waning gibbous", 2D) = "black" {}
        [NoScaleOffset] _MoonPhase2("Third quarter", 2D) = "black" {}
        [NoScaleOffset] _MoonPhase3("Waning crescent", 2D) = "black" {}
        [NoScaleOffset] _MoonPhase4("New moon", 2D) = "black" {}
        [NoScaleOffset] _MoonPhase5("Waxing crescent", 2D) = "black" {}
        [NoScaleOffset] _MoonPhase6("First quarter", 2D) = "black" {}
        [NoScaleOffset] _MoonPhase7("Waxing gibbous", 2D) = "black" {}
        _SunSize("Sun size", Range(0.05, 0.8)) = 0.5
        _MoonSize("Moon size", Range(0.05, 0.8)) = 0.5
        _Daylight("Daylight", Range(0, 1)) = 1
        _SunDirection("Sun direction", Vector) = (0, 1, 0, 0)
        _SkyRight("Sky right", Vector) = (1, 0, 0, 0)
        _SkyUp("Sky up", Vector) = (0, 0, 1, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SkyVertex
            #pragma fragment SkyFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/GlobalSamplers.hlsl"

            TEXTURE2D(_SunTex);
            TEXTURE2D(_MoonTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _SunDirection;
                float4 _SkyRight;
                float4 _SkyUp;
                float _SunSize;
                float _MoonSize;
                float _Daylight;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };

            Varyings SkyVertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = TransformObjectToWorldDir(input.positionOS.xyz);
                return output;
            }

            float StarHash(float2 cell, float face)
            {
                float3 p = frac(float3(cell, face) * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Stars(float3 direction)
            {
                float3 axis = abs(direction);
                float2 uv;
                float face;
                if (axis.x > axis.y && axis.x > axis.z) { uv = direction.yz / axis.x; face = direction.x > 0 ? 1 : 2; }
                else if (axis.y > axis.z) { uv = direction.xz / axis.y; face = direction.y > 0 ? 3 : 4; }
                else { uv = direction.xy / axis.z; face = direction.z > 0 ? 5 : 6; }
                float2 grid = (uv * 0.5 + 0.5) * 180.0;
                float hash = StarHash(floor(grid), face);
                float2 center = abs(frac(grid) - 0.5);
                return step(0.994, hash) * step(max(center.x, center.y), 0.12) * lerp(0.4, 1.0, frac(hash * 97));
            }

            half4 SkyFragment(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float3 sun = normalize(_SunDirection.xyz);
                float elevation = pow(saturate(direction.y), 0.45);
                half3 daySky = lerp(half3(0.37, 0.55, 0.87), half3(0.13, 0.31, 0.74), elevation);
                half3 nightSky = lerp(half3(0.003, 0.004, 0.009), half3(0.001, 0.002, 0.006), elevation);
                half3 color = lerp(nightSky, daySky, _Daylight);
                float sunset = exp(-abs(sun.y) * 15) * exp(-abs(direction.y) * 6) * pow(saturate(dot(direction, sun)), 4);
                color += half3(0.65, 0.14, 0.025) * sunset;

                float3 starDirection = float3(dot(direction, _SkyRight.xyz), dot(direction, _SkyUp.xyz), dot(direction, sun));
                color += Stars(starDirection) * (1.0 - _Daylight) * smoothstep(-0.05, 0.15, direction.y);

                float sunFacing = dot(direction, sun);
                float2 sunUV = float2(dot(direction, _SkyRight.xyz), dot(direction, _SkyUp.xyz)) / (max(0.001, sunFacing) * _SunSize) + 0.5;
                if (sunFacing > 0 && all(sunUV >= 0) && all(sunUV <= 1))
                    color += SAMPLE_TEXTURE2D(_SunTex, sampler_PointClamp, sunUV).rgb;// Чёрный фон картинки не рисуем

                float moonFacing = -sunFacing;
                float2 moonUV = float2(-dot(direction, _SkyRight.xyz), dot(direction, _SkyUp.xyz)) / (max(0.001, moonFacing) * _MoonSize) + 0.5;
                if (moonFacing > 0 && all(moonUV >= 0) && all(moonUV <= 1))
                    color += SAMPLE_TEXTURE2D(_MoonTex, sampler_PointClamp, moonUV).rgb;

                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}

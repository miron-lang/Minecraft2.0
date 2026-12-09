Shader "Minecraft/Clouds"
{
    Properties
    {
        _BaseColor("Color", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "Clouds"
            Tags { "LightMode" = "UniversalForwardOnly" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex CloudVertex
            #pragma fragment CloudFragment
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            float4 _SkyTime;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
                half fog : TEXCOORD1;
            };

            Varyings CloudVertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 CloudFragment(Varyings input) : SV_Target
            {
                Light sun = GetMainLight();
                half3 normal = normalize(input.normalWS);
                half daylight = _SkyTime.w > 0 ? _SkyTime.x : saturate(sun.direction.y * 3.0h + 0.15h);
                half side = 1.0h - abs(normal.y);
                half ambient = 0.55h + 0.2h * saturate(normal.y) + 0.08h * side;
                half diffuse = 0.25h * saturate(dot(normal, sun.direction));
                half3 sunColor = sun.color / max(1.0h, max(sun.color.r, max(sun.color.g, sun.color.b)));
                half3 lightColor = lerp(half3(0.07h, 0.09h, 0.14h), (ambient + diffuse) * sunColor, daylight);
                half3 color = MixFog(_BaseColor.rgb * lightColor, input.fog);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}

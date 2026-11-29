Shader "Kavkaz Epos/Water/Mountain River"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.16, 0.32, 0.29, 0.35)
        _DeepColor ("Deep Color", Color) = (0.025, 0.09, 0.085, 0.92)
        _DepthDistance ("Depth Color Distance (Metres)", Range(0.01, 10)) = 2
        _UnderwaterDarkness ("Underwater Darkness", Range(0, 0.95)) = 0.6
        _UnderwaterFadeDistance ("Underwater Fade Distance (Metres)", Range(0.01, 10)) = 0.75
        _UnderwaterBlurRadius ("Underwater Blur Radius (Opaque Texture Pixels)", Range(0, 4)) = 0.75
        _UnderwaterBlurStrength ("Underwater Blur Strength", Range(0, 1)) = 0.65
        _FlowSpeed ("Flow Speed (Metres / Second)", Range(-10, 10)) = 2
        _FlowBlendDistance ("Flow Blend Distance (Metres)", Range(0.1, 10)) = 1.5
        _WaveLength ("Ripple Length (Metres)", Range(0.05, 10)) = 0.8
        _WaveStrength ("Ripple Strength", Range(0, 1)) = 0.18
        _CrossRipple ("Secondary Ripple Direction And Scale", Vector) = (0.8, 0.6, 1.7, 0.5)
        [NoScaleOffset] [Normal] _NormalMap ("Ripple Normal Map (Optional)", 2D) = "bump" {}
        _NormalTiling ("Normal Tiling (Per Metre)", Float) = 0.7
        _NormalStrength ("Normal Strength", Range(0, 2)) = 0.5
        _Smoothness ("Smoothness", Range(0, 1)) = 0.85
        _SpecularStrength ("Specular Strength", Range(0, 2)) = 0.8
        _ReflectionStrength ("Reflection Strength", Range(0, 1)) = 0.4
        [Toggle(_RIVER_REFLECTION_CUBEMAP)] _UseReflectionCubemap ("Use Reflection Cubemap", Float) = 0
        [NoScaleOffset] _ReflectionCubemap ("Reflection Cubemap", Cube) = "" {}
        _FoamColor ("Foam Color", Color) = (0.74, 0.79, 0.72, 0.95)
        [NoScaleOffset] _FoamMap ("Foam Mask (White = Foam)", 2D) = "white" {}
        _FoamTiling ("Foam Tiling (Per Metre)", Float) = 0.7
        _FoamThreshold ("Foam Mask Threshold", Range(0, 1)) = 0.4
        _FoamSoftness ("Foam Mask Softness", Range(0.01, 1)) = 0.15
        _ContactFoamDistance ("Contact Foam Distance (Metres)", Range(0.01, 2)) = 0.4
        _ContactFoamStrength ("Contact Foam Strength", Range(0, 1)) = 0.8
        _ContactFoamTextureInfluence ("Contact Foam Texture Influence", Range(0, 1)) = 0.5
        _ContactFoamEdgeFade ("Contact Foam Edge Fade (Metres)", Range(0.001, 0.5)) = 0.025
        _SurfaceFoam ("Surface Foam Coverage", Range(0, 1)) = 0.16
        _EdgeFade ("Intersection Fade Distance (Metres)", Range(0.01, 2)) = 0.15
        [Toggle(_RIVER_DEPTH)] _UseDepth ("Use Camera Depth Texture", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Name "MountainRiver"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend One OneMinusSrcAlpha, SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _RIVER_DEPTH
            #pragma shader_feature_local_fragment _RIVER_REFLECTION_CUBEMAP
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing

            #define _SURFACE_TYPE_TRANSPARENT 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
            TEXTURE2D(_FoamMap); SAMPLER(sampler_FoamMap);
            TEXTURECUBE(_ReflectionCubemap); SAMPLER(sampler_ReflectionCubemap);

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor, _DeepColor, _FoamColor;
                half4 _ReflectionCubemap_HDR;
                float4 _CrossRipple;
                float _DepthDistance, _FlowSpeed, _FlowBlendDistance, _WaveLength, _WaveStrength;
                float _UnderwaterDarkness, _UnderwaterFadeDistance, _UnderwaterBlurRadius, _UnderwaterBlurStrength;
                float _NormalTiling, _NormalStrength, _Smoothness, _SpecularStrength;
                float _ReflectionStrength, _FoamTiling, _FoamThreshold, _FoamSoftness;
                float _ContactFoamDistance, _ContactFoamStrength, _SurfaceFoam, _EdgeFade, _UseDepth;
                float _ContactFoamTextureInfluence, _ContactFoamEdgeFade;
                float _UseReflectionCubemap;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 tangentWS : TEXCOORD2;
                half fog : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normal = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = normal.normalWS;
                // Длина касательной хранит замедление потока в области разветвления.
                output.tangentWS = half4(normal.tangentWS * length(input.tangentOS.xyz), input.tangentOS.w * GetOddNegativeScale());
                output.fog = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            void AccumulateUnderwaterColor(float2 uv, float surfaceEyeDepth, inout half3 color, inout half weight)
            {
                float rawDepth = SampleSceneDepth(uv);
                float eyeDepth = unity_OrthoParams.w > 0.5
                    ? LinearDepthToEyeDepth(rawDepth) : LinearEyeDepth(rawDepth, _ZBufferParams);
                // Исключаем из размытия объекты перед поверхностью воды, чтобы не растягивать берег в воду.
                half tapWeight = step(surfaceEyeDepth, eyeDepth);
                #if UNITY_REVERSED_Z
                    tapWeight *= step(0.000001, rawDepth);
                #else
                    tapWeight *= step(rawDepth, 0.999999);
                #endif
                color += SampleSceneColor(uv) * tapWeight;
                weight += tapWeight;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 baseNormal = normalize(input.normalWS);
                // Не нормализуем поток: встречные направления плавно замедляются, а не переключаются скачком.
                float2 flowDirection = cross(baseNormal, input.tangentWS.xyz).xz * input.tangentWS.w;
                float flowDistance = max(_FlowBlendDistance, 0.1);
                float phaseA = frac(_Time.y * _FlowSpeed / flowDistance + 0.5);
                float phaseB = frac(phaseA + 0.5);
                half blendA = 1 - abs(phaseA * 2 - 1);
                // Общая проекция не растягивается на границах треугольников широкой реки.
                float2 flowUVA = input.positionWS.xz - flowDirection * ((phaseA - 0.5) * flowDistance);
                float2 flowUVB = input.positionWS.xz - flowDirection * ((phaseB - 0.5) * flowDistance);
                float2 waveUVA = flowUVA * (TWO_PI / max(_WaveLength, 0.001));
                float2 waveUVB = flowUVB * (TWO_PI / max(_WaveLength, 0.001));
                float2 secondaryDirection = _CrossRipple.xy;
                float2 slopeA = float2(0, cos(waveUVA.y))
                    + secondaryDirection * cos(dot(waveUVA, secondaryDirection) * _CrossRipple.z) * _CrossRipple.w;
                float2 slopeB = float2(0, cos(waveUVB.y))
                    + secondaryDirection * cos(dot(waveUVB, secondaryDirection) * _CrossRipple.z) * _CrossRipple.w;
                float2 slope = lerp(slopeB, slopeA, blendA);
                half4 normalA = SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, flowUVA * max(_NormalTiling, 0.001));
                half4 normalB = SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, flowUVB * max(_NormalTiling, 0.001));
                half3 normalTS = UnpackNormalScale(lerp(normalB, normalA, blendA), _NormalStrength);
                normalTS = normalize(half3(normalTS.xy - slope * _WaveStrength, normalTS.z));
                // Базис нормалей соответствует мировой проекции текстур, а не старой развёртке ленты.
                half3 textureRight = normalize(cross(baseNormal, half3(0, 0, 1)));
                half3 textureForward = cross(textureRight, baseNormal);
                half3 normalWS = normalize(textureRight * normalTS.x + textureForward * normalTS.y + baseNormal * normalTS.z);

                float thickness = _DepthDistance;
                float edgeFade = 1;
                float contactFoam = 0;
                float contactEdgeFade = 1;
                float underwaterFade = 0;
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                #if defined(_RIVER_DEPTH)
                    float rawDepth = SampleSceneDepth(screenUV);
                    #if UNITY_REVERSED_Z
                        bool hasGround = rawDepth > 0.000001;
                        float deviceDepth = rawDepth;
                    #else
                        bool hasGround = rawDepth < 0.999999;
                        float deviceDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, rawDepth);
                    #endif
                    if (hasGround)
                    {
                        float3 groundWS = ComputeWorldSpacePosition(screenUV, deviceDepth, UNITY_MATRIX_I_VP);
                        thickness = max(0, dot(input.positionWS - groundWS, baseNormal));
                        edgeFade = saturate(thickness / max(_EdgeFade, 0.001));
                        contactFoam = (1 - smoothstep(0, max(_ContactFoamDistance, 0.001), thickness)) * _ContactFoamStrength;
                        contactEdgeFade = saturate(thickness / max(_ContactFoamEdgeFade, 0.001));
                        underwaterFade = 1 - exp2(-thickness / max(_UnderwaterFadeDistance, 0.001));
                    }
                #endif

                half4 water = lerp(_ShallowColor, _DeepColor, saturate(thickness / max(_DepthDistance, 0.001)));
                half foamMaskA = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, flowUVA * max(_FoamTiling, 0.001)).r;
                half foamMaskB = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, flowUVB * max(_FoamTiling, 0.001)).r;
                foamMaskA = smoothstep(_FoamThreshold, _FoamThreshold + _FoamSoftness, foamMaskA);
                foamMaskB = smoothstep(_FoamThreshold, _FoamThreshold + _FoamSoftness, foamMaskB);
                float crestA = 0.5 + 0.5 * sin(waveUVA.y + sin(dot(waveUVA, secondaryDirection)));
                float crestB = 0.5 + 0.5 * sin(waveUVB.y + sin(dot(waveUVB, secondaryDirection)));
                half surfaceFoamA = smoothstep(1 - _SurfaceFoam, 1 - _SurfaceFoam + max(fwidth(crestA), 0.001), crestA);
                half surfaceFoamB = smoothstep(1 - _SurfaceFoam, 1 - _SurfaceFoam + max(fwidth(crestB), 0.001), crestB);
                half surfaceFoam = saturate(lerp(surfaceFoamB * foamMaskB, surfaceFoamA * foamMaskA, blendA));
                // Контактная кайма не исчезает в чёрных участках маски и имеет собственное затухание у объекта.
                half contactPattern = lerp(1, lerp(foamMaskB, foamMaskA, blendA), _ContactFoamTextureInfluence);
                half contactCoverage = saturate(contactFoam * contactPattern);
                half foam = max(surfaceFoam, contactCoverage);

                half3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                // Для прозрачной поверхности запрашиваем тени по её позиции, а не по глубине дна.
                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 illumination = SampleSH(normalWS) + light.color * saturate(dot(normalWS, light.direction))
                    * light.distanceAttenuation * light.shadowAttenuation;
                half transmission = 1 - saturate(_UnderwaterDarkness) * underwaterFade;
                half3 color = lerp(water.rgb * transmission, _FoamColor.rgb, foam) * illumination;
                half3 halfDirection = SafeNormalize(light.direction + viewWS);
                float specularPower = exp2(1 + _Smoothness * 10);
                half specular = pow(saturate(dot(normalWS, halfDirection)), specularPower)
                    * _SpecularStrength * light.shadowAttenuation * light.distanceAttenuation;
                half fresnel = 0.02 + 0.98 * Pow4(1 - saturate(dot(normalWS, viewWS)));
                half3 reflectionDirection = reflect(-viewWS, normalWS);
                #if defined(_RIVER_REFLECTION_CUBEMAP)
                    half reflectionMip = PerceptualRoughnessToMipmapLevel(1 - _Smoothness);
                    half4 encodedReflection = SAMPLE_TEXTURECUBE_LOD(_ReflectionCubemap, sampler_ReflectionCubemap,
                        reflectionDirection, reflectionMip);
                    half3 reflection = DecodeHDREnvironment(encodedReflection, _ReflectionCubemap_HDR);
                #else
                    half3 reflection = GlossyEnvironmentReflection(reflectionDirection, input.positionWS,
                        1 - _Smoothness, 1, screenUV);
                #endif
                color += light.color * specular * (1 - foam);
                half reflectionWeight = saturate(fresnel * _ReflectionStrength) * (1 - foam) * edgeFade;
                half waterAlpha = lerp(water.a, _FoamColor.a, surfaceFoam) * edgeFade;
                half alpha = saturate(lerp(waterAlpha, _FoamColor.a * contactEdgeFade, contactCoverage));
                // Предумноженный цвет позволяет затемнить видимое дно, сохраняя прозрачность воды.
                half3 premultipliedColor = MixFog(color, input.fog) * alpha;
                half backgroundTransmission = (1 - alpha) * transmission;
                #if defined(_RIVER_DEPTH)
                    [branch] if (_UnderwaterBlurRadius > 0 && _UnderwaterBlurStrength > 0
                        && underwaterFade > 0 && _CameraOpaqueTexture_TexelSize.z > 1)
                    {
                        float surfaceEyeDepth = -TransformWorldToView(input.positionWS).z;
                        float2 offset = _CameraOpaqueTexture_TexelSize.xy * (_UnderwaterBlurRadius * underwaterFade);
                        half3 blurredColor = 0;
                        half blurWeight = 0;
                        AccumulateUnderwaterColor(screenUV + offset, surfaceEyeDepth, blurredColor, blurWeight);
                        AccumulateUnderwaterColor(screenUV - offset, surfaceEyeDepth, blurredColor, blurWeight);
                        AccumulateUnderwaterColor(screenUV + float2(offset.x, -offset.y), surfaceEyeDepth, blurredColor, blurWeight);
                        AccumulateUnderwaterColor(screenUV + float2(-offset.x, offset.y), surfaceEyeDepth, blurredColor, blurWeight);
                        half blurMix = saturate(_UnderwaterBlurStrength * underwaterFade) * step(0.5h, blurWeight);
                        blurredColor /= max(blurWeight, 1);
                        premultipliedColor += blurredColor * (backgroundTransmission * blurMix);
                        backgroundTransmission *= 1 - blurMix;
                    }
                #endif
                // Отражается поверхность воды: её отражение не умножается на прозрачность слоя над дном.
                premultipliedColor = lerp(premultipliedColor, MixFog(reflection, input.fog), reflectionWeight);
                backgroundTransmission *= 1 - reflectionWeight;
                return half4(premultipliedColor, 1 - backgroundTransmission);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

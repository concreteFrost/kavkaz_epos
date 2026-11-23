#ifndef ENVIRO_OVERLAY_INPUT_INCLUDED
#define ENVIRO_OVERLAY_INPUT_INCLUDED

#define _NORMALMAP 1
#define _Surface 0.0h
// Стандартные проходы URP передают исходные UV; каждый слой преобразует их отдельно.
#define _BaseMap_ST float4(1.0, 1.0, 0.0, 0.0)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST;
    float4 _MainTex2_ST;
    float4 _BumpMap_ST;
    float4 _BumpMap2_ST;
    half4 _Color;
    half _Opacity;
    float _CutoutSize;
    float _Dissolve;
    float _AlphaThreshold;
    float _CutoutContrast;
    float _CutoutAlphaOffset;
CBUFFER_END

TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_MainTex2); SAMPLER(sampler_MainTex2);
TEXTURE2D(_BumpMap2); SAMPLER(sampler_BumpMap2);

void ApplyEnviroCameraCutout(float4 positionCS)
{
    // При отсутствии препятствия материал остаётся сплошным, включая превью редактора.
    UNITY_BRANCH
    if (_Dissolve <= _CutoutSize) return;

    float2 screenUV = GetNormalizedScreenSpaceUV(positionCS.xy);
    float aspect = _ScreenParams.x / _ScreenParams.y;
    float distanceFromCenter = length((screenUV - 0.5) / float2(1.0, aspect));
    float visibility = smoothstep(_CutoutSize, _Dissolve, distanceFromCenter) * _CutoutContrast;
    // Значения и порядок индексов совпадают с узлом Dither в TransparentObject.
    const float thresholds[16] =
    {
         1.0 / 17.0,  9.0 / 17.0,  3.0 / 17.0, 11.0 / 17.0,
        13.0 / 17.0,  5.0 / 17.0, 15.0 / 17.0,  7.0 / 17.0,
         4.0 / 17.0, 12.0 / 17.0,  2.0 / 17.0, 10.0 / 17.0,
        16.0 / 17.0,  8.0 / 17.0, 14.0 / 17.0,  6.0 / 17.0
    };
    uint2 pixel = uint2(screenUV * _ScreenParams.xy);
    uint index = (pixel.x % 4) * 4 + pixel.y % 4;
    clip(visibility - thresholds[index] + _CutoutAlphaOffset - _AlphaThreshold);
}

half4 EnviroOverlay(half4 over, half4 under)
{
    return lerp(2.0h * over * under,
        1.0h - 2.0h * (1.0h - over) * (1.0h - under), step(0.5h, under));
}

half4 EnviroColor(float2 uv, out half weight)
{
    half4 over = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, TRANSFORM_TEX(uv, _MainTex));
    half4 under = SAMPLE_TEXTURE2D(_MainTex2, sampler_MainTex2, TRANSFORM_TEX(uv, _MainTex2));
    weight = _Opacity * over.a;
    return half4(lerp(under.rgb, EnviroOverlay(over, under).rgb, weight) * _Color.rgb,
        under.a * _Color.a);
}

half3 EnviroNormal(float2 uv, half weight)
{
    half4 over = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, TRANSFORM_TEX(uv, _BumpMap));
    half4 under = SAMPLE_TEXTURE2D(_BumpMap2, sampler_BumpMap2, TRANSFORM_TEX(uv, _BumpMap2));
    // Смешивание упакованных нормалей сохранено для совместимости со старыми материалами.
    return UnpackNormal(lerp(under, EnviroOverlay(over, under), weight));
}

void InitializeSimpleLitSurfaceData(float2 uv, out SurfaceData surface)
{
    surface = (SurfaceData)0;
    half weight;
    half4 color = EnviroColor(uv, weight);
    surface.albedo = color.rgb;
    surface.alpha = color.a;
    surface.normalTS = EnviroNormal(uv, weight);
    surface.occlusion = 1.0h;
}
#endif

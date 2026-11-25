#ifndef KAVKAZ_TERRAIN_CLIFF_PROJECTION_INCLUDED
#define KAVKAZ_TERRAIN_CLIFF_PROJECTION_INCLUDED

struct CliffProjection
{
    float3 position;
    float3 positionDx;
    float3 positionDy;
    float2 uvDx;
    float2 uvDy;
    half3 surfaceNormal;
    half3 weights;
};

half3 CliffGeometryNormal(Varyings input)
{
#ifdef ENABLE_TERRAIN_PERPIXEL_NORMAL
    float2 uv = (input.uvMainAndLM.xy / _TerrainHeightmapRecipSize.zw + 0.5) * _TerrainHeightmapRecipSize.xy;
    half3 normalOS = SAMPLE_TEXTURE2D(_TerrainNormalmapTexture, sampler_TerrainNormalmapTexture, uv).rgb * 2 - 1;
    return normalize(TransformObjectToWorldNormal(normalOS));
#else
    return normalize(input.normal.xyz);
#endif
}

CliffProjection CreateCliffProjection(Varyings input)
{
    CliffProjection projection;
    projection.position = input.positionWS - _CliffTerrainOrigin.xyz;
    // Производные берутся до ветвления по уклону, чтобы сохранить устойчивый выбор mip-уровня.
    projection.positionDx = ddx(input.positionWS);
    projection.positionDy = ddy(input.positionWS);
    projection.uvDx = ddx(input.uvMainAndLM.xy);
    projection.uvDy = ddy(input.uvMainAndLM.xy);
    projection.surfaceNormal = CliffGeometryNormal(input);

    float startCos = cos(radians(_CliffStartAngle));
    float endCos = cos(radians(max(_CliffEndAngle, _CliffStartAngle + 0.01)));
    half blend = smoothstep(0, 1, saturate((startCos - abs(projection.surfaceNormal.y)) / max(startCos - endCos, 1e-4)));
    half3 weights = pow(abs(projection.surfaceNormal), _CliffBlendSharpness);
    weights = max(weights - 1e-4h, 0);
    weights /= max(dot(weights, 1.0h), 1e-4h);
    projection.weights = lerp(half3(0, 1, 0), weights, blend);
    return projection;
}

#ifndef TERRAIN_SPLAT_BASEPASS
half4 SampleCliffTexture(TEXTURE2D_PARAM(textureMap, textureSampler), float4 st, float2 topUV, CliffProjection projection)
{
    float2 scale = st.xy / max(_CliffTerrainSize.xz, 1e-4);
    half signX = projection.surfaceNormal.x >= 0 ? 1 : -1;
    half signZ = projection.surfaceNormal.z >= 0 ? 1 : -1;
    half4 result = 0;
    if (projection.weights.y > 0)
        result += SAMPLE_TEXTURE2D_GRAD(textureMap, textureSampler, topUV, projection.uvDx * st.xy, projection.uvDy * st.xy) * projection.weights.y;
    if (projection.weights.x > 0)
        result += SAMPLE_TEXTURE2D_GRAD(textureMap, textureSampler,
            float2(-signX * projection.position.z, projection.position.y) * scale + st.zw,
            float2(-signX * projection.positionDx.z, projection.positionDx.y) * scale,
            float2(-signX * projection.positionDy.z, projection.positionDy.y) * scale) * projection.weights.x;
    if (projection.weights.z > 0)
        result += SAMPLE_TEXTURE2D_GRAD(textureMap, textureSampler,
            float2(signZ * projection.position.x, projection.position.y) * scale + st.zw,
            float2(signZ * projection.positionDx.x, projection.positionDx.y) * scale,
            float2(signZ * projection.positionDy.x, projection.positionDy.y) * scale) * projection.weights.z;
    return result;
}

#ifdef _NORMALMAP
half3 SampleCliffNormal(TEXTURE2D_PARAM(normalMap, normalSampler), float4 st, float2 topUV, half strength, CliffProjection projection)
{
    float2 scale = st.xy / max(_CliffTerrainSize.xz, 1e-4);
    half signX = projection.surfaceNormal.x >= 0 ? 1 : -1;
    half signZ = projection.surfaceNormal.z >= 0 ? 1 : -1;
    half3 result = 0;
    half3 normal;
    half3 surface = projection.surfaceNormal;
    // Каждая нормаль переносится из своей плоскости в мировое пространство.
    // Нейтральная normal map при этом сохраняет исходную нормаль поверхности.
    if (projection.weights.y > 0)
    {
        normal = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(normalMap, normalSampler, topUV,
            projection.uvDx * st.xy, projection.uvDy * st.xy), strength);
        normal.xy += surface.xz;
        normal.z *= surface.y;
        result += normal.xzy * projection.weights.y;
    }
    if (projection.weights.x > 0)
    {
        normal = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(normalMap, normalSampler,
            float2(-signX * projection.position.z, projection.position.y) * scale + st.zw,
            float2(-signX * projection.positionDx.z, projection.positionDx.y) * scale,
            float2(-signX * projection.positionDy.z, projection.positionDy.y) * scale), strength);
        normal.xy += half2(-signX * surface.z, surface.y);
        normal.z *= abs(surface.x);
        result += half3(signX * normal.z, normal.y, -signX * normal.x) * projection.weights.x;
    }
    if (projection.weights.z > 0)
    {
        normal = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(normalMap, normalSampler,
            float2(signZ * projection.position.x, projection.position.y) * scale + st.zw,
            float2(signZ * projection.positionDx.x, projection.positionDx.y) * scale,
            float2(signZ * projection.positionDy.x, projection.positionDy.y) * scale), strength);
        normal.xy += half2(signZ * surface.x, surface.y);
        normal.z *= abs(surface.z);
        result += half3(signZ * normal.x, normal.y, signZ * normal.z) * projection.weights.z;
    }
    return SafeNormalize(result);
}
#endif

half3 CliffNormalMix(Varyings input, half4 control, CliffProjection projection)
{
#ifdef _NORMALMAP
    half3 normal = 0;
    if (control.r > 0) normal += SampleCliffNormal(TEXTURE2D_ARGS(_Normal0, sampler_Normal0), _Splat0_ST, input.uvSplat01.xy, _NormalScale0, projection) * control.r;
    if (control.g > 0) normal += SampleCliffNormal(TEXTURE2D_ARGS(_Normal1, sampler_Normal0), _Splat1_ST, input.uvSplat01.zw, _NormalScale1, projection) * control.g;
    if (control.b > 0) normal += SampleCliffNormal(TEXTURE2D_ARGS(_Normal2, sampler_Normal0), _Splat2_ST, input.uvSplat23.xy, _NormalScale2, projection) * control.b;
    if (control.a > 0) normal += SampleCliffNormal(TEXTURE2D_ARGS(_Normal3, sampler_Normal0), _Splat3_ST, input.uvSplat23.zw, _NormalScale3, projection) * control.a;
    return SafeNormalize(normal + projection.surfaceNormal * 1e-5h);
#else
    return projection.surfaceNormal;
#endif
}

void CliffMasks(out half4 masks[4], half4 hasMask, Varyings input, CliffProjection projection)
{
    masks[0] = masks[1] = masks[2] = masks[3] = 0.5h;
#ifdef _MASKMAP
    if (hasMask.x > 0) masks[0] = SampleCliffTexture(TEXTURE2D_ARGS(_Mask0, sampler_Mask0), _Splat0_ST, input.uvSplat01.xy, projection);
    if (hasMask.y > 0) masks[1] = SampleCliffTexture(TEXTURE2D_ARGS(_Mask1, sampler_Mask0), _Splat1_ST, input.uvSplat01.zw, projection);
    if (hasMask.z > 0) masks[2] = SampleCliffTexture(TEXTURE2D_ARGS(_Mask2, sampler_Mask0), _Splat2_ST, input.uvSplat23.xy, projection);
    if (hasMask.w > 0) masks[3] = SampleCliffTexture(TEXTURE2D_ARGS(_Mask3, sampler_Mask0), _Splat3_ST, input.uvSplat23.zw, projection);
#endif
    masks[0] = masks[0] * _MaskMapRemapScale0 + _MaskMapRemapOffset0;
    masks[1] = masks[1] * _MaskMapRemapScale1 + _MaskMapRemapOffset1;
    masks[2] = masks[2] * _MaskMapRemapScale2 + _MaskMapRemapOffset2;
    masks[3] = masks[3] * _MaskMapRemapScale3 + _MaskMapRemapOffset3;
}

void CliffSplatmapMix(Varyings input, CliffProjection projection, inout half4 control,
    out half weight, out half4 mixedDiffuse, out half4 smoothness, out half3 normalWS)
{
    half4 diffuse[4];
    diffuse[0] = diffuse[1] = diffuse[2] = diffuse[3] = 0;
    if (control.r > 0) diffuse[0] = SampleCliffTexture(TEXTURE2D_ARGS(_Splat0, sampler_Splat0), _Splat0_ST, input.uvSplat01.xy, projection);
    if (control.g > 0) diffuse[1] = SampleCliffTexture(TEXTURE2D_ARGS(_Splat1, sampler_Splat0), _Splat1_ST, input.uvSplat01.zw, projection);
    if (control.b > 0) diffuse[2] = SampleCliffTexture(TEXTURE2D_ARGS(_Splat2, sampler_Splat0), _Splat2_ST, input.uvSplat23.xy, projection);
    if (control.a > 0) diffuse[3] = SampleCliffTexture(TEXTURE2D_ARGS(_Splat3, sampler_Splat0), _Splat3_ST, input.uvSplat23.zw, projection);
    smoothness = half4(diffuse[0].a, diffuse[1].a, diffuse[2].a, diffuse[3].a) * half4(_Smoothness0, _Smoothness1, _Smoothness2, _Smoothness3);
#ifndef _TERRAIN_BLEND_HEIGHT
    if (_NumLayersCount <= 4)
    {
        half4 density = saturate((half4(diffuse[0].a, diffuse[1].a, diffuse[2].a, diffuse[3].a) - (1 - control)) * 20.0);
        density += 0.001h * control;
        control = lerp(density, control, half4(_DiffuseRemapScale0.w, _DiffuseRemapScale1.w, _DiffuseRemapScale2.w, _DiffuseRemapScale3.w));
    }
#endif
    weight = dot(control, 1.0h);
#ifdef TERRAIN_SPLAT_ADDPASS
    clip(weight <= 0.005h ? -1.0h : 1.0h);
#endif
    control /= weight + HALF_MIN;
    mixedDiffuse = diffuse[0] * half4(_DiffuseRemapScale0.rgb * control.rrr, 1);
    mixedDiffuse += diffuse[1] * half4(_DiffuseRemapScale1.rgb * control.ggg, 1);
    mixedDiffuse += diffuse[2] * half4(_DiffuseRemapScale2.rgb * control.bbb, 1);
    mixedDiffuse += diffuse[3] * half4(_DiffuseRemapScale3.rgb * control.aaa, 1);
    normalWS = CliffNormalMix(input, control, projection);
}
#endif

#endif

#ifndef TRANSPARENT_OBJECT_GRASS_INCLUDED
#define TRANSPARENT_OBJECT_GRASS_INCLUDED

#if defined(_GRASS_BLEND_ON)
void TransparentObjectGrassProjection(
    UnityTexture2D baseMap, UnityTexture2D normalMap,
    float2 uv, float2 uvDx, float2 uvDy, float weight, float normalStrength,
    out float4 color, out float3 normal)
{
    color = 0.0;
    normal = float3(0.0, 0.0, 1.0);
    // На осевых гранях ненужные проекции не читают текстуры.
    UNITY_BRANCH
    if (weight <= 0.0) return;

    color = SAMPLE_TEXTURE2D_GRAD(baseMap.tex, baseMap.samplerstate, uv, uvDx, uvDy) * weight;
    normal = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(normalMap.tex, normalMap.samplerstate, uv, uvDx, uvDy));
    normal.xy *= normalStrength;
    normal.z = lerp(1.0, normal.z, saturate(normalStrength));
}
#endif

void TransparentObjectGrass_float(
    float3 RockColor, float3 RockNormalTS, float RockMetallic, float RockSmoothness, float RockOcclusion,
    float3 PositionWS, float3 NormalWS, float3 TangentWS, float3 BitangentWS,
    UnityTexture2D GrassBaseMap, UnityTexture2D GrassNormalMap,
    float2 GrassTiling, float2 GrassOffset, float4 GrassTint,
    float GrassCoverage, float GrassMaxSlope, float GrassSlopeBlend,
    float GrassNormalStrength,
    float GrassSmoothness, float GrassMetallic, float GrassOcclusion,
    float TriplanarBlend, float4 CoverageNormalTS,
    out float3 Color, out float3 NormalTS, out float Metallic, out float Smoothness, out float Occlusion)
{
    Color = RockColor;
    NormalTS = RockNormalTS;
    Metallic = RockMetallic;
    Smoothness = RockSmoothness;
    Occlusion = RockOcclusion;

#if defined(_GRASS_BLEND_ON)
    float3 normal = normalize(NormalWS);
    float3 tangent = normalize(TangentWS);
    float3 bitangent = normalize(BitangentWS);
    // Касательное пространство сохраняет маску при объединении мешей в статические батчи.
    // W = -3 отличает служебную нормаль от обычных UV.
    // У неподготовленных мешей сохраняется распределение по исходной нормали.
    float3 coverageNormal = normal;
    if (abs(CoverageNormalTS.w + 3.0) < 0.5)
        coverageNormal = normalize(tangent * CoverageNormalTS.x
            + bitangent * CoverageNormalTS.y + normal * CoverageNormalTS.z);
    float slopeEnd = cos(radians(clamp(GrassMaxSlope, 0.01, 89.99)));
    float slopeStart = cos(radians(max(0.0, GrassMaxSlope - max(GrassSlopeBlend, 0.01))));
    float mask = smoothstep(slopeEnd, slopeStart, coverageNormal.y);
    mask *= saturate(GrassCoverage);

    float3 weights = pow(abs(normal), clamp(TriplanarBlend, 1.0, 16.0));
    weights /= dot(weights, float3(1.0, 1.0, 1.0));
    float2 uvX = PositionWS.zy * GrassTiling + GrassOffset;
    float2 uvY = PositionWS.xz * GrassTiling + GrassOffset;
    float2 uvZ = PositionWS.xy * GrassTiling + GrassOffset;
    // Производные рассчитываются до неоднородного ветвления, чтобы не нарушать выбор mip-уровня.
    float2 uvXdx = ddx(uvX), uvXdy = ddy(uvX);
    float2 uvYdx = ddx(uvY), uvYdy = ddy(uvY);
    float2 uvZdx = ddx(uvZ), uvZdy = ddy(uvZ);
    UNITY_BRANCH
    if (mask <= 0.0) return;

    float4 colorX, colorY, colorZ;
    float3 nX, nY, nZ;
    TransparentObjectGrassProjection(GrassBaseMap, GrassNormalMap, uvX, uvXdx, uvXdy, weights.x,
        GrassNormalStrength, colorX, nX);
    TransparentObjectGrassProjection(GrassBaseMap, GrassNormalMap, uvY, uvYdx, uvYdy, weights.y,
        GrassNormalStrength, colorY, nY);
    TransparentObjectGrassProjection(GrassBaseMap, GrassNormalMap, uvZ, uvZdx, uvZdy, weights.z,
        GrassNormalStrength, colorZ, nZ);
    float4 grass = colorX + colorY + colorZ;
    // Коррекция нормалей совпадает с трипланарной проекцией каменного слоя.
    nX = float3(nX.xy + normal.zy, abs(nX.z) * normal.x);
    nY = float3(nY.xy + normal.xz, abs(nY.z) * normal.y);
    nZ = float3(nZ.xy + normal.xy, abs(nZ.z) * normal.z);
    float3 grassNormalWS = normalize(nX.zyx * weights.x + nY.xzy * weights.y + nZ.xyz * weights.z);
    float3 grassNormalTS = normalize(float3(
        dot(grassNormalWS, tangent),
        dot(grassNormalWS, bitangent), dot(grassNormalWS, normal)));

    Color = lerp(RockColor, grass.rgb * GrassTint.rgb, mask);
    NormalTS = normalize(lerp(RockNormalTS, grassNormalTS, mask));
    Metallic = lerp(RockMetallic, saturate(GrassMetallic), mask);
    Smoothness = lerp(RockSmoothness, saturate(GrassSmoothness) * grass.a, mask);
    Occlusion = lerp(RockOcclusion, saturate(GrassOcclusion), mask);
#endif
}

#endif

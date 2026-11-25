#ifndef TERRAIN_CAMERA_CUTOUT_DEPTH_NORMALS_INCLUDED
#define TERRAIN_CAMERA_CUTOUT_DEPTH_NORMALS_INCLUDED

#include "TerrainCameraCutoutPasses.hlsl"

void DepthNormalOnlyFragment(Varyings IN, out half4 outNormalWS : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
    ApplyTerrainCameraCutout(IN.clipPos);
#ifdef _ALPHATEST_ON
    ClipHoles(IN.uvMainAndLM.xy);
#endif
    half3 normalTS = half3(0, 0, 1);
#ifndef TERRAIN_SPLAT_BASEPASS
    float2 splatUV = (IN.uvMainAndLM.xy * (_Control_TexelSize.zw - 1) + 0.5) * _Control_TexelSize.xy;
    half4 control = SAMPLE_TEXTURE2D(_Control, sampler_Control, splatUV);
    NormalMapMix(IN.uvSplat01, IN.uvSplat23, control, normalTS);
#endif
    InputData inputData;
    InitializeInputData(IN, normalTS, inputData);
#ifndef TERRAIN_SPLAT_BASEPASS
    if (_CliffTriplanar > 0.5)
    {
        CliffProjection projection = CreateCliffProjection(IN);
        inputData.normalWS = CliffNormalMix(IN, control, projection);
    }
#endif
    outNormalWS = half4(NormalizeNormalPerPixel(inputData.normalWS), 0);
#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}

#endif

// Поверхность Ruined Walls для URP; маска просвета задаётся исходным графом TransparentObject.
#ifndef RUINEDWALLSDETAILS_SURFACE_INCLUDED
#define RUINEDWALLSDETAILS_SURFACE_INCLUDED
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
float4 RuinedWallsDetailsSample(UnityTexture2D t, float2 uv) { return SAMPLE_TEXTURE2D(t.tex, t.samplerstate, uv); }
float4 RuinedWallsDetailsSampleGrad(UnityTexture2D t, float2 uv, float2 dx, float2 dy) { return SAMPLE_TEXTURE2D_GRAD(t.tex, t.samplerstate, uv, dx, dy); }
float4 RuinedWallsDetailsCube(UnityTextureCube t, float3 dir) { return SAMPLE_TEXTURECUBE(t.tex, t.samplerstate, dir); }
float4 RuinedWallsDetailsContrast( float contrastValue, float4 colorTarget )
		{
			float t = 0.5 * ( 1.0 - contrastValue );
			return mul( float4x4( contrastValue,0,0,t, 0,contrastValue,0,t, 0,0,contrastValue,t, 0,0,0,1 ), colorTarget );
		}

		
void RuinedWallsDetailsSurface_float(
UnityTexture2D _Albedo,
UnityTexture2D _AlbedoDetail,
float _AlbedoDetailStrenth,
float4 _CubemapColor,
float4 _AlbedoColor,
UnityTextureCube _CubemapBlured,
UnityTexture2D _EmissionMap,
float4 _EmissionColor,
float _EmissionMultiplayer,
UnityTexture2D _DetailNormals,
float _DetailNormalsScale,
UnityTexture2D _BVCNormals,
float _BVCNormalsScale,
UnityTexture2D _NormalMap,
float _NormalMapDepth,
float _SmoothFromMapSwitch,
float _EmissionSwitch,
float _SmoothRough,
UnityTexture2D _SmoothnessMap,
UnityTexture2D _MetallicMap,
float _Snoothness,
float _Metallic,
float _MetalicBrightnes,
UnityTexture2D _DetailMask,
float _MaskContrast,
float _MaskIntensity,
float2 UV,
float3 ViewTS,
float3 ViewWS,
float3 NormalWS,
float3 TangentWS,
float3 BitangentWS,
out float3 BaseColor,
out float3 NormalTS,
out float Metallic,
out float Smoothness,
out float3 Emission
)
{

			float2 uv_DetailNormals = UV * _DetailNormals.scaleTranslate.xy + _DetailNormals.scaleTranslate.zw;
			float2 uv_NormalMap = UV * _NormalMap.scaleTranslate.xy + _NormalMap.scaleTranslate.zw;
			float3 tex2DNode13 = UnpackNormalScale( RuinedWallsDetailsSample( _NormalMap, uv_NormalMap ) ,_NormalMapDepth );
			float2 uv_BVCNormals = UV * _BVCNormals.scaleTranslate.xy + _BVCNormals.scaleTranslate.zw;
			float2 uv_DetailMask = UV * _DetailMask.scaleTranslate.xy + _DetailMask.scaleTranslate.zw;
			float4 temp_cast_0 = (( _MaskIntensity * RuinedWallsDetailsSample( _DetailMask, uv_DetailMask ).b )).xxxx;
			float4 clampResult156 = clamp( RuinedWallsDetailsContrast(_MaskContrast,temp_cast_0) , float4( 0,0,0,0 ) , float4( 1,0,0,0 ) );
			float3 lerpResult142 = lerp( BlendNormal( UnpackNormalScale( RuinedWallsDetailsSample( _DetailNormals, uv_DetailNormals ) ,_DetailNormalsScale ) , tex2DNode13 ) , BlendNormal( UnpackNormalScale( RuinedWallsDetailsSample( _BVCNormals, uv_BVCNormals ) ,_BVCNormalsScale ) , tex2DNode13 ) , clampResult156.r);
			NormalTS = lerpResult142;
			float2 uv_Albedo = UV * _Albedo.scaleTranslate.xy + _Albedo.scaleTranslate.zw;
			float4 temp_output_3_0 = ( RuinedWallsDetailsSample( _Albedo, uv_Albedo ) * _AlbedoColor );
			float4 temp_output_71_0 = ( RuinedWallsDetailsCube( _CubemapBlured, reflect(-normalize(ViewWS), normalize(TangentWS * lerpResult142.x + BitangentWS * lerpResult142.y + NormalWS * lerpResult142.z)) ) * _CubemapColor );
			float2 uv_MetallicMap = UV * _MetallicMap.scaleTranslate.xy + _MetallicMap.scaleTranslate.zw;
			float4 tex2DNode5 = RuinedWallsDetailsSample( _MetallicMap, uv_MetallicMap );
			float2 uv_SmoothnessMap = UV * _SmoothnessMap.scaleTranslate.xy + _SmoothnessMap.scaleTranslate.zw;
			float temp_output_10_0 = ( lerp(lerp(tex2DNode5.a,RuinedWallsDetailsSample( _SmoothnessMap, uv_SmoothnessMap ).r,_SmoothFromMapSwitch),( 1.0 - lerp(tex2DNode5.a,RuinedWallsDetailsSample( _SmoothnessMap, uv_SmoothnessMap ).r,_SmoothFromMapSwitch) ),_SmoothRough) * _Snoothness );
			float lerpResult93 = lerp( tex2DNode5.r , 1.0 , _MetalicBrightnes);
			float temp_output_7_0 = ( _Metallic * lerpResult93 );
			float4 lerpResult90 = lerp( ( temp_output_71_0 * saturate( temp_output_10_0 ) ) , ( temp_output_71_0 * temp_output_3_0 ) , temp_output_7_0);
			float4 temp_output_74_0 = ( temp_output_3_0 + lerpResult90 );
			float2 uv_AlbedoDetail = UV * _AlbedoDetail.scaleTranslate.xy + _AlbedoDetail.scaleTranslate.zw;
			float4 blendOpSrc157 = temp_output_74_0;
			float4 blendOpDest157 = RuinedWallsDetailsSample( _AlbedoDetail, uv_AlbedoDetail );
			float4 lerpResult159 = lerp( temp_output_74_0 , ( saturate(  lerp(2.0 * blendOpSrc157 * blendOpDest157, 1.0 - 2.0 * (1.0 - blendOpSrc157) * (1.0 - blendOpDest157), step(0.5, blendOpSrc157)) )) , ( clampResult156.r * _AlbedoDetailStrenth ));
			BaseColor = lerpResult159.rgb;
			float2 uv_EmissionMap = UV * _EmissionMap.scaleTranslate.xy + _EmissionMap.scaleTranslate.zw;
			float4 tex2DNode33 = RuinedWallsDetailsSample( _EmissionMap, uv_EmissionMap );
			Emission = ( _EmissionColor * ( _EmissionMultiplayer * lerp(tex2DNode33,( temp_output_3_0 * tex2DNode33.a ),_EmissionSwitch) ) ).rgb;
			Metallic = temp_output_7_0;
			Smoothness = temp_output_10_0;
		
}
#endif

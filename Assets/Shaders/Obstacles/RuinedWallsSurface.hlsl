// Поверхность Ruined Walls для URP; маска просвета задаётся исходным графом TransparentObject.
#ifndef RUINEDWALLS_SURFACE_INCLUDED
#define RUINEDWALLS_SURFACE_INCLUDED
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
float4 RuinedWallsSample(UnityTexture2D t, float2 uv) { return SAMPLE_TEXTURE2D(t.tex, t.samplerstate, uv); }
float4 RuinedWallsSampleGrad(UnityTexture2D t, float2 uv, float2 dx, float2 dy) { return SAMPLE_TEXTURE2D_GRAD(t.tex, t.samplerstate, uv, dx, dy); }
float4 RuinedWallsCube(UnityTextureCube t, float3 dir) { return SAMPLE_TEXTURECUBE(t.tex, t.samplerstate, dir); }
inline float2 RuinedWallsPOM( UnityTexture2D heightMap, float2 uvs, float2 dx, float2 dy, float3 normalWorld, float3 viewWorld, float3 viewDirTan, int minSamples, int maxSamples, float parallax, float refPlane, float2 tilling, float2 curv, int index )
		{
			float3 result = 0;
			int stepIndex = 0;
			int numSteps = ( int )lerp( (float)maxSamples, (float)minSamples, (float)dot( normalWorld, viewWorld ) );
			float layerHeight = 1.0 / numSteps;
			float2 plane = parallax * ( viewDirTan.xy / viewDirTan.z );
			uvs += refPlane * plane;
			float2 deltaTex = -plane * layerHeight;
			float2 prevTexOffset = 0;
			float prevRayZ = 1.0f;
			float prevHeight = 0.0f;
			float2 currTexOffset = deltaTex;
			float currRayZ = 1.0f - layerHeight;
			float currHeight = 0.0f;
			float intersection = 0;
			float2 finalTexOffset = 0;
			while ( stepIndex < numSteps + 1 )
			{
				currHeight = RuinedWallsSampleGrad( heightMap, uvs + currTexOffset, dx, dy ).r;
				if ( currHeight > currRayZ )
				{
					stepIndex = numSteps + 1;
				}
				else
				{
					stepIndex++;
					prevTexOffset = currTexOffset;
					prevRayZ = currRayZ;
					prevHeight = currHeight;
					currTexOffset += deltaTex;
					currRayZ -= layerHeight;
				}
			}
			int sectionSteps = 2;
			int sectionIndex = 0;
			float newZ = 0;
			float newHeight = 0;
			while ( sectionIndex < sectionSteps )
			{
				intersection = ( prevHeight - prevRayZ ) / ( prevHeight - currHeight + currRayZ - prevRayZ );
				finalTexOffset = prevTexOffset + intersection * deltaTex;
				newZ = prevRayZ - intersection * layerHeight;
				newHeight = RuinedWallsSampleGrad( heightMap, uvs + finalTexOffset, dx, dy ).r;
				if ( newHeight > newZ )
				{
					currTexOffset = finalTexOffset;
					currHeight = newHeight;
					currRayZ = newZ;
					deltaTex = intersection * deltaTex;
					layerHeight = intersection * layerHeight;
				}
				else
				{
					prevTexOffset = finalTexOffset;
					prevHeight = newHeight;
					prevRayZ = newZ;
					deltaTex = ( 1 - intersection ) * deltaTex;
					layerHeight = ( 1 - intersection ) * layerHeight;
				}
				sectionIndex++;
			}
			return uvs + finalTexOffset;
		}


		
void RuinedWallsSurface_float(
UnityTexture2D _Albedo,
float4 _CubemapColor,
float4 _AlbedoColor,
UnityTextureCube _Cubmap,
UnityTextureCube _CubemapBlured,
UnityTexture2D _EmissionMap,
float4 _EmissionColor,
float _EmissionMultiplayer,
UnityTexture2D _NormalMap,
float _SmoothFromMapSwitch,
float _EmissionSwitch,
float _SmoothRough,
UnityTexture2D _SmoothnessMap,
UnityTexture2D _MetallicMap,
float _ParalaxOffset,
float _Snoothness,
float _Metallic,
float _NormalMapDepth,
float _Tiling,
float _MetalicBrightnes,
UnityTexture2D _HeightMap,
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

			float2 temp_cast_0 = (_Tiling).xx;
			float2 uv_TexCoord17 = UV * temp_cast_0;
			float3 ase_worldNormal = normalize(NormalWS);
			float3 ase_worldPos = float3(0,0,0);
			float3 ase_worldViewDir = normalize(ViewWS);
			float2 OffsetPOM98 = RuinedWallsPOM( _HeightMap, uv_TexCoord17, ddx(uv_TexCoord17), ddy(uv_TexCoord17), ase_worldNormal, ase_worldViewDir, ViewTS, 8, 16, ( 0.001 * _ParalaxOffset ), 0.5, _HeightMap.scaleTranslate.xy, float2(0,0), 0 );
			float3 tex2DNode13 = UnpackNormalScale( RuinedWallsSample( _NormalMap, OffsetPOM98 ) ,_NormalMapDepth );
			NormalTS = tex2DNode13;
			float4 temp_output_3_0 = ( RuinedWallsSample( _Albedo, OffsetPOM98 ) * _AlbedoColor );
			float3 newWorldReflection69 = reflect(-normalize(ViewWS), normalize(TangentWS * tex2DNode13.x + BitangentWS * tex2DNode13.y + NormalWS * tex2DNode13.z));
			float4 tex2DNode5 = RuinedWallsSample( _MetallicMap, OffsetPOM98 );
			float3 linearToGamma103 = LinearToSRGB( RuinedWallsSample( _SmoothnessMap, OffsetPOM98 ).rgb );
			float temp_output_10_0 = ( lerp(lerp(tex2DNode5.a,linearToGamma103.z,_SmoothFromMapSwitch),( 1.0 - lerp(tex2DNode5.a,linearToGamma103.z,_SmoothFromMapSwitch) ),_SmoothRough) * _Snoothness );
			float4 lerpResult87 = lerp( RuinedWallsCube( _CubemapBlured, newWorldReflection69 ) , RuinedWallsCube( _Cubmap, newWorldReflection69 ) , temp_output_10_0);
			float4 temp_output_71_0 = ( lerpResult87 * _CubemapColor );
			float3 linearToGamma105 = LinearToSRGB( tex2DNode5.rgb );
			float lerpResult93 = lerp( linearToGamma105.x , 1.0 , _MetalicBrightnes);
			float temp_output_7_0 = ( _Metallic * lerpResult93 );
			float4 lerpResult90 = lerp( ( temp_output_71_0 * saturate( temp_output_10_0 ) ) , ( temp_output_71_0 * temp_output_3_0 ) , temp_output_7_0);
			BaseColor = ( temp_output_3_0 + lerpResult90 ).rgb;
			float4 tex2DNode33 = RuinedWallsSample( _EmissionMap, OffsetPOM98 );
			Emission = ( _EmissionColor * ( _EmissionMultiplayer * lerp(tex2DNode33,( temp_output_3_0 * tex2DNode33.a ),_EmissionSwitch) ) ).rgb;
			Metallic = temp_output_7_0;
			Smoothness = temp_output_10_0;
		
}
#endif

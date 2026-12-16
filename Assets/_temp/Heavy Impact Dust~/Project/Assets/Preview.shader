Shader "Hidden/WoodDustPreview" {
Properties { _BaseMap("Texture",2D)="white"{} _BaseColor("Color",Color)=(1,1,1,1) }
SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
Pass { CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
struct v2f { float4 pos:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
sampler2D _BaseMap; float4 _BaseColor;
v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex);o.color=v.color*_BaseColor;o.uv=v.uv;return o; }
fixed4 frag(v2f i):SV_Target { return tex2D(_BaseMap,i.uv)*i.color; }
ENDCG } } }

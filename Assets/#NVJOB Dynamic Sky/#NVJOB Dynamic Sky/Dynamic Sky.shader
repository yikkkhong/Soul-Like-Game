// Copyright (c) 2016 Unity Technologies. MIT license - license_unity.txt
// #NVJOB Dynamic Sky. MIT license - license_nvjob.txt
// #NVJOB Dynamic Sky v2.5.1 - https://nvjob.github.io/unity/nvjob-dynamic-sky-lite
// #NVJOB Nicholas Veselov - https://nvjob.github.io
// URP port: surface shader (Built-in Render Pipeline only) rewritten as an unlit URP forward pass.
// The original surface shader had no pass compatible with URP, so materials rendered magenta in this project.


Shader "#NVJOB/Dynamic Sky" {


//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


Properties{
//----------------------------------------------

[HideInInspector][NoScaleOffset]_Texture1("Texture 1", 2D) = "white" {}
[HideInInspector]_TextureUv1("Texture 1 Tiling", Float) = 1
[HideInInspector]_IntensityT1("Intensity", float) = 1.5
[HideInInspector]_VectorX1("Motion Vector X", float) = 0.9
[HideInInspector]_VectorY1("Motion Vector Y", float) = 1.0
[HideInInspector][NoScaleOffset]_Texture2("Texture 2", 2D) = "gray" {}
[HideInInspector]_TextureUv2("Texture 2 Tiling", Float) = 1
[HideInInspector]_IntensityT2("Intensity", float) = 1.5
[HideInInspector]_VectorX2("Motion Vector X", float) = 1.3
[HideInInspector]_VectorY2("Motion Vector Y", float) = 1.2
[HideInInspector][NoScaleOffset]_Texture3("Texture 3", 2D) = "gray" {}
[HideInInspector]_TextureUv3("Texture 3 Tiling", Float) = 1
[HideInInspector]_IntensityT3("Intensity", float) = -0.5
[HideInInspector]_VectorX3("Motion Vector X", float) = -1
[HideInInspector]_VectorY3("Motion Vector Y", float) = -1
[HideInInspector][HDR]_Color("Color", Color) = (1,1,1,1)
[HideInInspector]_IntensityInput("Intensity Input", float) = 1.6
[HideInInspector]_Fluffiness("Fluffiness", float) = 0.75
[HideInInspector]_IntensityOutput("Intensity Output", float) = 1
[HideInInspector][HDR]_Level1Color("Top Horizon Color", Color) = (0.65,0.86,0.63,1)
[HideInInspector]_Level1("Top Horizon Level", Float) = 10
[HideInInspector][HDR]_Level0Color("Bottom Horizon Color", Color) = (0.37,0.78,0.92,1)
[HideInInspector]_Level0("Bottom Horizon Level", Float) = 0

//----------------------------------------------
}



//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////



SubShader {
///////////////////////////////////////////////////////////////////////////////////////////////////////////////

Tags{ "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+501" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
Blend SrcAlpha OneMinusSrcAlpha
ZWrite Off
Cull Back
LOD 400

Pass {
Name "Dynamic Sky"
Tags{ "LightMode" = "UniversalForward" }

HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_local DSKY_CLOUD_1 DSKY_CLOUD_2 DSKY_HORIZON

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

//----------------------------------------------

TEXTURE2D(_Texture1); SAMPLER(sampler_Texture1);
TEXTURE2D(_Texture2); SAMPLER(sampler_Texture2);
TEXTURE2D(_Texture3); SAMPLER(sampler_Texture3);

CBUFFER_START(UnityPerMaterial)
float _TextureUv1, _VectorX1, _VectorY1, _IntensityT1;
float _TextureUv2, _VectorX2, _VectorY2, _IntensityT2;
float _TextureUv3, _VectorX3, _VectorY3, _IntensityT3;
float4 _Color;
float _IntensityInput, _IntensityOutput, _Fluffiness;
float _Level0, _Level1;
float4 _Level0Color, _Level1Color;
CBUFFER_END

// Set globally every frame by DynamicSky.cs via Shader.SetGlobalFloat.
float _SkyShaderUvX, _SkyShaderUvZ;

//----------------------------------------------

struct Attributes {
float4 positionOS : POSITION;
float2 texcoord : TEXCOORD0;
};

struct Varyings {
float4 positionCS : SV_POSITION;
float2 posTex : TEXCOORD0;
float3 worldPos : TEXCOORD1;
};

//----------------------------------------------

Varyings vert(Attributes v) {
Varyings o;
o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
o.worldPos = TransformObjectToWorld(v.positionOS.xyz);
o.posTex = v.texcoord * 1.0 - 1.0;
return o;
}

//----------------------------------------------

float4 frag(Varyings IN) : SV_Target {

#if defined(DSKY_CLOUD_1)
float4 tex = _Color;
float2 uv = IN.posTex;
uv.xy += float2(_SkyShaderUvX * _VectorX1, _SkyShaderUvZ * _VectorY1);
tex *= SAMPLE_TEXTURE2D(_Texture1, sampler_Texture1, uv * _TextureUv1) * _IntensityT1;
float2 uvd = IN.posTex;
uvd.xy += float2(_SkyShaderUvX * _VectorX2, _SkyShaderUvZ * _VectorY2);
tex *= SAMPLE_TEXTURE2D(_Texture2, sampler_Texture2, uvd * _TextureUv2).r * _IntensityT2;
float2 uvdd = IN.posTex;
uvdd.xy += float2(_SkyShaderUvX * _VectorX3, _SkyShaderUvZ * _VectorY3);
tex *= SAMPLE_TEXTURE2D(_Texture3, sampler_Texture3, uvdd * _TextureUv3).r * _IntensityT3;
tex *= _IntensityInput;
float4 albedoEnd = normalize((tex - 0.5) * _Fluffiness + 0.5);
albedoEnd *= _IntensityOutput;
return float4(albedoEnd.rgb, tex.a);
#endif

#if defined(DSKY_CLOUD_2)
float4 tex = _Color;
float2 uv = IN.posTex;
uv.xy += float2(_SkyShaderUvX * _VectorX1, _SkyShaderUvZ * _VectorY1);
tex *= SAMPLE_TEXTURE2D(_Texture1, sampler_Texture1, uv * _TextureUv1).r * _IntensityT1;
float2 uvd = IN.posTex;
uvd.xy += float2(_SkyShaderUvX * _VectorX2, _SkyShaderUvZ * _VectorY2);
tex *= SAMPLE_TEXTURE2D(_Texture2, sampler_Texture2, uvd * _TextureUv2).g * _IntensityT2;
float2 uvdd = IN.posTex;
uvdd.xy += float2(_SkyShaderUvX * _VectorX3, _SkyShaderUvZ * _VectorY3);
tex *= SAMPLE_TEXTURE2D(_Texture3, sampler_Texture3, uvdd * _TextureUv3).b * _IntensityT3;
tex *= _IntensityInput;
float4 albedoEnd = normalize((tex - 0.5) * _Fluffiness + 0.5);
albedoEnd *= _IntensityOutput;
return float4(albedoEnd.rgb, tex.a);
#endif

#if defined(DSKY_HORIZON)
// Gradient from Bottom Horizon Level to Top Horizon Level (world Y), as documented by the asset.
float t = saturate((IN.worldPos.y - _Level0) / max(_Level1 - _Level0, 1e-4));
float4 tex = lerp(_Level0Color, _Level1Color, t);
return float4(tex.rgb, tex.a);
#endif

#if !defined(DSKY_CLOUD_1) && !defined(DSKY_CLOUD_2) && !defined(DSKY_HORIZON)
return _Color;
#endif

}

//----------------------------------------------

ENDHLSL
}

///////////////////////////////////////////////////////////////////////////////////////////////////////////////
}

CustomEditor "NVDSkyMaterials"


//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
}

// Urutan include yang sama untuk semua pass rasterisasi karakter.
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Material.hlsl"

#if (SHADERPASS == SHADERPASS_FORWARD_UNLIT) && !defined(LUMENFALL_OUTLINE)
    #define PUNCTUAL_SHADOW_LOW
    #define AREA_SHADOW_MEDIUM
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Lighting/Lighting.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Lighting/LightLoop/HDShadow.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Lighting/LightLoop/LightLoopDef.hlsl"
#endif

#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Unlit/Unlit.hlsl"
#include "Assets/_Lumenfall/Shaders/Include/ToonVaryings.hlsl"
#include "Assets/_Lumenfall/Shaders/Include/ToonData.hlsl"

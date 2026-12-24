// Pembungkus LitData milik HDRP untuk kristal: setiap sisi menyala dengan terang yang berbeda,
// ada urat cahaya di bagian dalam, dan tepinya berpendar.
#define GetSurfaceAndBuiltinData LitGetSurfaceAndBuiltinData
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Lit/LitData.hlsl"
#undef GetSurfaceAndBuiltinData

#include "Assets/_Lumenfall/Shaders/Include/LumenfallGlobals.hlsl"

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
#if defined(SHADER_STAGE_RAY_TRACING)
    LitGetSurfaceAndBuiltinData(input, V, posInput, surfaceData, builtinData, intersectionVertex, rayCone, alphaTestResult);
#else
    LitGetSurfaceAndBuiltinData(input, V, posInput, surfaceData, builtinData);
#endif

    float3 normal = surfaceData.geomNormalWS;
    float facet = frac(dot(floor(normal * 7.0 + 0.5), float3(0.371, 0.617, 0.233)));
    float facing = saturate(dot(normal, V));

    // Sinar pandang dibelokkan ke dalam kristal untuk mencari urat cahayanya.
    float3 inside = GetAbsolutePositionWS(input.positionRWS) + refract(-V, normal, 0.66) * 0.55;
    float vein = LumenfallNoise(inside.xz * 3.1 + inside.y * 2.3) * 0.6 + LumenfallNoise(inside.xy * 6.7 + inside.z * 1.9) * 0.4;

    float glow = lerp(0.16, 0.55, facet) + smoothstep(0.50, 0.82, vein) * 0.55 + pow(1.0 - facing, 3.0) * 0.80;
    builtinData.emissiveColor *= glow;
    surfaceData.baseColor *= lerp(0.45, 1.0, facet);
}

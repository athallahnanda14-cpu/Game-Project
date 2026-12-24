#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Sampling/SampleUVMapping.hlsl"
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/BuiltinUtilities.hlsl"
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/MaterialUtilities.hlsl"
#if !defined(SHADER_STAGE_RAY_TRACING)
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Decal/DecalUtilities.hlsl"
#endif
#include "Assets/_Lumenfall/Shaders/Include/ToonLighting.hlsl"

#if defined(SHADER_STAGE_RAY_TRACING)
    #define TOON_SAMPLE(name, uv) SAMPLE_TEXTURE2D_LOD(name, sampler##name, uv, 0)
#else
    #define TOON_SAMPLE(name, uv) SAMPLE_TEXTURE2D(name, sampler##name, uv)
#endif

#if (SHADERPASS == SHADERPASS_FORWARD_UNLIT) && !defined(LUMENFALL_OUTLINE)
// Bayangan matahari dari cascaded shadow map HDRP. Titik uji digeser ke arah cahaya
// supaya poligon kecil pada wajah dan lipatan kain tidak menghasilkan bintik.
float SampleSunShadow(PositionInputs posInput, float3 normalWS)
{
    float shadow = 1.0;
    if (_DirectionalShadowIndex >= 0)
    {
        DirectionalLightData sun = _DirectionalLightDatas[_DirectionalShadowIndex];
        if (sun.lightDimmer > 0.0 && sun.shadowDimmer > 0.0)
        {
            HDShadowContext shadowContext = InitShadowContext();
            float3 toLight = -sun.forward;
            float3 samplePoint = posInput.positionWS + toLight * 0.10 + normalWS * 0.02;
            SHADOW_TYPE value = GetDirectionalShadowAttenuation(shadowContext, posInput.positionSS, samplePoint, normalWS, sun.shadowIndex, toLight);
            shadow = lerp(1.0, value.x, sun.shadowDimmer);
        }
    }
    return shadow;
}
#endif

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    float2 uv = input.texCoord0.xy * _BaseMap_ST.xy + _BaseMap_ST.zw;
    float4 texel = TOON_SAMPLE(_BaseMap, uv);
    float3 albedo = texel.rgb * _BaseColor.rgb;
    float alpha = texel.a * _BaseColor.a;

    surfaceData.normalWS = float3(0.0, 0.0, 0.0);
#if defined(_ENABLE_SHADOW_MATTE) && (SHADERPASS == SHADERPASS_PATH_TRACING)
    surfaceData.shadowTint = float4(0.0, 0.0, 0.0, 0.0);
#endif

#ifdef _ALPHATEST_ON
    GENERIC_ALPHA_TEST(alpha, _AlphaCutoff);
#endif

    float3 edgeGlow = float3(0.0, 0.0, 0.0);
#if !defined(SHADER_STAGE_RAY_TRACING)
    float grain = LumenfallHash(floor(input.positionSS.xy));
    clip(grain - _Dither + 0.0001);
    if (_Dissolve > 0.0)
    {
        float noise = LumenfallNoise(uv * 23.0) * 0.65 + LumenfallNoise(uv * 71.0) * 0.35;
        float edge = noise - _Dissolve * 1.08;
        clip(edge);
        edgeGlow = _DissolveEdgeColor.rgb * (1.0 - smoothstep(0.0, 0.09, edge));
    }
#endif

    ZERO_BUILTIN_INITIALIZE(builtinData);
    builtinData.opacity = 1.0;
#ifdef _ALPHATEST_ON
    builtinData.alphaClipTreshold = _AlphaCutoff;
#endif
#if defined(DEBUG_DISPLAY)
    builtinData.renderingLayers = GetMeshRenderingLayerMask();
#endif

#if defined(LUMENFALL_OUTLINE)
    LumenfallLight outlineLight = GetLumenfallLight();
    float3 outline = _OutlineColor.rgb * lerp(float3(1.0, 1.0, 1.0), texel.rgb, 0.6);
    surfaceData.color = outline * lerp(outlineLight.ambient, outlineLight.color, 0.5) + edgeGlow;
#elif defined(LUMENFALL_TOON_LIT)
    ToonInput toon;
    toon.albedo = albedo;
    toon.normalWS = normalize(input.tangentToWorld[2]);
    if (!input.isFrontFace)
        toon.normalWS = -toon.normalWS;
    toon.viewWS = V;
    toon.positionWS = GetAbsolutePositionWS(input.positionRWS);
    toon.uv = uv;
    toon.occlusion = input.color.r;
    toon.shadow = 1.0;
    #if (SHADERPASS == SHADERPASS_FORWARD_UNLIT)
        toon.shadow = SampleSunShadow(posInput, toon.normalWS);
    #endif
    float3 color = EvaluateToon(toon);

    float3 glow = albedo * _EmissionStrength + _GlowColor.rgb;
    if (_UseEmissionMap > 0.5)
        glow += TOON_SAMPLE(_EmissionMap, uv).rgb * max(_EmissionStrength, 1.0) * 2.0;
    float aura = 1.0 - saturate(dot(toon.normalWS, V));
    glow += _AuraColor.rgb * (aura * aura * _AuraColor.a);
    color = lerp(color, _FlashColor.rgb, _FlashColor.a);
    surfaceData.color = color + glow + edgeGlow;
#else
    surfaceData.color = albedo;
#endif

    ApplyDebugToBuiltinData(builtinData);
    RAY_TRACING_OPTIONAL_ALPHA_TEST_PASS
}

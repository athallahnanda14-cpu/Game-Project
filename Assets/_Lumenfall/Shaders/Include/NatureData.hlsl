// Pembungkus LitData milik HDRP untuk pohon, rumput, bunga, dan batu.
// Warna vertex: R = occlusion, G = fase angin, B = kelenturan,
// A = jenis (0 rumput dan bunga, 0.5 batu, 1 pohon dan semak).
#define GetSurfaceAndBuiltinData LitGetSurfaceAndBuiltinData
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Lit/LitData.hlsl"
#undef GetSurfaceAndBuiltinData

#include "Assets/_Lumenfall/Shaders/Include/LumenfallGlobals.hlsl"

float4 _LF_GrassRange;     // x: jarak rumput terjauh, y: lebar area memudar
float4 _LF_GrassClear;     // xyz: pusat area tanpa rumput, w: radius
float4 _LF_FoliageLift;    // rgb: cahaya yang menembus tajuk (nit)

float3 NatureOrigin()
{
#if defined(SHADER_STAGE_RAY_TRACING)
    return float3(0.0, 0.0, 0.0);
#else
    float4x4 objectToWorld = GetObjectToWorldMatrix();
    return GetAbsolutePositionWS(float3(objectToWorld._m03, objectToWorld._m13, objectToWorld._m23));
#endif
}

#if !defined(SHADER_STAGE_RAY_TRACING)
AttributesMesh ApplyMeshModification(AttributesMesh input, float3 timeParameters)
{
    float isGroundCover = 1.0 - saturate(input.color.a * 4.0);
    float3 origin = NatureOrigin();

    // Rumput mengecil perlahan di batas jarak pandang supaya tidak muncul tiba-tiba.
    // Rumpun yang menempel di kamera dan yang berada di area bersih ikut mengecil.
    if (isGroundCover > 0.5 && _LF_GrassRange.x > 0.0)
    {
        float fromCamera = distance(origin, GetAbsolutePositionWS(float3(0.0, 0.0, 0.0)));
        float size = saturate((_LF_GrassRange.x - fromCamera) / max(_LF_GrassRange.y, 0.01));
        size *= smoothstep(0.45, 1.70, fromCamera);
        if (_LF_GrassClear.w > 0.01) size *= smoothstep(_LF_GrassClear.w * 0.72, _LF_GrassClear.w, distance(origin.xz, _LF_GrassClear.xz));
        input.positionOS *= size;
    }

    float flex = input.color.b;
    if (flex > 0.001)
    {
        float3 positionWS = GetAbsolutePositionWS(TransformObjectToWorld(input.positionOS));
        float2 windDirection = _LF_Wind.xy;
        float strength = _LF_Wind.z;
        float time = timeParameters.x * _LF_Wind.w;

        float gust = LumenfallNoise((positionWS.xz - windDirection * (time * 5.0)) / 19.0);
        float swing = sin(time * 1.6 + dot(positionWS.xz, windDirection) * 0.32 + input.color.g * 6.283);
        float flutter = sin(time * 7.0 + input.color.g * 37.0 + positionWS.x * 2.3) * 0.12;
        float bend = flex * strength * (0.25 + gust * 1.15 + swing * 0.30 + flutter);
        float3 offset = float3(windDirection.x, 0.0, windDirection.y) * (bend * 0.30);
        offset.y -= bend * bend * 0.10;

        // Tanaman rendah rebah menjauhi pemain.
        float3 away = positionWS - _LF_PlayerPosition.xyz;
        float radius = max(_LF_PlayerPosition.w, 0.001);
        float press = saturate(1.0 - length(away) / radius) * isGroundCover * step(0.01, _LF_PlayerPosition.w);
        float2 side = away.xz / max(length(away.xz), 0.05);
        offset.xz += side * (press * flex * 0.42);
        offset.y -= press * flex * 0.30;

        input.positionOS = TransformWorldToObject(GetCameraRelativePositionWS(positionWS + offset));
    }
    return input;
}
#endif

// Daun yang terlalu dekat dengan kamera, atau yang berada di antara kamera dan pemain, dibuat tembus pandang.
float NatureCameraFade(float3 positionWS)
{
    float3 eye = GetAbsolutePositionWS(float3(0.0, 0.0, 0.0));
    float3 offset = positionWS - eye;
    float fade = smoothstep(0.55, 1.90, length(offset));
    float3 toPlayer = _LF_PlayerPosition.xyz + float3(0.0, 1.0, 0.0) - eye;
    float reach = length(toPlayer);
    if (reach < 13.0)
    {
        float3 direction = toPlayer / max(reach, 0.01);
        float along = dot(offset, direction);
        float radius = lerp(0.45, 1.05, saturate(along / max(reach, 0.01)));
        float outside = smoothstep(radius, radius * 1.9, length(offset - direction * along));
        float between = smoothstep(0.0, 0.3, along) * smoothstep(reach - 0.4, reach - 1.1, along);
        fade = min(fade, lerp(1.0, outside, between));
    }
    return fade;
}

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
#if defined(_ALPHATEST_ON) && !defined(SHADER_STAGE_RAY_TRACING) && (SHADERPASS != SHADERPASS_SHADOWS)
    if (input.color.a > 0.75)
    {
        float seen = NatureCameraFade(GetAbsolutePositionWS(input.positionRWS));
        if (seen < 0.999) clip(seen - InterleavedGradientNoise(posInput.positionSS + 0.5, uint(_TaaFrameInfo.z) & 7u) * 0.98 - 0.01);
    }
#endif
#if defined(SHADER_STAGE_RAY_TRACING)
    LitGetSurfaceAndBuiltinData(input, V, posInput, surfaceData, builtinData, intersectionVertex, rayCone, alphaTestResult);
#else
    LitGetSurfaceAndBuiltinData(input, V, posInput, surfaceData, builtinData);
#endif

    float kind = input.color.a;
    float3 positionWS = GetAbsolutePositionWS(input.positionRWS);
    float isRock = step(0.25, kind) * step(kind, 0.75);

    // Setiap pohon dan rumpun punya sedikit perbedaan warna.
    float3 origin = NatureOrigin();
    float variation = LumenfallHash(floor(origin.xz * 3.0));
    float3 warm = lerp(float3(0.90, 0.97, 0.94), float3(1.10, 1.04, 0.90), variation);
    surfaceData.baseColor *= lerp(warm, float3(1.0, 1.0, 1.0), isRock);
    surfaceData.baseColor *= lerp(0.55, 1.0, input.color.r);

#ifdef _MATERIAL_FEATURE_TRANSMISSION
    // Bagian dalam tajuk tetap menerima cahaya tembus sehingga bayangannya lembut, bukan hitam.
    float upward = surfaceData.normalWS.y * 0.5 + 0.5;
    builtinData.emissiveColor += surfaceData.baseColor * _LF_FoliageLift.rgb * lerp(0.55, 1.0, upward);
    // Pantulan langit pada ribuan helai daun membuat hijaunya kebiruan, jadi diredam.
    surfaceData.specularOcclusion *= 0.30;
#endif

    if (isRock > 0.5)
    {
        // Lumut di sisi atas batu, salju di dataran tinggi, abu di Lembah Abu.
        float noise = LumenfallNoise(positionWS.xz * 1.7) * 0.6 + LumenfallNoise(positionWS.xz * 6.1) * 0.4;
        float top = smoothstep(0.45, 0.80, surfaceData.normalWS.y + (noise - 0.5) * 0.55);
        float snow = smoothstep(108.0, 140.0, positionWS.y + noise * 14.0);
        float ash = 1.0 - smoothstep(150.0, 240.0, distance(positionWS.xz, float2(-590.0, 570.0)));
        float3 cover = lerp(float3(0.150, 0.270, 0.060), float3(0.105, 0.075, 0.115), ash);
        cover = lerp(cover, float3(0.86, 0.91, 1.00), snow * (1.0 - ash));
        surfaceData.baseColor = lerp(surfaceData.baseColor, cover * (0.8 + 0.4 * noise), top * lerp(0.80, 0.96, snow));
        surfaceData.baseColor *= lerp(1.0, 0.45, ash);
    }
}

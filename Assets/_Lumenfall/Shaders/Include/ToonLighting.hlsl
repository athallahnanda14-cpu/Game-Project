#ifndef LUMENFALL_TOON_LIGHTING_INCLUDED
#define LUMENFALL_TOON_LIGHTING_INCLUDED

#include "Assets/_Lumenfall/Shaders/Include/LumenfallGlobals.hlsl"

#define TOON_CLOTH 0
#define TOON_SKIN 1
#define TOON_METAL 2
#define TOON_HAIR 3
#define TOON_GEM 4
#define TOON_FLAT 5

struct ToonInput
{
    float3 albedo;
    float3 normalWS;
    float3 viewWS;
    float3 positionWS;   // posisi absolut
    float2 uv;
    float occlusion;
    float shadow;        // 1 = terkena cahaya
};

// Gradasi dua tingkat khas anime dengan tepi yang tegas namun tetap halus.
float3 ToonRamp(float3 albedo, float lighting, float isSkin, LumenfallLight light, out float lit)
{
    float edge0 = lerp(0.47, 0.40, isSkin);
    float edge1 = lerp(0.53, 0.50, isSkin);
    lit = smoothstep(edge0, edge1, lighting);
    float mid = smoothstep(lerp(0.20, 0.10, isSkin), lerp(0.34, 0.30, isSkin), lighting);
    float3 shade = albedo * lerp(_ShadeColor2.rgb, _ShadeColor1.rgb, mid);
    float3 tint = light.ambient + (light.color - light.ambient) * (0.55 + 0.45 * lit);
    return lerp(shade, albedo, lit) * tint;
}

float3 ToonPointLights(ToonInput input)
{
    float3 result = float3(0.0, 0.0, 0.0);
    [unroll]
    for (int i = 0; i < 4; i++)
    {
        float range = max(_LF_PointPosition[i].w, 0.01);
        float3 toLight = _LF_PointPosition[i].xyz - input.positionWS;
        float dist = length(toLight);
        float falloff = saturate(1.0 - dist / range);
        falloff *= falloff;
        float facing = smoothstep(0.25, 0.55, dot(input.normalWS, toLight / max(dist, 0.001)) * 0.5 + 0.5);
        result += _LF_PointColor[i].rgb * (falloff * facing);
    }
    return result * input.albedo;
}

float3 EvaluateToon(ToonInput input)
{
    LumenfallLight light = GetLumenfallLight();
    float3 albedo = input.albedo;
    float3 n = input.normalWS;
    float3 v = input.viewWS;
    float3 l = light.direction;
    int kind = (int)(_SurfaceKind + 0.5);

    float3 h = normalize(l + v);
    float nl = dot(n, l) * 0.5 + 0.5;
    float nh = saturate(dot(n, h));
    float nv = saturate(dot(n, v));
    float3 normalVS = TransformWorldToViewDir(n);
    float isSkin = kind == TOON_SKIN ? 1.0 : 0.0;

    float lighting = nl + (input.occlusion - 1.0) * 0.55;
    float shadowed = lerp(1.0, smoothstep(0.35, 0.65, input.shadow), _ReceiveShadow);
    lighting = min(lighting, lerp(lerp(0.30, 0.26, isSkin), 1.0, shadowed));

    float lit = 1.0;
    float3 color = ToonRamp(albedo, lighting, isSkin, light, lit);
    float3 evenTint = lerp(light.ambient, light.color, 0.6);
    float rimMask = 1.0;

    if (kind == TOON_FLAT)
    {
        color = albedo * evenTint;
        rimMask = 0.0;
    }
    else if (kind == TOON_METAL)
    {
        float r = normalVS.y * 0.62 - normalVS.x * 0.28;
        float band1 = smoothstep(0.05, 0.35, r);
        float band2 = smoothstep(-0.55, -0.30, r) * (1.0 - smoothstep(-0.30, -0.12, r));
        float highlight = smoothstep(0.55, 0.62, r) * (1.0 - smoothstep(0.78, 0.84, r));
        float3 dark = albedo * albedo * 0.55;
        float3 metal = lerp(dark, albedo, 0.25 + 0.75 * band1) + albedo * (band2 * 0.35);
        metal += highlight * (0.55 * albedo + 0.45);
        metal += pow(nh, 60.0) * 1.2;
        color = metal * (light.ambient + (light.color - light.ambient) * (0.6 + 0.4 * lit)) * (0.55 + 0.45 * input.occlusion);
    }
    else if (kind == TOON_HAIR)
    {
        float band = normalVS.y + (nv - 0.9) * 0.12;
        float ring = smoothstep(0.30, 0.40, band) * (1.0 - smoothstep(0.52, 0.60, band));
        ring *= 0.45 + 0.55 * (0.5 + 0.5 * sin(input.uv.x * 38.0));
        color += ring * (0.30 * albedo + 0.16) * _SpecStrength * (0.45 + 0.55 * lit) * input.occlusion * light.color;
    }
    else if (kind == TOON_GEM)
    {
        float glint = pow(nh, 30.0);
        float fresnel = (1.0 - nv) * (1.0 - nv);
        color = albedo * (0.45 + 0.8 * smoothstep(0.3, 0.8, normalVS.y * 0.5 + 0.5));
        color += glint + fresnel * 0.35 * albedo;
        color += smoothstep(0.6, 0.7, -normalVS.x * 0.5 - normalVS.y * 0.4 + 0.3) * albedo * 0.8;
        color *= evenTint;
    }
    else
    {
        float gloss = smoothstep(0.72, 0.98, pow(nh, 16.0)) * _SpecStrength;
        color += gloss * (0.55 * albedo + 0.035) * lit * light.color;
    }

    float rim = smoothstep(0.62, 0.80, 1.0 - nv) * smoothstep(0.35, 0.65, nl) * _RimStrength * input.occlusion * rimMask;
    color += rim * (0.35 * albedo + 0.10) * light.rim * lerp(0.35, 1.0, shadowed);
    // Sedikit di atas satu supaya kain putih tetap putih setelah melewati kurva warna.
    return (color + ToonPointLights(input)) * 1.16;
}

#endif

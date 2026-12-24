#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/BuiltinUtilities.hlsl"
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/MaterialUtilities.hlsl"
#include "Assets/_Lumenfall/Shaders/Include/LumenfallGlobals.hlsl"

float VfxFbm(float2 p)
{
    return LumenfallNoise(p) * 0.55 + LumenfallNoise(p * 2.13 + 7.1) * 0.30 + LumenfallNoise(p * 4.31 + 3.7) * 0.15;
}

float VfxStar(float2 p, float thickness)
{
    float2 a = abs(p);
    float arm = thickness / max(a.x * a.y * 34.0 + 0.02, 0.0001);
    return saturate(arm * 0.045) * saturate(1.0 - length(p));
}

// Mengembalikan x: kepekatan warna, y: inti putih yang lebih terang.
float2 VfxShape(int shape, float2 uv, float progress, float seed)
{
    float2 p = uv * 2.0 - 1.0;
    float r = length(p);
    float angle = atan2(p.y, p.x);
    float time = _TimeParameters.x;
    float body = 0.0;
    float core = 0.0;

    if (shape == 0)
    {
        float falloff = saturate(1.0 - r);
        body = falloff * falloff;
        core = smoothstep(0.55, 1.0, falloff);
    }
    else if (shape == 1)
    {
        body = smoothstep(0.16, 0.0, abs(r - 0.82)) * saturate((1.0 - r) * 14.0);
        core = smoothstep(0.04, 0.0, abs(r - 0.84));
    }
    else if (shape == 2)
    {
        float shapeWidth = saturate(1.0 - abs(p.x)) * 0.55;
        body = smoothstep(shapeWidth, 0.0, abs(p.y)) * saturate(1.0 - abs(p.x));
        core = smoothstep(shapeWidth * 0.45, 0.0, abs(p.y)) * saturate(1.0 - abs(p.x));
    }
    else if (shape == 3)
    {
        body = VfxStar(p, 1.0) + saturate(1.0 - r * 1.6) * 0.5;
        core = VfxStar(p, 0.35);
    }
    else if (shape == 4)
    {
        // Jejak senjata: u dari ujung lama ke ujung baru, v dari pangkal ke ujung bilah.
        float age = uv.x;
        float streak = VfxFbm(float2(uv.x * 3.0 - time * 2.0 + seed, uv.y * 13.0));
        float edge = smoothstep(0.0, 0.55, uv.y) * smoothstep(1.0, 0.93, uv.y);
        body = edge * age * age * lerp(0.45, 1.25, streak);
        core = smoothstep(0.80, 0.96, uv.y) * smoothstep(1.0, 0.97, uv.y) * age * age;
    }
    else if (shape == 5)
    {
        // Penanda serangan musuh: tepi tetap, isi membesar sesuai progres.
        float rim = smoothstep(0.045, 0.0, abs(r - 0.965));
        float inside = step(r, 0.97);
        float fill = smoothstep(progress + 0.015, progress - 0.015, r) * inside;
        float sweep = smoothstep(0.05, 0.0, abs(r - progress)) * inside;
        body = rim * 0.95 + fill * 0.34 + inside * 0.13 + sweep * 0.7;
        core = rim * 0.35 + sweep * 0.45;
    }
    else if (shape == 6)
    {
        float across = saturate(1.0 - abs(p.y));
        float flow = VfxFbm(float2(uv.x * 5.0 - time * 6.0 + seed, uv.y * 4.0));
        float tips = smoothstep(0.0, 0.06, uv.x) * smoothstep(1.0, 0.86, uv.x);
        body = across * across * lerp(0.5, 1.3, flow) * tips;
        core = smoothstep(0.62, 0.92, across) * tips;
    }
    else if (shape == 7)
    {
        float cloud = VfxFbm(p * 1.9 + seed + time * 0.25);
        body = smoothstep(0.25, 0.85, saturate(1.05 - r) * (0.55 + cloud * 0.9));
        core = 0.0;
    }
    else if (shape == 8)
    {
        // Penanda serangan lurus.
        float2 border = min(uv, 1.0 - uv);
        float rim = smoothstep(0.035, 0.0, min(border.x, border.y * 0.35));
        float fill = step(uv.y, progress);
        float chevron = smoothstep(0.35, 0.5, frac((uv.y - abs(p.x) * 0.10) * 7.0 - time * 2.0));
        body = rim * 0.9 + fill * 0.35 + chevron * 0.15 + 0.10;
        core = rim * 0.3 + smoothstep(0.03, 0.0, abs(uv.y - progress)) * 0.5;
    }
    else if (shape == 9)
    {
        float2 q = float2(p.x, p.y * (1.7 + p.x * 0.7));
        body = smoothstep(0.92, 0.80, length(q));
        core = smoothstep(0.10, 0.0, abs(q.y)) * body * 0.4;
    }
    else if (shape == 10)
    {
        float wobble = (VfxFbm(float2(angle * 2.4, seed + time)) - 0.5) * 0.16;
        float ring = abs(r - 0.78 + wobble);
        body = smoothstep(0.26, 0.0, ring) * saturate((1.0 - r) * 6.0);
        core = smoothstep(0.05, 0.0, ring);
    }
    else
    {
        // Lingkaran rune yang berputar pelan untuk skill dan titik teleportasi.
        float spin = angle + time * 0.35;
        float outer = smoothstep(0.022, 0.0, abs(r - 0.94)) + smoothstep(0.012, 0.0, abs(r - 0.88));
        float inner = smoothstep(0.014, 0.0, abs(r - 0.58));
        float glyph = step(0.42, frac(spin * 12.0 / 6.2831853)) * step(0.71, r) * step(r, 0.82);
        glyph *= step(0.38, LumenfallHash(float2(floor(spin * 48.0 / 6.2831853), floor(r * 40.0) + seed)));
        float a = -time * 0.35 + angle;
        float squareA = cos(floor(0.5 + a / 1.5707963) * 1.5707963 - a) * r;
        float b = a + 0.7853982;
        float squareB = cos(floor(0.5 + b / 1.5707963) * 1.5707963 - b) * r;
        float lines = (smoothstep(0.012, 0.0, abs(squareA - 0.41)) + smoothstep(0.012, 0.0, abs(squareB - 0.41))) * step(r, 0.585);
        body = saturate(outer + inner + glyph + lines) + saturate(1.0 - r) * 0.10;
        core = saturate(outer + lines) * 0.35;
    }
    return float2(saturate(body), saturate(core));
}

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData)
{
    int shape = (int)(_Shape + 0.5);
    float2 value = VfxShape(shape, input.texCoord0.xy, _Progress, _Seed);

    float fade = 1.0;
    if (_SoftDistance > 0.001)
    {
        float sceneDepth = LinearEyeDepth(LoadCameraDepth(posInput.positionSS), _ZBufferParams);
        fade = saturate((sceneDepth - posInput.linearDepth) / _SoftDistance);
    }

    float3 tint = _Tint.rgb * input.color.rgb;
    float alpha = value.x * input.color.a * _Tint.a * fade;
    surfaceData.color = (tint + value.y * 0.65) * _Intensity;
    // Puncak kecerahan dilunakkan sambil menjaga perbandingan warnanya, jadi api tetap jingga dan tidak menjadi putih.
    float peak = max(surfaceData.color.r, max(surfaceData.color.g, surfaceData.color.b));
    if (peak > 1.0) surfaceData.color *= (1.0 + 1.25 * (1.0 - exp((1.0 - peak) / 1.25))) / peak;
    surfaceData.normalWS = float3(0.0, 0.0, 0.0);

    ZERO_BUILTIN_INITIALIZE(builtinData);
    builtinData.opacity = saturate(alpha);
    ApplyDebugToBuiltinData(builtinData);
}

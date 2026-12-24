#ifndef LUMENFALL_GLOBALS_INCLUDED
#define LUMENFALL_GLOBALS_INCLUDED

// Nilai global yang diisi oleh LightingDirector.cs setiap frame.
// Komponen w pada _LF_SunColor bernilai 1 ketika permainan mengisi data ini;
// saat nol (misalnya pratinjau di editor) shader memakai cahaya siang bawaan.
float4 _LF_SunDirection;      // xyz: arah menuju matahari atau bulan
float4 _LF_SunColor;          // rgb: warna cahaya utama, w: penanda aktif
float4 _LF_AmbientColor;      // rgb: warna cahaya sekitar
float4 _LF_RimColor;          // rgb: warna cahaya tepi
float4 _LF_Wind;              // xy: arah angin, z: kekuatan, w: kecepatan
float4 _LF_PlayerPosition;    // xyz: posisi dunia pemain, w: radius rumput rebah
float4 _LF_PointPosition[4];  // xyz: posisi dunia, w: jangkauan
float4 _LF_PointColor[4];     // rgb: warna

struct LumenfallLight
{
    float3 direction;
    float3 color;
    float3 ambient;
    float3 rim;
};

LumenfallLight GetLumenfallLight()
{
    LumenfallLight light;
    if (_LF_SunColor.w > 0.5)
    {
        light.direction = normalize(_LF_SunDirection.xyz);
        light.color = _LF_SunColor.rgb;
        light.ambient = _LF_AmbientColor.rgb;
        light.rim = _LF_RimColor.rgb;
    }
    else
    {
        light.direction = normalize(float3(-0.45, 0.62, 0.55));
        light.color = float3(1.0, 0.985, 0.96);
        light.ambient = float3(0.93, 0.95, 1.02);
        light.rim = float3(1.0, 1.0, 1.0);
    }
    return light;
}

float LumenfallHash(float2 p)
{
    float3 p3 = frac(float3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float LumenfallNoise(float2 p)
{
    float2 cell = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = LumenfallHash(cell);
    float b = LumenfallHash(cell + float2(1.0, 0.0));
    float c = LumenfallHash(cell + float2(0.0, 1.0));
    float d = LumenfallHash(cell + float2(1.0, 1.0));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

#endif

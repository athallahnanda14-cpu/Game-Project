// Pembungkus lapisan TerrainLit milik HDRP. Tambahannya:
// variasi warna berskala besar, tekstur yang melebar di kejauhan supaya tidak tampak berulang,
// tebing yang diproyeksikan dari samping, dan pasir basah di garis pantai.
#define TerrainLitShade TerrainLitShadeDefault
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/TerrainLit/TerrainLit_Splatmap.hlsl"
#undef TerrainLitShade

#include "Assets/_Lumenfall/Shaders/Include/LumenfallGlobals.hlsl"

#define LF_TERRAIN_SIZE 2048.0
#define LF_TERRAIN_BASE -40.0
#define LF_CLIFF_TILE 12.0

#if defined(ENABLE_TERRAIN_PERPIXEL_NORMAL) && !defined(SHADER_STAGE_RAY_TRACING)
    #define LF_TERRAIN_SHAPE
#endif

void BlendTerrain(inout TerrainLitSurfaceData base, TerrainLitSurfaceData other, float amount)
{
    base.albedo = lerp(base.albedo, other.albedo, amount);
    base.normalData = lerp(base.normalData, other.normalData, amount);
    base.smoothness = lerp(base.smoothness, other.smoothness, amount);
    base.metallic = lerp(base.metallic, other.metallic, amount);
    base.ao = lerp(base.ao, other.ao, amount);
}

#ifdef LF_TERRAIN_SHAPE
// Lapisan batu (indeks 3) diproyeksikan dari sumbu X dan Z sehingga tebing curam tidak melar.
TerrainLitSurfaceData CliffSurface(float3 position, float3 normal, float tile)
{
    TerrainLitSurfaceData cliff;
    InitializeTerrainLitSurfaceData(cliff);
    float2 weight = pow(abs(normal.xz) + 0.0001, 3.0);
    weight /= weight.x + weight.y;
    float2 sideX = position.zy / tile;
    float2 sideZ = position.xy / tile;
    float2 dxX = ddx(sideX);
    float2 dyX = ddy(sideX);
    float2 dxZ = ddx(sideZ);
    float2 dyZ = ddy(sideZ);
    cliff.albedo = SAMPLE_TEXTURE2D_GRAD(_Splat3, sampler_Splat0, sideX, dxX, dyX).rgb * weight.x
                 + SAMPLE_TEXTURE2D_GRAD(_Splat3, sampler_Splat0, sideZ, dxZ, dyZ).rgb * weight.y;
    float4 mask = SAMPLE_TEXTURE2D_GRAD(_Mask3, sampler_Splat0, sideX, dxX, dyX) * weight.x
                + SAMPLE_TEXTURE2D_GRAD(_Mask3, sampler_Splat0, sideZ, dxZ, dyZ) * weight.y;
    cliff.ao = mask.g;
    cliff.smoothness = mask.a * 0.7;
#ifdef _NORMALMAP
    float2 bumpX = SampleNormalGrad(_Normal3, sampler_Splat0, sideX, dxX, dyX, 1.2).xy;
    float2 bumpZ = SampleNormalGrad(_Normal3, sampler_Splat0, sideZ, dxZ, dyZ, 1.2).xy;
    float3 gradient = float3(bumpZ.x * weight.y, bumpX.y * weight.x + bumpZ.y * weight.y, bumpX.x * weight.x);
    float3 tangent = normalize(cross(normal, float3(0.0, 0.0, 1.0)));
    float3 bitangent = -cross(normal, tangent);
    cliff.normalData = float3(dot(gradient, tangent), dot(gradient, bitangent), 0.0);
#endif
    return cliff;
}
#endif

void TerrainLitShade(float2 uv, inout TerrainLitSurfaceData surfaceData)
{
    float2 plane = (uv - 0.5) * LF_TERRAIN_SIZE;
    TerrainSplatBlend(uv, uv, surfaceData);

#if !defined(SHADER_STAGE_RAY_TRACING)
    // Dari jarak menengah, lapisan yang sama dicampur dengan ukuran lima kali lebih lebar.
    float spread = smoothstep(16.0, 90.0, distance(plane, _WorldSpaceCameraPos.xz)) * 0.72;
    TerrainLitSurfaceData wide;
    InitializeTerrainLitSurfaceData(wide);
    TerrainSplatBlend(uv, uv * 0.19 + 0.031, wide);
    BlendTerrain(surfaceData, wide, spread);
#endif

    // Bercak lebar seperti sapuan kuas, agar padang dan bukit tidak berwarna rata.
    float broad = LumenfallNoise(plane / 83.0);
    float medium = LumenfallNoise(plane / 27.0 + 31.7);
    float small = LumenfallNoise(plane / 7.3 + 7.1);
    float tone = broad * 0.46 + medium * 0.34 + small * 0.20;

#ifdef LF_TERRAIN_SHAPE
    float2 texel = (uv / _TerrainHeightmapRecipSize.zw + 0.5) * _TerrainHeightmapRecipSize.xy;
    float3 normal = normalize(SAMPLE_TEXTURE2D(_TerrainNormalmapTexture, sampler_TerrainNormalmapTexture, texel).rgb * 2.0 - 1.0);
    float height = UnpackHeightmap(SAMPLE_TEXTURE2D_LOD(_TerrainHeightmapTexture, s_linear_clamp_sampler, texel, 0)) * _TerrainHeightmapScale.y + LF_TERRAIN_BASE;
    float rock = SAMPLE_TEXTURE2D(_Control0, sampler_Control0, uv).a;
    float steep = saturate(smoothstep(0.80, 0.64, normal.y) * saturate(rock * 1.6) + smoothstep(0.66, 0.50, normal.y));
    float3 position = float3(plane.x, height, plane.y);
    TerrainLitSurfaceData cliff = CliffSurface(position, normal, LF_CLIFF_TILE);
    // Tebing yang jauh memakai pola batu yang jauh lebih besar supaya gunung tidak tampak bermotif.
    float away = smoothstep(35.0, 190.0, distance(plane, _WorldSpaceCameraPos.xz));
    BlendTerrain(cliff, CliffSurface(position + 17.0, normal, LF_CLIFF_TILE * 4.6), away * 0.85);
    // Dari dekat, retakan yang lebih halus ditambahkan agar batu tidak tampak buram.
    float close = 1.0 - smoothstep(6.0, 26.0, distance(position, _WorldSpaceCameraPos));
    BlendTerrain(cliff, CliffSurface(position + 5.3, normal, LF_CLIFF_TILE * 0.24), close * 0.55);
    // Lapisan sedimen tipis mengikuti ketinggian.
    float strata = LumenfallNoise(float2(height * 0.23 + medium * 1.3, broad * 3.0));
    cliff.albedo *= lerp(0.82, 1.14, strata);
    BlendTerrain(surfaceData, cliff, steep);
#endif

    float green = saturate((surfaceData.albedo.g - max(surfaceData.albedo.r, surfaceData.albedo.b)) * 9.0);
    surfaceData.albedo *= lerp(float3(0.86, 0.86, 0.90), float3(1.13, 1.12, 1.04), tone);
    float dry = smoothstep(0.52, 0.86, LumenfallNoise(plane / 46.0 + 90.3)) * green;
    surfaceData.albedo = lerp(surfaceData.albedo, surfaceData.albedo * float3(1.34, 1.08, 0.62), dry * 0.55);

#ifdef LF_TERRAIN_SHAPE
    float wet = smoothstep(1.15, 0.15, height + (small - 0.5) * 0.5) * step(-39.0, height);
    surfaceData.albedo *= lerp(1.0, 0.62, wet);
    surfaceData.smoothness = lerp(surfaceData.smoothness, 0.78, wet * 0.8);
#endif
}

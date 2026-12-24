// Atribut dan varying yang dibutuhkan setiap pass karakter.
#ifndef SHADERPASS
#error Undefine_SHADERPASS
#endif

#define ATTRIBUTES_NEED_TEXCOORD0
#define VARYINGS_NEED_TEXCOORD0

#if (SHADERPASS == SHADERPASS_FORWARD_UNLIT)
    #define LUMENFALL_TOON_LIT
    #define ATTRIBUTES_NEED_NORMAL
    #define ATTRIBUTES_NEED_TANGENT
    #define ATTRIBUTES_NEED_COLOR
    #define VARYINGS_NEED_POSITION_WS
    #define VARYINGS_NEED_TANGENT_TO_WORLD
    #define VARYINGS_NEED_COLOR
    #define VARYINGS_NEED_CULLFACE
#elif (SHADERPASS == SHADERPASS_MOTION_VECTORS)
    #define VARYINGS_NEED_POSITION_WS
#endif

#if (SHADERPASS >= SHADERPASS_RAYTRACING) && (SHADERPASS <= SHADERPASS_RAY_TRACING_DEBUG)
    #define LUMENFALL_TOON_RAYTRACING
    #define LUMENFALL_TOON_LIT
#endif

#ifdef LUMENFALL_OUTLINE
    #ifndef ATTRIBUTES_NEED_NORMAL
        #define ATTRIBUTES_NEED_NORMAL
    #endif
    #ifndef ATTRIBUTES_NEED_COLOR
        #define ATTRIBUTES_NEED_COLOR
    #endif
    #define HAVE_MESH_MODIFICATION
#endif

#ifndef LUMENFALL_TOON_RAYTRACING
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/ShaderPass/VaryingMesh.hlsl"
#endif

#if defined(LUMENFALL_OUTLINE) && !defined(LUMENFALL_TOON_RAYTRACING)
// Garis tepi: badan mesh digembungkan mengikuti normal. Lebar mengikuti warna vertex hijau
// dan dibuat hampir tetap di layar agar garis tidak menebal saat kamera mendekat.
AttributesMesh ApplyMeshModification(AttributesMesh input, float3 timeParameters)
{
    float3 positionRWS = TransformObjectToWorld(input.positionOS);
    float viewDistance = length(positionRWS);
    float width = _OutlineWidth * input.color.g * clamp(viewDistance * 0.55, 0.25, 5.0);
    float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
    input.positionOS = TransformWorldToObject(positionRWS + normalWS * width);
    return input;
}
#endif

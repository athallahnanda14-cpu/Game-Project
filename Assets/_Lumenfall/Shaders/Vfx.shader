// Shader partikel dan efek tempur. Semua bentuk digambar secara prosedural sehingga
// tajam di resolusi berapa pun dan tidak membutuhkan berkas tekstur.
Shader "Lumenfall/VFX"
{
    Properties
    {
        // 0 lingkaran, 1 cincin, 2 percikan, 3 bintang, 4 tebasan, 5 penanda, 6 sinar, 7 asap, 8 jalur, 9 kelopak, 10 gelombang, 11 rune
        [IntRange] _Shape("Bentuk", Range(0, 11)) = 0
        [HDR] _Tint("Warna", Color) = (1, 1, 1, 1)
        _Intensity("Kekuatan", Float) = 1
        _Progress("Progres", Range(0, 1)) = 0
        _SoftDistance("Jarak Halus", Float) = 0.35
        _Seed("Benih", Float) = 0
        [Enum(Alpha, 0, Aditif, 1)] _BlendMode("Mode Campur", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend("Blend Sumber", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("Blend Tujuan", Float) = 1
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("Uji Kedalaman", Float) = 4
        [HideInInspector] _MainTex("Albedo", 2D) = "white" {}
        [HideInInspector] _Color("Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _Cutoff("Alpha Cutoff", Range(0, 1)) = 0.5
    }

    HLSLINCLUDE
    #pragma target 4.5
    #define _SURFACE_TYPE_TRANSPARENT

    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/ShaderPass/FragInputs.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/ShaderPass/ShaderPass.cs.hlsl"

    CBUFFER_START(UnityPerMaterial)
    float4 _Tint;
    float _Shape;
    float _Intensity;
    float _Progress;
    float _SoftDistance;
    float _Seed;
    float _BlendMode;
    CBUFFER_END

    int _ObjectId;
    int _PassValue;
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "RenderType" = "HDUnlitShader" "Queue" = "Transparent" }

        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }

            Blend [_SrcBlend] [_DstBlend], One One
            ZWrite Off
            ZTest [_ZTest]
            Cull Off

            HLSLPROGRAM
            #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY

            #ifdef DEBUG_DISPLAY
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Debug/DebugDisplay.hlsl"
            #endif

            #define SHADERPASS SHADERPASS_FORWARD_UNLIT
            #define ATTRIBUTES_NEED_TEXCOORD0
            #define ATTRIBUTES_NEED_COLOR
            #define VARYINGS_NEED_POSITION_WS
            #define VARYINGS_NEED_TEXCOORD0
            #define VARYINGS_NEED_COLOR

            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Material.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Unlit/Unlit.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/ShaderPass/VaryingMesh.hlsl"
            #include "Assets/_Lumenfall/Shaders/Include/VfxData.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/ShaderPass/ShaderPassForwardUnlit.hlsl"

            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }

    FallBack "Hidden/HDRP/FallbackError"
}

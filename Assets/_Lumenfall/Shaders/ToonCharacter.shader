// Shader anime untuk karakter, musuh, dan senjata. Berjalan di HDRP lengkap dengan bayangan,
// motion vector untuk DLSS, dan pass ray tracing.
Shader "Lumenfall/ToonCharacter"
{
    Properties
    {
        [MainTexture] _BaseMap("Tekstur Dasar", 2D) = "white" {}
        [MainColor] _BaseColor("Warna Dasar", Color) = (1, 1, 1, 1)
        [Enum(Kain, 0, Kulit, 1, Logam, 2, Rambut, 3, Permata, 4, Datar, 5)] _SurfaceKind("Jenis Permukaan", Float) = 0
        _ShadeColor1("Pengali Bayangan 1", Vector) = (0.62, 0.58, 0.72, 1)
        _ShadeColor2("Pengali Bayangan 2", Vector) = (0.42, 0.38, 0.56, 1)
        _SpecStrength("Kilau", Range(0, 2)) = 0.4
        _RimStrength("Cahaya Tepi", Range(0, 2)) = 0.6
        _ReceiveShadow("Terima Bayangan", Range(0, 1)) = 0.85

        [Header(Emisi)]
        _EmissionMap("Tekstur Emisi", 2D) = "black" {}
        [ToggleUI] _UseEmissionMap("Pakai Tekstur Emisi", Float) = 0
        _EmissionStrength("Kekuatan Emisi", Float) = 0
        [HDR] _GlowColor("Warna Pendar", Color) = (0, 0, 0, 1)

        [Header(Efek)]
        _FlashColor("Kilat Kena Serangan", Color) = (1, 1, 1, 0)
        [HDR] _AuraColor("Aura", Color) = (0, 0, 0, 0)
        _Dissolve("Larut", Range(0, 1)) = 0
        [HDR] _DissolveEdgeColor("Tepi Larut", Color) = (1, 0.6, 0.2, 1)
        _Dither("Transparansi Titik", Range(0, 1)) = 0

        [Header(Garis Tepi)]
        _OutlineColor("Warna Garis", Color) = (0.12, 0.08, 0.12, 1)
        _OutlineWidth("Lebar Garis (meter)", Range(0, 0.01)) = 0.0016

        [Header(Status Render)]
        [Toggle(_ALPHATEST_ON)] _AlphaCutoffEnable("Potong Alpha", Float) = 0
        _AlphaCutoff("Batas Alpha", Range(0, 1)) = 0.4
        [Enum(UnityEngine.Rendering.CullMode)] _CullMode("Sisi Tersembunyi", Float) = 2

        [HideInInspector] _StencilRef("_StencilRef", Int) = 0
        [HideInInspector] _StencilWriteMask("_StencilWriteMask", Int) = 3
        [HideInInspector] _StencilRefDepth("_StencilRefDepth", Int) = 0
        [HideInInspector] _StencilWriteMaskDepth("_StencilWriteMaskDepth", Int) = 8
        [HideInInspector] _StencilRefMV("_StencilRefMV", Int) = 32
        [HideInInspector] _StencilWriteMaskMV("_StencilWriteMaskMV", Int) = 32
        [HideInInspector] _MainTex("Albedo", 2D) = "white" {}
        [HideInInspector] _Color("Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _Cutoff("Alpha Cutoff", Range(0, 1)) = 0.5
    }

    HLSLINCLUDE
    #pragma target 4.5
    #pragma shader_feature_local _ALPHATEST_ON

    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/ShaderPass/FragInputs.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/ShaderPass/ShaderPass.cs.hlsl"
    #include "Assets/_Lumenfall/Shaders/Include/ToonProperties.hlsl"
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "RenderType" = "HDUnlitShader" "Queue" = "Geometry" }

        Pass
        {
            Name "SceneSelectionPass"
            Tags { "LightMode" = "SceneSelectionPass" }

            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch
            #pragma multi_compile_instancing
            #define SCENESELECTIONPASS
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/PickingSpaceTransforms.hlsl"
            #define SHADERPASS SHADERPASS_DEPTH_ONLY
            #include "Assets/_Lumenfall/Shaders/Include/ToonRasterPass.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/ShaderPass/ShaderPassDepthOnly.hlsl"

            #pragma vertex Vert
            #pragma fragment Frag
            #pragma editor_sync_compilation
            ENDHLSL
        }

        Pass
        {
            Name "DepthForwardOnly"
            Tags { "LightMode" = "DepthForwardOnly" }

            Stencil
            {
                WriteMask [_StencilWriteMaskDepth]
                Ref [_StencilRefDepth]
                Comp Always
                Pass Replace
            }

            Cull [_CullMode]
            ZWrite On

            HLSLPROGRAM
            #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ WRITE_MSAA_DEPTH
            #define SHADERPASS SHADERPASS_DEPTH_ONLY
            #include "Assets/_Lumenfall/Shaders/Include/ToonRasterPass.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/ShaderPass/ShaderPassDepthOnly.hlsl"

            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }

        Pass
        {
            Name "MotionVectors"
            Tags { "LightMode" = "MotionVectors" }

            Stencil
            {
                WriteMask [_StencilWriteMaskMV]
                Ref [_StencilRefMV]
                Comp Always
                Pass Replace
            }

            Cull [_CullMode]
            ZWrite On

            HLSLPROGRAM
            #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ WRITE_MSAA_DEPTH
            #define SHADERPASS SHADERPASS_MOTION_VECTORS
            #include "Assets/_Lumenfall/Shaders/Include/ToonRasterPass.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/ShaderPass/ShaderPassMotionVectors.hlsl"

            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }

        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }

            Stencil
            {
                WriteMask [_StencilWriteMask]
                Ref [_StencilRef]
                Comp Always
                Pass Replace
            }

            Cull [_CullMode]
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY
            #pragma multi_compile_fragment DIRECTIONAL_SHADOW_LOW DIRECTIONAL_SHADOW_MEDIUM DIRECTIONAL_SHADOW_HIGH

            #ifdef DEBUG_DISPLAY
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Debug/DebugDisplay.hlsl"
            #endif

            #define SHADERPASS SHADERPASS_FORWARD_UNLIT
            #include "Assets/_Lumenfall/Shaders/Include/ToonRasterPass.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/ShaderPass/ShaderPassForwardUnlit.hlsl"

            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            Cull [_CullMode]
            ZClip [_ZClip]
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch
            #pragma multi_compile_instancing

            #define SHADERPASS SHADERPASS_SHADOWS
            #include "Assets/_Lumenfall/Shaders/Include/ToonRasterPass.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/ShaderPass/ShaderPassDepthOnly.hlsl"

            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }

        Pass
        {
            Name "IndirectDXR"
            Tags { "LightMode" = "IndirectDXR" }

            HLSLPROGRAM
            #pragma only_renderers d3d11 xboxseries ps5
            #pragma raytracing surface_shader
            #pragma multi_compile _ DEBUG_DISPLAY
            #define SHADERPASS SHADERPASS_RAYTRACING_INDIRECT
            #include "Assets/_Lumenfall/Shaders/Include/ToonRayPass.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/ShaderPass/ShaderPassRaytracingIndirect.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ForwardDXR"
            Tags { "LightMode" = "ForwardDXR" }

            HLSLPROGRAM
            #pragma only_renderers d3d11 xboxseries ps5
            #pragma raytracing surface_shader
            #pragma multi_compile _ DEBUG_DISPLAY
            #define SHADERPASS SHADERPASS_RAYTRACING_FORWARD
            #include "Assets/_Lumenfall/Shaders/Include/ToonRayPass.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/ShaderPass/ShaderPassRaytracingForward.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "GBufferDXR"
            Tags { "LightMode" = "GBufferDXR" }

            HLSLPROGRAM
            #pragma only_renderers d3d11 xboxseries ps5
            #pragma raytracing surface_shader

            #define SHADERPASS SHADERPASS_RAYTRACING_GBUFFER
            #include "Assets/_Lumenfall/Shaders/Include/ToonRayPass.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/ShaderPass/ShaderPassRaytracingGBuffer.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "VisibilityDXR"
            Tags { "LightMode" = "VisibilityDXR" }

            HLSLPROGRAM
            #pragma only_renderers d3d11 xboxseries ps5
            #pragma raytracing surface_shader
            #pragma multi_compile _ TRANSPARENT_COLOR_SHADOW
            #define SHADERPASS SHADERPASS_RAYTRACING_VISIBILITY
            #include "Assets/_Lumenfall/Shaders/Include/ToonRayPass.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/ShaderPass/ShaderPassRaytracingVisibility.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "PathTracingDXR"
            Tags { "LightMode" = "PathTracingDXR" }

            HLSLPROGRAM
            #pragma only_renderers d3d11 xboxseries ps5
            #pragma raytracing surface_shader
            #define SHADER_UNLIT
            #define HAS_LIGHTLOOP
            #define SHADERPASS SHADERPASS_PATH_TRACING
            #include "Assets/_Lumenfall/Shaders/Include/ToonRayPass.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/ShaderPass/ShaderPassPathTracing.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/HDRP/FallbackError"
}

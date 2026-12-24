using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.NVIDIA;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Lumenfall.EditorTools
{
    /// <summary>Menyetel HDRP, DLSS, ray tracing, dan pengaturan pemain sesuai kebutuhan Lumenfall.</summary>
    internal static class ProjectConfigurator
    {
        public static void Apply(SetupReport report)
        {
            ConfigurePlayer();
            HDRenderPipelineAsset asset = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(ProjectPaths.PipelineAsset);
            if (asset == null)
            {
                report.Warn("Aset HDRP tidak ditemukan, dibuat ulang di " + ProjectPaths.PipelineAsset);
                asset = ProjectPaths.Save(ScriptableObject.CreateInstance<HDRenderPipelineAsset>(), ProjectPaths.PipelineAsset);
            }
            ConfigurePipeline(asset);
            Assign(asset);
            HideWizard();
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Semua yang diperiksa HDRP Wizard sudah diatur di sini, jadi jendelanya ditutup dan tidak muncul lagi
        /// setiap kali proyek dibuka. Kelasnya internal di paket HDRP, karena itu dicari lewat refleksi.
        /// </summary>
        private static void HideWizard()
        {
            Assembly package = System.AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(item => item.GetName().Name == "Unity.RenderPipelines.HighDefinition.Editor");
            System.Type settings = package?.GetType("UnityEditor.Rendering.HighDefinition.HDUserSettings");
            settings?.GetProperty("wizardIsStartPopup", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.SetValue(null, false);
            foreach (EditorWindow window in Resources.FindObjectsOfTypeAll<EditorWindow>())
            {
                if (window.GetType().Name == "HDWizard") window.Close();
            }
        }

        private static void ConfigurePlayer()
        {
            if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;
            GraphicsDeviceType[] wanted = { GraphicsDeviceType.Direct3D12 };
            if (!PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64).SequenceEqual(wanted))
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, wanted);
            }
        }

        private static void Assign(HDRenderPipelineAsset asset)
        {
            if (GraphicsSettings.defaultRenderPipeline != asset) GraphicsSettings.defaultRenderPipeline = asset;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                if (QualitySettings.GetRenderPipelineAssetAt(i) == asset) continue;
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            if (QualitySettings.GetQualityLevel() != current) QualitySettings.SetQualityLevel(current, false);
        }

        private static void ConfigurePipeline(HDRenderPipelineAsset asset)
        {
            RenderPipelineSettings settings = asset.currentPlatformRenderPipelineSettings;

            settings.supportedLitShaderMode = RenderPipelineSettings.SupportedLitShaderMode.DeferredOnly;
            settings.colorBufferFormat = RenderPipelineSettings.ColorBufferFormat.R16G16B16A16;
            settings.lightProbeSystem = RenderPipelineSettings.LightProbeSystem.LegacyLightProbes;
            settings.supportShadowMask = false;
            settings.supportSSR = true;
            settings.supportSSRTransparent = true;
            settings.supportSSAO = true;
            settings.supportSSGI = true;
            settings.supportSubsurfaceScattering = true;
            settings.supportVolumetrics = true;
            settings.supportVolumetricClouds = true;
            settings.supportMotionVectors = true;
            settings.supportTransparentDepthPrepass = true;
            settings.supportTransparentBackface = true;
            settings.supportDecals = true;
            settings.supportTerrainHole = false;

            settings.supportWater = true;
            settings.waterSimulationResolution = WaterSimulationResolution.High256;
            settings.supportWaterDecals = true;

            settings.supportRayTracing = true;
            settings.supportVFXRayTracing = false;
            settings.supportedRayTracingMode = RenderPipelineSettings.SupportedRayTracingMode.Both;

            settings.lightLoopSettings.skyReflectionSize = SkyResolution.SkyResolution128;
            settings.hdShadowInitParams.supportScreenSpaceShadows = true;
            settings.hdShadowInitParams.maxScreenSpaceShadowSlots = 4;
            settings.hdShadowInitParams.maxDirectionalShadowMapResolution = 4096;
            settings.hdShadowInitParams.directionalShadowsDepthBits = DepthBits.Depth32;
            settings.hdShadowInitParams.directionalShadowFilteringQuality = HDShadowFilteringQuality.Medium;

            // Pantulan ray tracing hanya untuk permukaan yang benar-benar mengilap: marmer, logam, kaca, dan air di dekat pemain.
            const int Medium = (int)ScalableSettingLevelParameter.Level.Medium;
            settings.lightingQualitySettings.RTRMinSmoothness[Medium] = 0.70f;
            settings.lightingQualitySettings.RTRSmoothnessFadeStart[Medium] = 0.78f;

            GlobalDynamicResolutionSettings upscaling = settings.dynamicResolutionSettings;
            upscaling.enabled = true;
            upscaling.useMipBias = true;
            upscaling.advancedUpscalerNames = new List<string> { AdvancedUpscalers.DLSS.ToString() };
            upscaling.DLSSUseOptimalSettings = true;
            upscaling.DLSSPerfQualitySetting = 2;
            // Model transformer menjaga karakter yang bergerak cepat tetap tajam.
            upscaling.DLSSRenderPresetForQuality = (uint)DLSSPreset.Preset_K;
            upscaling.DLSSRenderPresetForBalanced = (uint)DLSSPreset.Preset_K;
            upscaling.DLSSRenderPresetForDLAA = (uint)DLSSPreset.Preset_K;
            upscaling.DLSSRenderPresetForPerformance = (uint)DLSSPreset.Preset_M;
            upscaling.DLSSRenderPresetForUltraPerformance = (uint)DLSSPreset.Preset_L;
            upscaling.DLSSInjectionPoint = DynamicResolutionHandler.UpsamplerScheduleType.BeforePost;
            upscaling.TAAUInjectionPoint = DynamicResolutionHandler.UpsamplerScheduleType.BeforePost;
            upscaling.dynResType = DynamicResolutionType.Hardware;
            upscaling.upsampleFilter = DynamicResUpscaleFilter.TAAU;
            upscaling.forceResolution = false;
            upscaling.forcedPercentage = 100f;
            upscaling.minPercentage = 33f;
            upscaling.maxPercentage = 100f;
            upscaling.lowResVolumetricCloudsMinimumThreshold = 50f;
            upscaling.rayTracingHalfResThreshold = 40f;
            settings.dynamicResolutionSettings = upscaling;

            GlobalPostProcessSettings finishing = settings.postProcessSettings;
            finishing.lutSize = ToneFactory.Size;
            settings.postProcessSettings = finishing;

            asset.currentPlatformRenderPipelineSettings = settings;
            EditorUtility.SetDirty(asset);
        }
    }
}

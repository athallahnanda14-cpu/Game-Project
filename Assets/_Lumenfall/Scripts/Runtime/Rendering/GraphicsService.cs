using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Lumenfall
{
    public enum QualityPreset
    {
        Medium,
        High,
        Ultra,
        RayTracing
    }

    public enum UpscaleMode
    {
        Off,
        Quality,
        Balanced,
        Performance,
        UltraPerformance,
        Dlaa
    }

    /// <summary>Pilihan grafis dan audio yang disimpan terpisah dari kemajuan permainan.</summary>
    [Serializable]
    public sealed class UserSettings
    {
        public int preset = (int)QualityPreset.RayTracing;
        public int upscale = (int)UpscaleMode.Quality;
        public bool rayReflections = true;
        public bool rayGlobalIllumination = true;
        public bool rayShadows;
        public bool rayAmbientOcclusion = true;
        public bool vsync = true;
        public int frameLimit;
        public bool fullscreen = true;
        public float grassDensity = 1f;
        public float grassDistance = 85f;
        public float motionBlur = 0.15f;
        public float cameraShake = 1f;
        public float sensitivity = 1f;
        public bool invertY;
        public float master = 0.9f;
        public float music = 0.6f;
        public float effects = 0.9f;
        public bool damageNumbers = true;
        public bool showFps;
        public bool configured;
    }

    /// <summary>
    /// Menerapkan DLSS, ray tracing, dan preset kualitas ke HDRP, serta efek layar sesaat
    /// ketika terluka, menangkis, atau mengelak sempurna.
    /// </summary>
    public sealed class GraphicsService : MonoBehaviour
    {
        private const string SettingsKey = "Lumenfall.Settings.3";

        private Volume pulseVolume;
        private ChromaticAberration aberration;
        private Vignette vignette;
        private ColorAdjustments adjustments;
        private LensDistortion distortion;
        private HDAdditionalCameraData cameraData;
        private Volume worldVolume;
        private float baseSaturation;
        private float baseContrast;
        private float hurt;
        private float impact;
        private float dodge;
        private float eclipse;

        public UserSettings Settings { get; private set; } = new UserSettings();
        public bool RayTracingAvailable { get; private set; }
        public bool DlssAvailable { get; private set; }

        public event Action Changed;

        public void Initialize(PlayerCamera view)
        {
            RayTracingAvailable = SystemInfo.supportsRayTracing && SystemInfo.graphicsDeviceType == GraphicsDeviceType.Direct3D12;
            DlssAvailable = SystemInfo.graphicsDeviceVendorID == 0x10DE && SystemInfo.graphicsDeviceName.IndexOf("RTX", StringComparison.OrdinalIgnoreCase) >= 0;
            cameraData = view.GetComponent<HDAdditionalCameraData>();
            if (cameraData == null) cameraData = view.gameObject.AddComponent<HDAdditionalCameraData>();
            LightingDirector lighting = FindFirstObjectByType<LightingDirector>();
            worldVolume = lighting != null ? lighting.volume : null;
            if (worldVolume != null && worldVolume.sharedProfile != null && worldVolume.sharedProfile.TryGet(out ColorAdjustments world))
            {
                baseSaturation = world.saturation.value;
                baseContrast = world.contrast.value;
            }
            CreatePulseVolume();
            LoadSettings();
            Apply();
        }

        private void LoadSettings()
        {
            string json = PlayerPrefs.GetString(SettingsKey, string.Empty);
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    UserSettings loaded = JsonUtility.FromJson<UserSettings>(json);
                    if (loaded != null) Settings = loaded;
                }
                catch (ArgumentException)
                {
                    Settings = new UserSettings();
                }
            }
            if (Settings.configured) return;
            Settings.configured = true;
            ApplyRecommended();
        }

        /// <summary>Preset awal mengikuti kemampuan kartu grafis yang terdeteksi.</summary>
        private void ApplyRecommended()
        {
            int memory = SystemInfo.graphicsMemorySize;
            if (RayTracingAvailable && memory >= 7000) SetPreset(QualityPreset.RayTracing);
            else if (memory >= 7000) SetPreset(QualityPreset.Ultra);
            else if (memory >= 5000) SetPreset(QualityPreset.High);
            else SetPreset(QualityPreset.Medium);
            if (!DlssAvailable) Settings.upscale = (int)UpscaleMode.Off;
        }

        public void SetPreset(QualityPreset preset)
        {
            Settings.preset = (int)preset;
            bool ray = preset == QualityPreset.RayTracing && RayTracingAvailable;
            Settings.rayReflections = ray;
            Settings.rayGlobalIllumination = ray;
            Settings.rayAmbientOcclusion = ray;
            Settings.rayShadows = false;
            switch (preset)
            {
                case QualityPreset.Medium:
                    Settings.grassDensity = 0.45f;
                    Settings.grassDistance = 50f;
                    Settings.upscale = (int)UpscaleMode.Performance;
                    break;
                case QualityPreset.High:
                    Settings.grassDensity = 0.75f;
                    Settings.grassDistance = 70f;
                    Settings.upscale = (int)UpscaleMode.Balanced;
                    break;
                default:
                    Settings.grassDensity = 1f;
                    Settings.grassDistance = 90f;
                    Settings.upscale = (int)RecommendedUpscale();
                    break;
            }
        }

        /// <summary>Makin besar layarnya, makin sedikit bedanya di mata, jadi mode yang lebih ringan dipakai agar tetap sekitar 60 FPS.</summary>
        private UpscaleMode RecommendedUpscale()
        {
            DisplayInfo display = Screen.mainWindowDisplayInfo;
            int pixels = Settings.fullscreen && !Application.isEditor ? display.width * display.height : Screen.width * Screen.height;
            if (pixels <= 2800000) return UpscaleMode.Quality;
            return pixels <= 3800000 ? UpscaleMode.Balanced : UpscaleMode.Performance;
        }

        public void SaveSettings()
        {
            PlayerPrefs.SetString(SettingsKey, JsonUtility.ToJson(Settings));
            PlayerPrefs.Save();
        }

        /// <summary>Layar penuh selalu memakai resolusi asli layarnya. Jendela dibuat tiga perempat layar supaya bingkainya terlihat.</summary>
        private void ApplyScreen()
        {
            if (Application.isEditor) return;
            DisplayInfo display = Screen.mainWindowDisplayInfo;
            if (!Settings.fullscreen)
            {
                if (Screen.fullScreenMode != FullScreenMode.Windowed) Screen.SetResolution(display.width * 3 / 4, display.height * 3 / 4, FullScreenMode.Windowed);
            }
            else if (Screen.fullScreenMode != FullScreenMode.FullScreenWindow || Screen.width != display.width || Screen.height != display.height)
            {
                Screen.SetResolution(display.width, display.height, FullScreenMode.FullScreenWindow);
            }
        }

        public void Apply()
        {
            QualitySettings.vSyncCount = Settings.vsync ? 1 : 0;
            Application.targetFrameRate = Settings.frameLimit > 0 ? Settings.frameLimit : -1;
            ApplyScreen();
            ApplyCamera();
            ApplyWorldVolume();
            ApplySunShadows();

            Game game = Game.Instance;
            if (game != null)
            {
                if (game.Audio != null)
                {
                    game.Audio.MasterVolume = Settings.master;
                    game.Audio.MusicVolume = Settings.music;
                    game.Audio.EffectVolume = Settings.effects;
                }
                if (game.Controls != null)
                {
                    game.Controls.LookSensitivity = Settings.sensitivity;
                    game.Controls.InvertY = Settings.invertY;
                }
                if (game.View != null) game.View.ShakeScale = Settings.cameraShake;
            }
            Changed?.Invoke();
        }

        private void ApplyCamera()
        {
            if (cameraData == null) return;
            UpscaleMode mode = (UpscaleMode)Settings.upscale;
            bool dlss = mode != UpscaleMode.Off && DlssAvailable;
            cameraData.allowDynamicResolution = dlss;
            cameraData.allowDeepLearningSuperSampling = dlss;
            cameraData.deepLearningSuperSamplingUseCustomQualitySettings = dlss;
            cameraData.deepLearningSuperSamplingUseCustomAttributes = dlss;
            cameraData.deepLearningSuperSamplingUseOptimalSettings = true;
            cameraData.deepLearningSuperSamplingQuality = DlssQuality(mode);
            cameraData.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            cameraData.TAAQuality = HDAdditionalCameraData.TAAQualityLevel.High;
            cameraData.taaSharpenStrength = 0.45f;
        }

        /// <summary>Nilai mengikuti urutan mode kualitas NVIDIA: performa 0, seimbang 1, kualitas 2, ultra performa 3, DLAA 5.</summary>
        private static uint DlssQuality(UpscaleMode mode)
        {
            switch (mode)
            {
                case UpscaleMode.Performance: return 0;
                case UpscaleMode.Balanced: return 1;
                case UpscaleMode.UltraPerformance: return 3;
                case UpscaleMode.Dlaa: return 5;
                default: return 2;
            }
        }

        private void ApplyWorldVolume()
        {
            if (worldVolume == null) return;
            VolumeProfile profile = worldVolume.profile;
            QualityPreset preset = (QualityPreset)Settings.preset;
            bool ray = RayTracingAvailable;

            if (profile.TryGet(out ScreenSpaceReflection reflection))
            {
                reflection.enabled.Override(true);
                reflection.tracing.Override(ray && Settings.rayReflections ? RayCastingMode.Mixed : RayCastingMode.RayMarching);
            }
            if (profile.TryGet(out GlobalIllumination illumination))
            {
                bool rayIllumination = ray && Settings.rayGlobalIllumination;
                illumination.enable.Override(rayIllumination || preset >= QualityPreset.High);
                // Mode campuran menghapus pendar material (jendela, kristal), jadi dipakai ray tracing penuh.
                illumination.tracing.Override(rayIllumination ? RayCastingMode.RayTracing : RayCastingMode.RayMarching);
            }
            if (profile.TryGet(out ScreenSpaceAmbientOcclusion occlusion))
            {
                occlusion.rayTracing.Override(ray && Settings.rayAmbientOcclusion);
            }
            if (profile.TryGet(out VolumetricClouds clouds)) clouds.enable.Override(preset >= QualityPreset.High);
            if (profile.TryGet(out Fog fog)) fog.enableVolumetricFog.Override(preset >= QualityPreset.High);
            if (profile.TryGet(out MotionBlur blur)) blur.intensity.Override(Settings.motionBlur);
            if (profile.TryGet(out HDShadowSettings shadows)) shadows.maxShadowDistance.Override(preset == QualityPreset.Medium ? 90f : preset == QualityPreset.High ? 140f : 190f);
        }

        private void ApplySunShadows()
        {
            LightingDirector lighting = FindFirstObjectByType<LightingDirector>();
            if (lighting == null) return;
            bool ray = RayTracingAvailable && Settings.rayShadows;
            foreach (Light source in new[] { lighting.sun, lighting.moon })
            {
                if (source == null || !source.TryGetComponent(out HDAdditionalLightData data)) continue;
                data.useScreenSpaceShadows = ray;
                data.useRayTracedShadows = ray;
                data.filterTracedShadow = true;
            }
        }

        // ------------------------------------------------------------------ efek layar sesaat

        private void CreatePulseVolume()
        {
            GameObject child = new GameObject("Efek Layar");
            child.transform.SetParent(transform, false);
            pulseVolume = child.AddComponent<Volume>();
            pulseVolume.isGlobal = true;
            pulseVolume.priority = 50f;
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            aberration = profile.Add<ChromaticAberration>(false);
            aberration.intensity.Override(0f);
            vignette = profile.Add<Vignette>(false);
            vignette.intensity.Override(0.16f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(Color.black);
            adjustments = profile.Add<ColorAdjustments>(false);
            adjustments.saturation.Override(baseSaturation);
            adjustments.contrast.Override(baseContrast);
            adjustments.colorFilter.Override(Color.white);
            distortion = profile.Add<LensDistortion>(false);
            distortion.intensity.Override(0f);
            pulseVolume.profile = profile;
        }

        public void PulseHurt(float strength)
        {
            hurt = Mathf.Max(hurt, Mathf.Clamp01(strength));
        }

        public void PulseImpact(float strength)
        {
            impact = Mathf.Max(impact, Mathf.Clamp01(strength));
        }

        public void PulseDodge(float seconds)
        {
            dodge = Mathf.Max(dodge, seconds);
        }

        public void PulseEclipse(float seconds)
        {
            eclipse = Mathf.Max(eclipse, seconds);
        }

        private void Update()
        {
            if (aberration == null) return;
            float dt = Time.unscaledDeltaTime;
            hurt = Mathf.MoveTowards(hurt, 0f, dt * 1.7f);
            impact = Mathf.MoveTowards(impact, 0f, dt * 3.4f);
            dodge = Mathf.Max(0f, dodge - dt);
            eclipse = Mathf.Max(0f, eclipse - dt);
            float slow = Mathf.Clamp01(dodge * 3f);
            float dark = Mathf.Clamp01(eclipse * 2.5f);

            Game game = Game.Instance;
            float danger = 0f;
            if (game != null && game.Player != null && game.Player.Member != null && game.Mode == GameMode.Playing)
            {
                float ratio = game.Player.Member.Health / Mathf.Max(game.Player.Member.Stats.MaxHealth, 1f);
                if (ratio < 0.28f && ratio > 0f) danger = (0.28f - ratio) / 0.28f * (0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 5f));
            }

            aberration.intensity.value = Mathf.Clamp01(impact * 0.75f + hurt * 0.35f + slow * 0.28f);
            float red = Mathf.Clamp01(hurt + danger * 0.6f);
            vignette.intensity.value = 0.16f + red * 0.26f + dark * 0.24f + slow * 0.10f;
            vignette.color.value = Color.Lerp(Color.Lerp(Color.black, new Color(0.20f, 0.05f, 0.34f), dark), new Color(0.62f, 0.03f, 0.04f), red);
            adjustments.saturation.value = baseSaturation - slow * 34f - dark * 42f + impact * 8f;
            adjustments.contrast.value = baseContrast + impact * 12f + dark * 14f;
            adjustments.colorFilter.value = Color.Lerp(Color.white, new Color(0.80f, 0.90f, 1.08f), slow * 0.8f);
            distortion.intensity.value = -impact * 0.16f - slow * 0.06f;
        }

        private void OnDestroy()
        {
            if (pulseVolume != null && pulseVolume.profile != null) Destroy(pulseVolume.profile);
        }
    }
}

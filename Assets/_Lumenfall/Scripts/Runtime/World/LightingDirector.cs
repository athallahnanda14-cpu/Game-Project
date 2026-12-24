using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Lumenfall
{
    /// <summary>
    /// Siklus siang dan malam: posisi matahari dan bulan, eksposur, warna kabut,
    /// serta nilai global yang dipakai shader karakter dan vegetasi.
    /// </summary>
    [ExecuteAlways]
    public sealed class LightingDirector : MonoBehaviour
    {
        private const float DayLengthSeconds = 1440f;
        /// <summary>Kekuatan (lux) matahari atau bulan yang sedang tidak bersinar, terlalu kecil untuk terlihat.</summary>
        private const float Faint = 0.001f;

        /// <summary>Eksposur (EV) terhadap ketinggian matahari, dari malam (kiri) ke siang (kanan).</summary>
        private static readonly Vector2[] ExposureSteps =
        {
            new Vector2(-0.15f, 4.75f), new Vector2(-0.09f, 6.2f), new Vector2(-0.04f, 8.2f), new Vector2(0f, 10f), new Vector2(0.04f, 11.15f), new Vector2(0.38f, 14.05f)
        };

        /// <summary>Kepekatan udara yang menyaring sinar merah, hijau, dan biru pada langit HDRP.</summary>
        private static readonly Vector3 AirDepth = new Vector3(0.058f, 0.120f, 0.277f);

        private static readonly int SunDirectionId = Shader.PropertyToID("_LF_SunDirection");
        private static readonly int SunColorId = Shader.PropertyToID("_LF_SunColor");
        private static readonly int AmbientId = Shader.PropertyToID("_LF_AmbientColor");
        private static readonly int RimId = Shader.PropertyToID("_LF_RimColor");
        private static readonly int WindId = Shader.PropertyToID("_LF_Wind");
        private static readonly int PlayerId = Shader.PropertyToID("_LF_PlayerPosition");
        private static readonly int FoliageId = Shader.PropertyToID("_LF_FoliageLift");

        public Light sun;
        public Light moon;
        public Volume volume;
        [Range(0f, 24f)] public float hour = 9f;
        public float sunHeading = 32f;
        public bool advanceTime = true;

        private Exposure exposure;
        private Fog fog;
        private IndirectLightingController indirect;
        private HDAdditionalLightData sunData;
        private HDAdditionalLightData moonData;
        private Vector3 lightDirection = new Vector3(-0.45f, 0.62f, 0.55f);
        private VolumeProfile cachedProfile;
        private float skyAngle = float.NaN;
        private Vector2 wind = new Vector2(0.8f, 0.6f);

        public float TimeOfDay => hour;
        public float NightAmount { get; private set; }
        public float ExposureValue { get; private set; } = 13f;
        public Vector3 WindVector { get; private set; }

        public void SetTime(float value)
        {
            hour = Mathf.Repeat(value, 24f);
        }

        /// <summary>Memajukan waktu, misalnya saat beristirahat di titik teleportasi.</summary>
        public void Skip(float hours)
        {
            SetTime(hour + hours);
        }

        private void OnEnable()
        {
            cachedProfile = null;
            skyAngle = float.NaN;
            Apply();
        }

        private void Update()
        {
            if (Application.isPlaying && advanceTime)
            {
                Game game = Game.Instance;
                bool moving = game != null && (game.Mode == GameMode.Playing || game.Mode == GameMode.Title);
                if (moving) hour = Mathf.Repeat(hour + Time.deltaTime * 24f / DayLengthSeconds, 24f);
            }
            Apply();
        }

        private void Apply()
        {
            float angle = (hour - 6f) / 12f * 180f;
            float elevation = Mathf.Sin(angle * Mathf.Deg2Rad);
            float day = Mathf.Clamp01((elevation + 0.06f) / 0.30f);
            float golden = Mathf.Clamp01(1f - Mathf.Abs(elevation - 0.08f) / 0.26f);
            NightAmount = 1f - Mathf.Clamp01((elevation + 0.10f) / 0.22f);
            // Setelah melewati cakrawala, matahari berhenti menyinari daratan tetapi masih mewarnai langit senja.
            bool sunLights = elevation > -0.04f;
            ExposureValue = Exposed(elevation);
            // Langit diredupkan di sekitar terbit dan terbenam, dan sedikit diterangkan di malam hari.
            float skyLevel = Mathf.Pow(2f, Mathf.Lerp(Mathf.Lerp(0.15f, 0f, day), -0.5f, golden));

            if (sun != null)
            {
                if (sunData == null) sunData = sun.GetComponent<HDAdditionalLightData>();
                sun.transform.rotation = Quaternion.Euler(angle, sunHeading, 0f);
                Color light = SunColor(elevation, golden);
                float peak = light.maxColorComponent;
                Shine(sun, sunData, 92000f * peak * Mathf.Clamp01((elevation + 0.22f) / 0.26f), Mathf.Clamp01((elevation + 0.04f) / 0.11f), skyLevel);
                sun.color = new Color(light.r / peak, light.g / peak, light.b / peak);
                sun.shadows = sunLights ? LightShadows.Soft : LightShadows.None;
            }
            if (moon != null)
            {
                if (moonData == null) moonData = moon.GetComponent<HDAdditionalLightData>();
                moon.transform.rotation = Quaternion.Euler(52f - elevation * 16f, sunHeading + 148f, 0f);
                // Mengikuti eksposur supaya daratan tetap terbaca pada peralihan senja ke malam.
                float rise = Mathf.Clamp01((0.02f - elevation) / 0.08f);
                Shine(moon, moonData, 1.26f * Mathf.Pow(2f, ExposureValue) * rise, rise > 0f ? 1f : 0f, skyLevel);
                moon.color = new Color(0.62f, 0.74f, 1f);
                moon.shadows = sunLights ? LightShadows.None : LightShadows.Soft;
            }

            ApplyVolume(elevation, day, golden);
            ApplyGlobals(day, golden, sunLights);
            RefreshSkyLight(angle, elevation);
            Game instance = Game.Instance;
            if (instance != null && instance.Vfx != null) instance.Vfx.Exposure = ExposureValue;
        }

        /// <summary>
        /// Cahaya dari langit dan awan dihitung HDRP untuk enam arah sekaligus, cukup berat untuk membuat gambar
        /// tersendat bila diulang terus. Karena itu perhitungannya hanya diminta setelah matahari bergeser cukup jauh,
        /// lebih sering di sekitar terbit dan terbenam ketika warnanya cepat berubah.
        /// </summary>
        private void RefreshSkyLight(float angle, float elevation)
        {
            if (!Application.isPlaying) return;
#if UNITY_EDITOR
            // Selama Unity masih menyusun shader, hasil sebelumnya belum tentu benar, jadi diminta lagi.
            if (UnityEditor.ShaderUtil.anythingCompiling) skyAngle = float.NaN;
#endif
            float step = Mathf.Abs(elevation) < 0.25f ? 0.4f : 1.2f;
            if (!float.IsNaN(skyAngle) && Mathf.Abs(Mathf.DeltaAngle(skyAngle, angle)) < step) return;
            if (!(RenderPipelineManager.currentPipeline is HDRenderPipeline pipeline)) return;
            skyAngle = angle;
            pipeline.RequestSkyEnvironmentUpdate();
        }

        /// <summary>
        /// Mengatur kekuatan matahari atau bulan. <paramref name="skyLevel"/> hanya mengubah terang langitnya: kekuatan lampu
        /// ikut dikalikan, lalu dikembalikan oleh dimmer sehingga cahaya langsung dan kabut tetap sama.
        /// Lampunya sengaja tidak pernah dimatikan dan pengaturan langit di volume tidak pernah diubah. HDRP kadang masih
        /// memakai nilai lama dari keduanya saat menghitung cahaya langit, dan hasilnya berkedip bila nilainya berbeda.
        /// </summary>
        private static void Shine(Light source, HDAdditionalLightData data, float intensity, float dimmer, float skyLevel)
        {
            source.intensity = Mathf.Max(intensity * skyLevel, Faint);
            if (!source.enabled) source.enabled = true;
            if (data == null) return;
            data.lightDimmer = dimmer / skyLevel;
            data.volumetricDimmer = 1f / skyLevel;
        }

        private static float Exposed(float elevation)
        {
            if (elevation <= ExposureSteps[0].x) return ExposureSteps[0].y;
            for (int i = 1; i < ExposureSteps.Length; i++)
            {
                if (elevation > ExposureSteps[i].x) continue;
                return Mathf.Lerp(ExposureSteps[i - 1].y, ExposureSteps[i].y, Mathf.InverseLerp(ExposureSteps[i - 1].x, ExposureSteps[i].x, elevation));
            }
            return ExposureSteps[ExposureSteps.Length - 1].y;
        }

        /// <summary>
        /// Udara menyaring warna biru sehingga matahari tampak kekuningan. Di siang hari saringan itu diimbangi
        /// agar awan, salju, dan kain putih tetap putih; menjelang senja warnanya dibiarkan menghangat.
        /// </summary>
        private static Color SunColor(float elevation, float golden)
        {
            Color warm = Color.Lerp(new Color(1.14f, 1.11f, 1.06f), new Color(1.14f, 0.91f, 0.68f), golden);
            float height = Mathf.Max(elevation, 0.02f);
            float mass = 1f / (height + 0.50572f * Mathf.Pow(Mathf.Asin(Mathf.Min(height, 1f)) * Mathf.Rad2Deg + 6.07995f, -1.6364f));
            Color balanced = new Color(Mathf.Exp(mass * AirDepth.x), 0.985f * Mathf.Exp(mass * AirDepth.y), 0.955f * Mathf.Exp(mass * AirDepth.z));
            return Color.Lerp(warm, balanced, Mathf.Clamp01((elevation - 0.14f) / 0.36f));
        }

        private void ApplyVolume(float elevation, float day, float golden)
        {
            if (volume == null) return;
            VolumeProfile profile = Application.isPlaying ? volume.profile : volume.sharedProfile;
            if (profile != cachedProfile)
            {
                cachedProfile = profile;
                exposure = null;
                fog = null;
                indirect = null;
                if (profile != null)
                {
                    profile.TryGet(out exposure);
                    profile.TryGet(out fog);
                    if (Application.isPlaying && profile.TryGet(out PhysicallyBasedSky sky)) sky.updateMode.value = EnvironmentUpdateMode.OnDemand;
                    profile.TryGet(out indirect);
                }
            }
            if (!Application.isPlaying) return;
            if (exposure != null) exposure.fixedExposure.value = ExposureValue;
            // Di sekitar terbit dan terbenam hanya langit yang menerangi daratan, jadi cahaya pantulnya dikuatkan.
            if (indirect != null) indirect.indirectDiffuseLightingMultiplier.value = Mathf.Lerp(1f, 2.4f, Mathf.Clamp01(1f - Mathf.Abs(elevation) / 0.13f));
            if (fog == null) return;
            Color clear = new Color(0.78f, 0.88f, 1f);
            Color warm = new Color(1f, 0.80f, 0.64f);
            Color dark = new Color(0.42f, 0.52f, 0.86f);
            fog.albedo.value = Color.Lerp(Color.Lerp(dark, clear, day), warm, golden * 0.7f);
            float region = Ashen();
            fog.meanFreePath.value = Mathf.Lerp(Mathf.Lerp(1500f, 2100f, day), 240f, region);
        }

        /// <summary>Seberapa dalam pemain berada di Lembah Abu yang berkabut.</summary>
        private static float Ashen()
        {
            Game game = Game.Instance;
            if (game == null || game.Player == null) return 0f;
            float distance = MathUtil.FlatDistance(game.Player.transform.position, new Vector3(-590f, 0f, 570f));
            return 1f - Mathf.Clamp01((distance - 120f) / 140f);
        }

        private void ApplyGlobals(float day, float golden, bool useSun)
        {
            Light main = useSun ? sun : moon;
            Vector3 direction = main != null ? -main.transform.forward : new Vector3(-0.45f, 0.62f, 0.55f);
            // Cahaya karakter tidak pernah terlalu datar atau terlalu tegak agar wajah tetap terbaca.
            direction.y = Mathf.Clamp(direction.y, 0.34f, 0.80f);
            direction.Normalize();
            // Pergantian matahari ke bulan dibuat halus supaya bayangan di wajah tidak melompat.
            lightDirection = Application.isPlaying ? Vector3.Slerp(lightDirection, direction, 1f - Mathf.Exp(-1.6f * Time.deltaTime)) : direction;
            direction = lightDirection.normalized;

            Color light = Color.Lerp(new Color(0.56f, 0.64f, 0.95f), new Color(1f, 0.985f, 0.96f), day);
            light = Color.Lerp(light, new Color(1.06f, 0.88f, 0.70f), golden * 0.75f);
            Color ambient = Color.Lerp(new Color(0.40f, 0.46f, 0.72f), new Color(0.93f, 0.95f, 1.02f), day);
            ambient = Color.Lerp(ambient, new Color(0.86f, 0.76f, 0.82f), golden * 0.6f);
            Color rim = Color.Lerp(new Color(0.55f, 0.70f, 1.20f), new Color(1f, 1f, 1f), day);
            rim = Color.Lerp(rim, new Color(1.5f, 1.05f, 0.70f), golden * 0.7f);

            Shader.SetGlobalVector(SunDirectionId, direction);
            Shader.SetGlobalVector(SunColorId, new Vector4(light.r, light.g, light.b, 1f));
            Shader.SetGlobalVector(AmbientId, new Vector4(ambient.r, ambient.g, ambient.b, 1f));
            Shader.SetGlobalVector(RimId, new Vector4(rim.r, rim.g, rim.b, 1f));

            // Cahaya yang menembus tajuk pohon, dalam nit, mengikuti eksposur agar selalu seimbang.
            float lift = 1.2f * Mathf.Pow(2f, ExposureValue) * Mathf.Lerp(0.035f, 0.14f, day);
            Shader.SetGlobalVector(FoliageId, new Vector4(light.r, light.g, light.b, 0f) * lift);

            float gust = 0.62f + Mathf.PerlinNoise(Time.time * 0.11f, 4.2f) * 0.55f;
            Shader.SetGlobalVector(WindId, new Vector4(wind.x, wind.y, gust, 1f));
            WindVector = new Vector3(wind.x, 0f, wind.y) * gust;

            Game game = Game.Instance;
            Vector3 position = game != null && game.Player != null ? game.Player.transform.position : new Vector3(0f, -9999f, 0f);
            Shader.SetGlobalVector(PlayerId, new Vector4(position.x, position.y, position.z, 1.15f));
        }

        private void OnDisable()
        {
            Shader.SetGlobalVector(SunColorId, Vector4.zero);
            Shader.SetGlobalVector(FoliageId, Vector4.zero);
        }
    }
}

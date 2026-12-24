using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Lumenfall.EditorTools
{
    /// <summary>Profil volume utama: langit, awan, kabut, bayangan, ray tracing, dan warna akhir.</summary>
    internal static class VolumeFactory
    {
        private const string PackageProfiles = "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/";

        public static VolumeProfile Build()
        {
            Cubemap stars = BuildStars();
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProjectPaths.VolumeProfile) != null) AssetDatabase.DeleteAsset(ProjectPaths.VolumeProfile);
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            ProjectPaths.EnsureFolder(ProjectPaths.Generated);
            AssetDatabase.CreateAsset(profile, ProjectPaths.VolumeProfile);

            Sky(profile, stars);
            Atmosphere(profile);
            Lighting(profile);
            RayTracing(profile);
            Finish(profile);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T component = profile.Add<T>(false);
            component.name = typeof(T).Name;
            component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        private static void Sky(VolumeProfile profile, Cubemap stars)
        {
            VisualEnvironment environment = Add<VisualEnvironment>(profile);
            environment.skyType.Override((int)SkyType.PhysicallyBased);
            environment.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            environment.windOrientation.Override(38f);
            environment.windSpeed.Override(28f);

            PhysicallyBasedSky sky = Add<PhysicallyBasedSky>(profile);
            // Model lanjutan diperlukan karena hanya di sana HDRP menggambar bintang.
            sky.type.Override(PhysicallyBasedSkyModel.EarthAdvanced);
            sky.groundTint.Override(new Color(0.29f, 0.34f, 0.36f));
            sky.horizonTint.Override(new Color(0.88f, 0.96f, 1f));
            sky.zenithTint.Override(new Color(0.52f, 0.76f, 1f));
            // Terang langit sepanjang hari diatur LightingDirector lewat kekuatan matahari dan bulan, bukan lewat nilai ini.
            sky.exposure.Override(0.95f);
            sky.spaceEmissionTexture.Override(stars);
            sky.spaceEmissionMultiplier.Override(67f);
            // Di Editor langit mengikuti setiap perubahan; saat bermain LightingDirector yang mengatur waktunya.
            sky.updateMode.Override(EnvironmentUpdateMode.OnChanged);

            VolumetricClouds clouds = Add<VolumetricClouds>(profile);
            clouds.enable.Override(true);
            clouds.cloudControl.Override(VolumetricClouds.CloudControl.Simple);
            clouds.cloudSimpleMode.Override(VolumetricClouds.CloudSimpleMode.Quality);
            clouds.bottomAltitude.Override(1250f);
            clouds.altitudeRange.Override(1700f);
            clouds.densityMultiplier.Override(0.34f);
            clouds.shapeFactor.Override(0.885f);
            clouds.shapeScale.Override(4.2f);
            clouds.erosionFactor.Override(0.82f);
            clouds.erosionScale.Override(82f);
            clouds.microErosionFactor.Override(0.55f);
            clouds.microErosionScale.Override(260f);
            // Gumpalan awan dibuat putih dan lembut: cahaya menembus lebih jauh dan bayangannya kebiruan.
            clouds.scatteringTint.Override(new Color(0.74f, 0.77f, 0.82f));
            clouds.multiScattering.Override(0.52f);
            clouds.powderEffectIntensity.Override(0f);
            clouds.erosionOcclusion.Override(0.06f);
            clouds.numPrimarySteps.Override(56);
            clouds.numLightSteps.Override(6);
            clouds.shadows.Override(true);
            clouds.shadowOpacity.Override(0.55f);
        }

        private static void Atmosphere(VolumeProfile profile)
        {
            Fog fog = Add<Fog>(profile);
            fog.enabled.Override(true);
            fog.colorMode.Override(FogColorMode.SkyColor);
            fog.meanFreePath.Override(2100f);
            fog.baseHeight.Override(4f);
            fog.maximumHeight.Override(150f);
            fog.maxFogDistance.Override(6000f);
            fog.enableVolumetricFog.Override(true);
            fog.albedo.Override(new Color(0.82f, 0.90f, 1f));
            fog.anisotropy.Override(0.55f);
            fog.depthExtent.Override(110f);
            fog.globalLightProbeDimmer.Override(0.8f);

            WaterRendering water = Add<WaterRendering>(profile);
            water.enable.Override(true);
            water.triangleSize.Override(30f);
        }

        private static void Lighting(VolumeProfile profile)
        {
            Exposure exposure = Add<Exposure>(profile);
            exposure.mode.Override(ExposureMode.Fixed);
            exposure.fixedExposure.Override(14f);

            // Nilainya digerakkan LightingDirector: sedikit dinaikkan saat senja supaya daratan tetap terbaca.
            IndirectLightingController indirect = Add<IndirectLightingController>(profile);
            indirect.indirectDiffuseLightingMultiplier.Override(1f);

            HDShadowSettings shadows = Add<HDShadowSettings>(profile);
            shadows.maxShadowDistance.Override(190f);
            shadows.cascadeShadowSplitCount.Override(4);
            shadows.cascadeShadowSplit0.Override(0.055f);
            shadows.cascadeShadowSplit1.Override(0.16f);
            shadows.cascadeShadowSplit2.Override(0.42f);

            ContactShadows contact = Add<ContactShadows>(profile);
            contact.enable.Override(true);
            contact.length.Override(0.10f);
            contact.maxDistance.Override(45f);

            ScreenSpaceAmbientOcclusion occlusion = Add<ScreenSpaceAmbientOcclusion>(profile);
            occlusion.intensity.Override(1.1f);
            occlusion.radius.Override(1.6f);
            occlusion.directLightingStrength.Override(0.12f);

            DiffusionProfileSettings foliage = AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>(PackageProfiles + "FoliageDiffusionProfile.asset");
            DiffusionProfileSettings skin = AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>(PackageProfiles + "SkinDiffusionProfile.asset");
            if (foliage != null && skin != null)
            {
                DiffusionProfileList list = Add<DiffusionProfileList>(profile);
                list.diffusionProfiles.Override(new[] { foliage, skin });
            }
        }

        private static void RayTracing(VolumeProfile profile)
        {
            ScreenSpaceReflection reflection = Add<ScreenSpaceReflection>(profile);
            reflection.enabled.Override(true);
            reflection.enabledTransparent.Override(true);
            reflection.usedAlgorithm.Override(ScreenSpaceReflectionAlgorithm.PBRAccumulation);
            // Mode campuran (layar + ray tracing) hanya berlaku pada mode Performance.
            reflection.mode.Override(RayTracingMode.Performance);

            GlobalIllumination illumination = Add<GlobalIllumination>(profile);
            illumination.enable.Override(true);
            illumination.mode.Override(RayTracingMode.Performance);

            RayTracingSettings settings = Add<RayTracingSettings>(profile);
            settings.rayBias.Override(0.006f);
            settings.distantRayBias.Override(0.03f);
            settings.extendCameraCulling.Override(true);
            settings.cullingMode.Override(RTASCullingMode.ExtendedFrustum);
            settings.cullingDistance.Override(600f);

            LightCluster cluster = Add<LightCluster>(profile);
            cluster.cameraClusterRange.Override(45f);
        }

        private static void Finish(VolumeProfile profile)
        {
            Bloom bloom = Add<Bloom>(profile);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.16f);
            bloom.scatter.Override(0.62f);

            Texture3D table = ToneFactory.Build();
            AssetDatabase.AddObjectToAsset(table, profile);
            Tonemapping tonemapping = Add<Tonemapping>(profile);
            tonemapping.mode.Override(TonemappingMode.External);
            tonemapping.lutTexture.Override(table);
            tonemapping.lutContribution.Override(1f);

            ColorAdjustments color = Add<ColorAdjustments>(profile);
            color.contrast.Override(6f);
            color.saturation.Override(9f);

            SplitToning toning = Add<SplitToning>(profile);
            toning.shadows.Override(new Color(0.46f, 0.48f, 0.56f));
            toning.highlights.Override(new Color(0.505f, 0.50f, 0.49f));
            toning.balance.Override(-15f);

            MotionBlur blur = Add<MotionBlur>(profile);
            blur.intensity.Override(0.15f);
            blur.maximumVelocity.Override(140f);
        }

        // ------------------------------------------------------------------ bintang

        /// <summary>Langit malam digambar sendiri: ribuan bintang dengan kecerahan dan warna beragam.</summary>
        private static Cubemap BuildStars()
        {
            Cubemap existing = AssetDatabase.LoadAssetAtPath<Cubemap>(ProjectPaths.StarMap);
            if (existing != null) return existing;
            const int size = 512;
            Color[][] faces = new Color[6][];
            for (int i = 0; i < 6; i++) faces[i] = new Color[size * size];
            System.Random random = new System.Random(2077);

            Vector3 axis = new Vector3(0.38f, 0.55f, 0.74f).normalized;
            for (int face = 0; face < 6; face++)
            {
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        Vector3 direction = Direction(face, (x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                        float band = Mathf.Exp(-Mathf.Pow(Vector3.Dot(direction, axis) / 0.20f, 2f));
                        float cloud = Mathf.PerlinNoise(direction.x * 4f + 7f, direction.y * 4f + direction.z * 3f + 3f) * Mathf.PerlinNoise(direction.z * 9f + 5f, direction.x * 9f + 11f);
                        float glow = 0.006f + band * cloud * 0.075f;
                        faces[face][y * size + x] = new Color(glow * 0.72f, glow * 0.82f, glow * 1.25f, 1f);
                    }
                }
            }
            for (int i = 0; i < 5200; i++)
            {
                int face = random.Next(6);
                int x = random.Next(1, size - 1);
                int y = random.Next(1, size - 1);
                float power = Mathf.Pow((float)random.NextDouble(), 5f) * 0.95f + 0.05f;
                float warmth = (float)random.NextDouble();
                Color tint = Color.Lerp(new Color(0.72f, 0.84f, 1f), new Color(1f, 0.86f, 0.70f), warmth * warmth);
                Color star = tint * power;
                Blend(faces[face], size, x, y, star);
                if (power < 0.5f) continue;
                Blend(faces[face], size, x + 1, y, star * 0.35f);
                Blend(faces[face], size, x - 1, y, star * 0.35f);
                Blend(faces[face], size, x, y + 1, star * 0.35f);
                Blend(faces[face], size, x, y - 1, star * 0.35f);
            }

            Cubemap cubemap = new Cubemap(size, TextureFormat.RGBA32, true) { name = "Bintang", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int face = 0; face < 6; face++) cubemap.SetPixels(faces[face], (CubemapFace)face);
            cubemap.Apply(true);
            return ProjectPaths.Save(cubemap, ProjectPaths.StarMap);
        }

        private static void Blend(Color[] face, int size, int x, int y, Color add)
        {
            Color value = face[y * size + x] + add;
            value.a = 1f;
            face[y * size + x] = value;
        }

        private static Vector3 Direction(int face, float u, float v)
        {
            switch (face)
            {
                case 0: return new Vector3(1f, -v, -u).normalized;
                case 1: return new Vector3(-1f, -v, u).normalized;
                case 2: return new Vector3(u, 1f, v).normalized;
                case 3: return new Vector3(u, -1f, -v).normalized;
                case 4: return new Vector3(u, -v, 1f).normalized;
                default: return new Vector3(-u, -v, -1f).normalized;
            }
        }
    }
}

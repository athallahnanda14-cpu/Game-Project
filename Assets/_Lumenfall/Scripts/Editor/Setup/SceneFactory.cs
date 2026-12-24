using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

namespace Lumenfall.EditorTools
{
    /// <summary>Menyusun scene Aurelis: daratan, laut, langit, bangunan, kamera, dan objek permainan.</summary>
    internal static class SceneFactory
    {
        [Serializable]
        private sealed class StructureInfo
        {
            public string name;
            public string group;
            public float x;
            public float y;
            public float z;
            public float yaw;
            public float scale;
        }

        [Serializable]
        private sealed class StructureFile
        {
            public StructureInfo[] items = Array.Empty<StructureInfo>();
        }

        public static void Build(SetupReport report, TerrainData terrain, Material terrainMaterial, VolumeProfile profile, List<NatureEntry> nature)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Transform world = new GameObject("Dunia").transform;
            TerrainFactory.Place(terrain, terrainMaterial, world);
            TerrainFactory.PlaceRayProxy(terrain, world);
            PlaceSea(world);
            PlaceStructures(report, world, nature);
            PlaceSky(profile);
            PlaceCamera();
            new GameObject("Lumenfall").AddComponent<Game>();

            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            ProjectPaths.EnsureFolder(Path.GetDirectoryName(ProjectPaths.Scene).Replace('\\', '/'));
            if (!EditorSceneManager.SaveScene(scene, ProjectPaths.Scene)) throw new IOException("Scene tidak dapat disimpan ke " + ProjectPaths.Scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ProjectPaths.Scene, true) };
        }

        private static void PlaceSea(Transform parent)
        {
            GameObject item = new GameObject("Laut dan Danau");
            item.transform.SetParent(parent, false);
            item.transform.position = new Vector3(0f, WorldService.SeaLevel, 0f);
            WaterSurface water = item.AddComponent<WaterSurface>();
            water.surfaceType = WaterSurfaceType.OceanSeaLake;
            water.geometryType = WaterGeometryType.Infinite;
            water.repetitionSize = 180f;
            water.largeWindSpeed = 15f;
            water.largeChaos = 0.9f;
            water.largeOrientationValue = 38f;
            water.largeBand0Multiplier = 0.5f;
            water.largeBand1Multiplier = 0.55f;
            water.ripples = true;
            water.ripplesWindSpeed = 6.5f;
            water.ripplesChaos = 0.85f;

            // Perairan dangkal bening kehijauan, makin dalam makin biru toska.
            water.startSmoothness = 0.94f;
            // Makin jauh makin kasar: di dekat cakrawala air memakai pantulan langit, bukan pantulan ray tracing
            // setengah resolusi yang di sana berubah menjadi garis-garis gelap.
            water.endSmoothness = 0.60f;
            water.smoothnessFadeStart = 40f;
            water.smoothnessFadeDistance = 300f;
            water.refractionColor = new Color(0.42f, 0.94f, 0.92f);
            water.maxRefractionDistance = 1.4f;
            water.absorptionDistance = 7.5f;
            water.scatteringColor = new Color(0.02f, 0.52f, 0.66f);
            water.ambientScattering = 0.75f;
            water.heightScattering = 0.35f;
            water.displacementScattering = 0.35f;
            water.directLightTipScattering = 0.7f;
            water.directLightBodyScattering = 0.8f;

            water.foam = true;
            water.simulationFoamAmount = 0.16f;
            water.foamTextureTiling = 0.16f;
            water.foamSmoothness = 0.6f;

            water.caustics = true;
            water.causticsBand = 2;
            water.causticsIntensity = 0.45f;
            water.virtualPlaneDistance = 4f;
        }

        private static void PlaceStructures(SetupReport report, Transform parent, List<NatureEntry> nature)
        {
            Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
            foreach (NatureEntry entry in nature) prefabs[entry.name] = entry.prefab;
            StructureFile file = JsonUtility.FromJson<StructureFile>(File.ReadAllText(ProjectPaths.World + "Structures.json"));
            Dictionary<string, Transform> groups = new Dictionary<string, Transform>();
            HashSet<string> missing = new HashSet<string>();
            foreach (StructureInfo info in file.items)
            {
                if (!prefabs.TryGetValue(info.name, out GameObject prefab) || prefab == null)
                {
                    if (missing.Add(info.name)) report.Warn("Bangunan " + info.name + " belum punya prefab.");
                    continue;
                }
                if (!groups.TryGetValue(info.group, out Transform group))
                {
                    group = new GameObject(info.group).transform;
                    group.SetParent(parent, false);
                    groups[info.group] = group;
                }
                GameObject item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
                item.transform.SetPositionAndRotation(new Vector3(info.x, info.y, info.z), Quaternion.Euler(0f, info.yaw, 0f));
                item.transform.localScale = Vector3.one * info.scale;
            }
            report.Line("  " + file.items.Length + " bangunan dan properti ditempatkan");
        }

        private static void PlaceSky(VolumeProfile profile)
        {
            GameObject root = new GameObject("Langit dan Cahaya");
            Volume volume = root.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0f;
            volume.sharedProfile = profile;

            Light sun = CreateDirectional("Matahari", root.transform);
            HDAdditionalLightData sunData = sun.GetComponent<HDAdditionalLightData>();
            sunData.angularDiameter = 0.9f;
            sunData.flareSize = 3f;
            sunData.flareFalloff = 5f;

            Light moon = CreateDirectional("Bulan", root.transform);
            HDAdditionalLightData moonData = moon.GetComponent<HDAdditionalLightData>();
            moonData.angularDiameter = 2.4f;
            // Piringan bulan diredupkan supaya terlihat bulat, bukan menyilaukan seperti matahari.
            moonData.surfaceTint = new Color(0.0045f, 0.0045f, 0.0045f);
            moonData.flareTint = new Color(0.010f, 0.013f, 0.020f);
            moonData.flareSize = 5f;

            LightingDirector director = root.AddComponent<LightingDirector>();
            director.sun = sun;
            director.moon = moon;
            director.volume = volume;
            director.hour = 9.5f;
        }

        private static Light CreateDirectional(string name, Transform parent)
        {
            GameObject item = new GameObject(name);
            item.transform.SetParent(parent, false);
            item.AddHDLight(LightType.Directional);
            Light source = item.GetComponent<Light>();
            source.useColorTemperature = false;
            source.shadows = LightShadows.Soft;
            HDAdditionalLightData data = item.GetComponent<HDAdditionalLightData>();
            data.interactsWithSky = true;
            data.SetShadowResolutionOverride(false);
            data.SetShadowResolutionLevel(2);
            data.normalBias = 0.7f;
            data.slopeBias = 0.5f;
            data.volumetricDimmer = 1f;
            return source;
        }

        private static void PlaceCamera()
        {
            GameObject item = new GameObject("Kamera Utama", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            item.transform.position = new Vector3(18f, 6f, -826f);
            Camera camera = item.GetComponent<Camera>();
            camera.nearClipPlane = 0.08f;
            camera.farClipPlane = 4200f;
            camera.fieldOfView = 50f;
            camera.cullingMask = ~(1 << TerrainFactory.RayOnlyLayer);
            HDAdditionalCameraData data = item.AddComponent<HDAdditionalCameraData>();
            data.clearColorMode = HDAdditionalCameraData.ClearColorMode.Sky;
            data.volumeLayerMask = 1;
            data.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            data.TAAQuality = HDAdditionalCameraData.TAAQualityLevel.High;
            data.dithering = true;
            data.stopNaNs = true;
            item.AddComponent<PlayerCamera>();
        }
    }
}

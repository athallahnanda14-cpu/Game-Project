using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using WorldMaterial = Lumenfall.EditorTools.MaterialFactory.WorldMaterial;

namespace Lumenfall.EditorTools
{
    /// <summary>Merakit prefab pohon, batu, rumput, bangunan, dan properti lengkap dengan LOD dan collider.</summary>
    internal static class NatureFactory
    {
        [Serializable]
        private sealed class AssetInfo
        {
            public string name;
            public string kind;
            public string collider;
            public int lods;
        }

        [Serializable]
        private sealed class LibraryFile
        {
            public WorldMaterial[] materials = Array.Empty<WorldMaterial>();
            public AssetInfo[] assets = Array.Empty<AssetInfo>();
        }

        private static readonly Vector3 LanternOffset = new Vector3(-0.55f, 2.28f, 0f);

        public static List<NatureEntry> Build(SetupReport report)
        {
            LibraryFile library = JsonUtility.FromJson<LibraryFile>(File.ReadAllText(ProjectPaths.Environment + "EnvironmentLibrary.json"));
            Dictionary<string, WorldMaterial> descriptions = new Dictionary<string, WorldMaterial>();
            foreach (WorldMaterial item in library.materials) descriptions[item.name] = item;
            Dictionary<string, Material> cache = new Dictionary<string, Material>();
            List<NatureEntry> entries = new List<NatureEntry>();
            foreach (AssetInfo asset in library.assets)
            {
                try
                {
                    entries.Add(BuildAsset(asset, descriptions, cache));
                }
                catch (Exception exception)
                {
                    report.Fail("Model dunia " + asset.name + " gagal dirakit: " + exception.Message);
                    Debug.LogException(exception);
                }
            }
            return entries;
        }

        private static Material Resolve(string name, bool nature, Dictionary<string, WorldMaterial> descriptions, Dictionary<string, Material> cache)
        {
            string key = nature ? name + "|alam" : name;
            if (cache.TryGetValue(key, out Material material)) return material;
            if (!descriptions.TryGetValue(name, out WorldMaterial data)) throw new InvalidOperationException("Material \"" + name + "\" tidak ada di EnvironmentLibrary.json.");
            material = MaterialFactory.BuildWorld(data, nature);
            cache[key] = material;
            return material;
        }

        private static NatureEntry BuildAsset(AssetInfo asset, Dictionary<string, WorldMaterial> descriptions, Dictionary<string, Material> cache)
        {
            string path = ProjectPaths.Environment + asset.name + ".fbx";
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (source == null) throw new FileNotFoundException("Model belum terimpor: " + path);
            bool nature = asset.kind == "tree" || asset.kind == "bush" || asset.kind == "grass" || asset.kind == "rock";

            MeshFilter[] filters = source.GetComponentsInChildren<MeshFilter>(true);
            Array.Sort(filters, (a, b) => string.CompareOrdinal(a.name, b.name));
            NatureLod[] lods = new NatureLod[filters.Length];
            GameObject root = new GameObject(asset.name);
            try
            {
                Bounds bounds = new Bounds();
                LOD[] levels = new LOD[filters.Length];
                for (int i = 0; i < filters.Length; i++)
                {
                    Material[] imported = filters[i].GetComponent<MeshRenderer>().sharedMaterials;
                    Material[] materials = new Material[imported.Length];
                    for (int m = 0; m < imported.Length; m++) materials[m] = Resolve(imported[m] != null ? imported[m].name : string.Empty, nature, descriptions, cache);
                    Mesh mesh = filters[i].sharedMesh;
                    lods[i] = new NatureLod { mesh = mesh, materials = materials };
                    if (i == 0) bounds = mesh.bounds;

                    GameObject child = new GameObject("LOD" + i);
                    child.transform.SetParent(root.transform, false);
                    child.AddComponent<MeshFilter>().sharedMesh = mesh;
                    MeshRenderer renderer = child.AddComponent<MeshRenderer>();
                    renderer.sharedMaterials = materials;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                    renderer.shadowCastingMode = asset.kind == "grass" ? ShadowCastingMode.Off : ShadowCastingMode.On;
                    renderer.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
                    levels[i] = new LOD(ScreenHeight(i, filters.Length), new Renderer[] { renderer }) { fadeTransitionWidth = 0.2f };
                }
                LODGroup group = root.AddComponent<LODGroup>();
                group.fadeMode = LODFadeMode.CrossFade;
                group.animateCrossFading = true;
                group.SetLODs(levels);
                group.RecalculateBounds();

                AddCollider(root, asset, lods, bounds);
                if (asset.name == "LampPost") AddLamp(root);
                if (asset.name == "WindmillBlades") root.AddComponent<Rotor>();

                string folder = ProjectPaths.Prefabs + "Dunia";
                ProjectPaths.EnsureFolder(folder);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, folder + "/" + asset.name + ".prefab");
                return new NatureEntry
                {
                    name = asset.name,
                    kind = asset.kind,
                    prefab = prefab,
                    lods = lods,
                    boundsMin = bounds.min,
                    boundsMax = bounds.max
                };
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        /// <summary>Batas pergantian LOD berdasarkan tinggi objek di layar.</summary>
        private static float ScreenHeight(int level, int count)
        {
            if (level == count - 1) return 0.006f;
            return level == 0 ? 0.28f : 0.09f;
        }

        private static void AddCollider(GameObject root, AssetInfo asset, NatureLod[] lods, Bounds bounds)
        {
            switch (asset.collider)
            {
                case "mesh":
                    MeshCollider mesh = root.AddComponent<MeshCollider>();
                    // Batu memakai LOD yang lebih ringan; bangunan hanya punya satu mesh.
                    mesh.sharedMesh = lods[lods.Length > 1 ? 1 : 0].mesh;
                    break;
                case "trunk":
                    CapsuleCollider trunk = root.AddComponent<CapsuleCollider>();
                    bool tree = asset.kind == "tree";
                    trunk.radius = tree ? 0.30f : 0.14f;
                    trunk.height = tree ? Mathf.Min(bounds.size.y * 0.55f, 5f) : bounds.max.y;
                    trunk.center = new Vector3(0f, trunk.height * 0.5f, 0f);
                    break;
            }
        }

        private static void AddLamp(GameObject root)
        {
            GameObject child = new GameObject("Cahaya");
            child.transform.SetParent(root.transform, false);
            child.transform.localPosition = LanternOffset;
            child.AddHDLight(LightType.Point);
            Light source = child.GetComponent<Light>();
            source.color = new Color(1f, 0.74f, 0.42f);
            source.useColorTemperature = false;
            source.range = 13f;
            source.shadows = LightShadows.None;
            source.enabled = false;
            WorldLamp lamp = root.AddComponent<WorldLamp>();
            lamp.source = source;
            lamp.offset = LanternOffset;
            lamp.range = 9f;
        }
    }
}

using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Lumenfall.EditorTools
{
    /// <summary>Mengubah peta tinggi dan peta lapisan menjadi Terrain, beserta tiruannya untuk ray tracing.</summary>
    internal static class TerrainFactory
    {
        public const float Size = 2048f;
        public const float Height = 420f;
        public const float BaseLevel = -40f;
        /// <summary>Layer yang hanya dilihat ray tracing. Kamera tidak menggambarnya.</summary>
        public const int RayOnlyLayer = 31;

        private const int HeightResolution = 2049;
        private const int SplatResolution = 1024;
        private const int ProxyChunks = 8;
        private const int ProxyQuads = 64;

        private struct Layer
        {
            public string texture;
            public float tile;
            public float normal;

            public Layer(string texture, float tile, float normal)
            {
                this.texture = texture;
                this.tile = tile;
                this.normal = normal;
            }
        }

        // Urutan lapisan harus sama dengan isi Splatmap.bytes.
        private static readonly Layer[] Layers =
        {
            new Layer("G_Grass", 4.5f, 0.8f),
            new Layer("G_Meadow", 4.5f, 0.8f),
            new Layer("G_Dirt", 5f, 1f),
            new Layer("G_Rock", 12f, 1.1f),
            new Layer("G_Sand", 6f, 0.7f),
            new Layer("G_Snow", 6f, 0.8f),
            new Layer("G_Forest", 4.5f, 1f),
            new Layer("G_Ash", 6f, 1f)
        };

        public static TerrainData BuildData()
        {
            string path = ProjectPaths.Terrain + "Aurelis.asset";
            ProjectPaths.EnsureFolder(ProjectPaths.Terrain);
            // Data dibuat ulang dari nol supaya peta lapisan lama tidak menumpuk di dalam aset.
            if (AssetDatabase.LoadAssetAtPath<TerrainData>(path) != null) AssetDatabase.DeleteAsset(path);
            TerrainData data = new TerrainData { name = "Aurelis" };
            AssetDatabase.CreateAsset(data, path);

            data.heightmapResolution = HeightResolution;
            data.baseMapResolution = 1024;
            data.alphamapResolution = SplatResolution;
            data.size = new Vector3(Size, Height, Size);
            data.SetHeights(0, 0, ReadHeights());
            data.terrainLayers = BuildLayers();
            data.SetAlphamaps(0, 0, ReadSplat());
            foreach (Texture2D texture in data.alphamapTextures)
            {
                if (!AssetDatabase.Contains(texture)) AssetDatabase.AddObjectToAsset(texture, data);
            }
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            return data;
        }

        private static float[,] ReadHeights()
        {
            byte[] bytes = File.ReadAllBytes(ProjectPaths.World + "Heightmap.bytes");
            if (bytes.Length != HeightResolution * HeightResolution * 2) throw new InvalidDataException("Ukuran Heightmap.bytes tidak sesuai.");
            float[,] heights = new float[HeightResolution, HeightResolution];
            for (int z = 0, i = 0; z < HeightResolution; z++)
            {
                for (int x = 0; x < HeightResolution; x++, i += 2) heights[z, x] = (bytes[i] | (bytes[i + 1] << 8)) / 65535f;
            }
            return heights;
        }

        private static float[,,] ReadSplat()
        {
            byte[] bytes = File.ReadAllBytes(ProjectPaths.World + "Splatmap.bytes");
            if (bytes.Length != SplatResolution * SplatResolution * Layers.Length) throw new InvalidDataException("Ukuran Splatmap.bytes tidak sesuai.");
            float[,,] weights = new float[SplatResolution, SplatResolution, Layers.Length];
            int i = 0;
            for (int z = 0; z < SplatResolution; z++)
            {
                for (int x = 0; x < SplatResolution; x++)
                {
                    float total = 0f;
                    for (int k = 0; k < Layers.Length; k++) total += bytes[i + k];
                    total = Mathf.Max(total, 1f);
                    for (int k = 0; k < Layers.Length; k++) weights[z, x, k] = bytes[i + k] / total;
                    i += Layers.Length;
                }
            }
            return weights;
        }

        private static TerrainLayer[] BuildLayers()
        {
            TerrainLayer[] result = new TerrainLayer[Layers.Length];
            for (int i = 0; i < Layers.Length; i++)
            {
                Layer source = Layers[i];
                TerrainLayer layer = new TerrainLayer
                {
                    diffuseTexture = MaterialFactory.LoadTexture(ProjectPaths.Textures, source.texture + "_A"),
                    normalMapTexture = MaterialFactory.LoadTexture(ProjectPaths.Textures, source.texture + "_N"),
                    maskMapTexture = MaterialFactory.LoadTexture(ProjectPaths.Textures, source.texture + "_M"),
                    tileSize = new Vector2(source.tile, source.tile),
                    normalScale = source.normal,
                    metallic = 0f,
                    smoothness = 0.2f,
                    maskMapRemapMin = Vector4.zero,
                    maskMapRemapMax = new Vector4(0f, 1f, 1f, 0.7f)
                };
                result[i] = ProjectPaths.Save(layer, ProjectPaths.Terrain + source.texture + ".terrainlayer");
            }
            return result;
        }

        public static Material BuildMaterial()
        {
            Shader shader = Shader.Find("HDRP/TerrainLit");
            if (shader == null) throw new InvalidOperationException("Shader HDRP/TerrainLit tidak ditemukan.");
            Material material = new Material(shader) { enableInstancing = true };
            material.SetFloat("_EnableHeightBlend", 1f);
            material.SetFloat("_HeightTransition", 0.18f);
            material.SetFloat("_EnableInstancedPerPixelNormal", 1f);
            HDMaterial.ValidateMaterial(material);
            MaterialFactory.SwitchShader(material, SurfaceShaderBuilder.Terrain());
            return ProjectPaths.Save(material, ProjectPaths.Terrain + "Terrain.mat");
        }

        public static Terrain Place(TerrainData data, Material material, Transform parent)
        {
            GameObject item = new GameObject("Daratan") { isStatic = true };
            item.transform.SetParent(parent, false);
            item.transform.position = new Vector3(-Size * 0.5f, BaseLevel, -Size * 0.5f);
            Terrain terrain = item.AddComponent<Terrain>();
            terrain.materialTemplate = material;
            terrain.terrainData = data;
            item.AddComponent<TerrainCollider>().terrainData = data;
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 3f;
            terrain.basemapDistance = 4000f;
            terrain.shadowCastingMode = ShadowCastingMode.On;
            terrain.reflectionProbeUsage = ReflectionProbeUsage.Off;
            terrain.allowAutoConnect = false;
            // Petak terrain menyusun ulang struktur ray tracing-nya setiap kali tingkat detailnya berubah, misalnya saat kamera
            // mendekat untuk dialog, dan itu membuat permainan tersendat. Tugasnya diambil alih tiruan tanah di bawah ini.
            terrain.enableHeightmapRayTracing = false;
            return terrain;
        }

        // ------------------------------------------------------------------ tiruan untuk ray tracing

        /// <summary>
        /// Terrain aslinya tidak diikutkan dalam ray tracing. Tiruan ringan ini membuat pantulan dan
        /// cahaya pantul tetap mengenal tanah, tanpa pernah digambar oleh kamera.
        /// </summary>
        public static void PlaceRayProxy(TerrainData data, Transform parent)
        {
            Material material = new Material(Shader.Find("HDRP/Lit"));
            Texture2D tint = AssetDatabase.LoadAssetAtPath<Texture2D>(ProjectPaths.World + "TerrainTint.png");
            material.SetTexture("_BaseColorMap", tint);
            material.SetFloat("_Smoothness", 0.12f);
            HDMaterial.ValidateMaterial(material);
            material = ProjectPaths.Save(material, ProjectPaths.Terrain + "TanahRayTracing.mat");

            string path = ProjectPaths.Terrain + "TanahRayTracing.asset";
            if (AssetDatabase.LoadMainAssetAtPath(path) != null) AssetDatabase.DeleteAsset(path);
            GameObject group = new GameObject("Tanah untuk Ray Tracing") { layer = RayOnlyLayer };
            group.transform.SetParent(parent, false);
            bool created = false;
            for (int cz = 0; cz < ProxyChunks; cz++)
            {
                for (int cx = 0; cx < ProxyChunks; cx++)
                {
                    Mesh mesh = ProxyMesh(data, cx, cz);
                    if (mesh == null) continue;
                    if (created) AssetDatabase.AddObjectToAsset(mesh, path);
                    else AssetDatabase.CreateAsset(mesh, path);
                    created = true;
                    GameObject item = new GameObject(mesh.name) { layer = RayOnlyLayer };
                    item.transform.SetParent(group.transform, false);
                    item.AddComponent<MeshFilter>().sharedMesh = mesh;
                    MeshRenderer renderer = item.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                    renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                    renderer.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Static;
                }
            }
            AssetDatabase.SaveAssets();
        }

        private static Mesh ProxyMesh(TerrainData data, int cx, int cz)
        {
            int side = ProxyQuads + 1;
            float span = 1f / (ProxyChunks * ProxyQuads);
            Vector3[] vertices = new Vector3[side * side];
            Vector3[] normals = new Vector3[side * side];
            Vector2[] uv = new Vector2[side * side];
            float highest = float.MinValue;
            for (int z = 0, i = 0; z < side; z++)
            {
                for (int x = 0; x < side; x++, i++)
                {
                    float u = (cx * ProxyQuads + x) * span;
                    float v = (cz * ProxyQuads + z) * span;
                    // Sedikit diturunkan agar sinar yang berawal dari permukaan asli tidak menabraknya.
                    float y = data.GetInterpolatedHeight(u, v) + BaseLevel - 0.18f;
                    highest = Mathf.Max(highest, y);
                    vertices[i] = new Vector3((u - 0.5f) * Size, y, (v - 0.5f) * Size);
                    normals[i] = data.GetInterpolatedNormal(u, v);
                    uv[i] = new Vector2(u, v);
                }
            }
            if (highest < -6f) return null;
            int[] triangles = new int[ProxyQuads * ProxyQuads * 6];
            for (int z = 0, t = 0; z < ProxyQuads; z++)
            {
                for (int x = 0; x < ProxyQuads; x++)
                {
                    int a = z * side + x;
                    triangles[t++] = a;
                    triangles[t++] = a + side;
                    triangles[t++] = a + side + 1;
                    triangles[t++] = a;
                    triangles[t++] = a + side + 1;
                    triangles[t++] = a + 1;
                }
            }
            Mesh mesh = new Mesh { name = "Tanah " + cx + "-" + cz };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

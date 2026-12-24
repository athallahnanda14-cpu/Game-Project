using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumenfall
{
    /// <summary>
    /// Rumput dan bunga di sekitar kamera. Rumpun dibuat per petak dari peta kepadatan,
    /// lalu digambar lewat GPU instancing sehingga padang tetap lebat dan ringan.
    /// </summary>
    public sealed class GrassField : MonoBehaviour
    {
        private const float CellSize = 12f;
        private const int BatchSize = 1000;
        private const int MapSize = 1024;
        private const int Channels = 5;

        private static readonly int RangeId = Shader.PropertyToID("_LF_GrassRange");

        private sealed class Cell
        {
            public Bounds bounds;
            public Matrix4x4[][] matrices;
            public int[] counts;
            public int touched;
        }

        private sealed class Plant
        {
            public string name;
            public NatureLod lod;
            public readonly List<Matrix4x4[]> batches = new List<Matrix4x4[]>();
            public int count;
        }

        private static readonly string[] PlantNames =
        {
            "GrassA", "GrassB", "GrassMeadow", "GrassAsh", "GrassSnow", "FlowerWhite", "FlowerBlue", "FlowerPink", "FlowerGlow", "Fern", "Mushrooms"
        };

        private readonly Dictionary<Vector2Int, Cell> cells = new Dictionary<Vector2Int, Cell>();
        private readonly List<Vector2Int> expired = new List<Vector2Int>();
        private readonly List<Vector2Int> order = new List<Vector2Int>();
        private readonly List<Matrix4x4>[] scratch = new List<Matrix4x4>[PlantNames.Length];
        private readonly Plane[] planes = new Plane[6];
        private Plant[] plants;
        private byte[] density;
        private float[,] heights;
        private int resolution;
        private float heightScale;
        private float heightOffset;
        private float amount = 1f;
        private float range = 85f;
        private int frame;
        private bool ready;
        private bool warm;

        private static Game Game => Game.Instance;

        private void Start()
        {
            GameCatalog catalog = GameCatalog.Instance;
            Terrain terrain = Terrain.activeTerrain;
            if (catalog == null || catalog.vegetation == null || terrain == null) return;
            density = catalog.vegetation.bytes;
            TerrainData data = terrain.terrainData;
            resolution = data.heightmapResolution;
            heights = data.GetHeights(0, 0, resolution, resolution);
            heightScale = data.size.y;
            heightOffset = terrain.transform.position.y;
            plants = new Plant[PlantNames.Length];
            for (int i = 0; i < plants.Length; i++)
            {
                NatureEntry entry = catalog.Nature(PlantNames[i]);
                plants[i] = new Plant { name = PlantNames[i], lod = entry != null && entry.lods.Length > 0 ? entry.lods[0] : null };
                scratch[i] = new List<Matrix4x4>(512);
            }
            for (int z = -9; z <= 9; z++)
            {
                for (int x = -9; x <= 9; x++) order.Add(new Vector2Int(x, z));
            }
            order.Sort((a, b) => a.sqrMagnitude.CompareTo(b.sqrMagnitude));
            Game.Graphics.Changed += Rebuild;
            Rebuild();
            ready = density.Length >= MapSize * MapSize * Channels;
        }

        private void OnDestroy()
        {
            if (Game != null && Game.Graphics != null) Game.Graphics.Changed -= Rebuild;
        }

        private void Rebuild()
        {
            UserSettings settings = Game.Graphics.Settings;
            float nextRange = Mathf.Clamp(settings.grassDistance, 30f, 105f);
            float nextAmount = Mathf.Clamp(settings.grassDensity, 0.1f, 1.4f);
            if (Mathf.Approximately(nextRange, range) && Mathf.Approximately(nextAmount, amount) && cells.Count > 0) return;
            range = nextRange;
            amount = nextAmount;
            cells.Clear();
            warm = false;
            Shader.SetGlobalVector(RangeId, new Vector4(range, range * 0.22f, 0f, 0f));
        }

        private float Height(float x, float z)
        {
            float fx = Mathf.Clamp01((x + WorldService.HalfSize) / (WorldService.HalfSize * 2f)) * (resolution - 1);
            float fz = Mathf.Clamp01((z + WorldService.HalfSize) / (WorldService.HalfSize * 2f)) * (resolution - 1);
            int ix = Mathf.Min((int)fx, resolution - 2);
            int iz = Mathf.Min((int)fz, resolution - 2);
            float tx = fx - ix;
            float tz = fz - iz;
            float a = Mathf.Lerp(heights[iz, ix], heights[iz, ix + 1], tx);
            float b = Mathf.Lerp(heights[iz + 1, ix], heights[iz + 1, ix + 1], tx);
            return Mathf.Lerp(a, b, tz) * heightScale + heightOffset;
        }

        /// <summary>Kerapatan tumbuhan. Nilai tipis di tepi pasir dan jalan dianggap kosong agar tidak ada rumpun yang tersesat.</summary>
        private float Density(float x, float z, int channel)
        {
            int ix = Mathf.Clamp((int)((x + WorldService.HalfSize) / (WorldService.HalfSize * 2f) * MapSize), 0, MapSize - 1);
            int iz = Mathf.Clamp((int)((z + WorldService.HalfSize) / (WorldService.HalfSize * 2f) * MapSize), 0, MapSize - 1);
            return Mathf.Clamp01((density[(iz * MapSize + ix) * Channels + channel] / 255f - 0.16f) / 0.62f);
        }

        private void LateUpdate()
        {
            if (!ready || Game.View == null) return;
            frame++;
            Vector3 eye = Game.View.transform.position;
            Vector2Int center = new Vector2Int(Mathf.FloorToInt(eye.x / CellSize), Mathf.FloorToInt(eye.z / CellSize));
            int budget = warm ? 7 : int.MaxValue;
            warm = true;
            GeometryUtility.CalculateFrustumPlanes(Game.View.Camera, planes);
            foreach (Plant plant in plants) plant.count = 0;

            foreach (Vector2Int offset in order)
            {
                Vector2Int key = center + offset;
                Vector3 middle = new Vector3((key.x + 0.5f) * CellSize, eye.y, (key.y + 0.5f) * CellSize);
                if (MathUtil.FlatDistance(middle, eye) > range + CellSize * 0.7f) continue;
                if (!cells.TryGetValue(key, out Cell cell))
                {
                    if (budget <= 0) continue;
                    budget--;
                    cell = Grow(key);
                    cells[key] = cell;
                }
                cell.touched = frame;
                if (!GeometryUtility.TestPlanesAABB(planes, cell.bounds)) continue;
                for (int i = 0; i < plants.Length; i++) Append(plants[i], cell.matrices[i], cell.counts[i]);
            }

            if (frame % 120 == 0) Trim();
            foreach (Plant plant in plants) Submit(plant, eye);
        }

        /// <summary>Membuat isi satu petak secara deterministik sehingga rumput selalu tumbuh di tempat yang sama.</summary>
        private Cell Grow(Vector2Int key)
        {
            foreach (List<Matrix4x4> list in scratch) list.Clear();
            System.Random random = new System.Random(key.x * 73856093 ^ key.y * 19349663);
            float originX = key.x * CellSize;
            float originZ = key.y * CellSize;
            float spacing = Mathf.Lerp(1.05f, 0.50f, Mathf.Clamp01(amount / 1.2f));
            int side = Mathf.CeilToInt(CellSize / spacing);
            float low = float.MaxValue;
            float high = float.MinValue;
            for (int gz = 0; gz < side; gz++)
            {
                for (int gx = 0; gx < side; gx++)
                {
                    float x = originX + (gx + (float)random.NextDouble()) * spacing;
                    float z = originZ + (gz + (float)random.NextDouble()) * spacing;
                    float pick = (float)random.NextDouble();
                    float variety = (float)random.NextDouble();
                    float turn = (float)random.NextDouble() * 360f;
                    float size = 0.75f + (float)random.NextDouble() * 0.6f;
                    int plant = Choose(x, z, pick, variety);
                    if (plant < 0) continue;
                    float y = Height(x, z);
                    if (y < 0.9f) continue;
                    float dx = Height(x + 0.6f, z) - Height(x - 0.6f, z);
                    float dz = Height(x, z + 0.6f) - Height(x, z - 0.6f);
                    Vector3 normal = new Vector3(-dx, 1.2f, -dz).normalized;
                    if (normal.y < 0.66f) continue;
                    Quaternion rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, normal), 0.75f) * Quaternion.Euler(0f, turn, 0f);
                    // Tinggi rumput bergelombang: ada bagian pendek seperti taman dan ada yang lebih lebat.
                    float tall = plant < 5 ? Mathf.Lerp(0.42f, 0.88f, Mathf.PerlinNoise(x * 0.043f + 131.7f, z * 0.043f + 71.3f)) : 0.80f;
                    scratch[plant].Add(Matrix4x4.TRS(new Vector3(x, y - 0.03f, z), rotation, new Vector3(size, size * tall, size)));
                    low = Mathf.Min(low, y);
                    high = Mathf.Max(high, y);
                }
            }
            if (low > high) low = high = 0f;
            Cell cell = new Cell { matrices = new Matrix4x4[plants.Length][], counts = new int[plants.Length] };
            for (int i = 0; i < plants.Length; i++)
            {
                cell.matrices[i] = scratch[i].Count > 0 ? scratch[i].ToArray() : Array.Empty<Matrix4x4>();
                cell.counts[i] = scratch[i].Count;
            }
            cell.bounds = new Bounds(
                new Vector3(originX + CellSize * 0.5f, (low + high) * 0.5f + 0.5f, originZ + CellSize * 0.5f),
                new Vector3(CellSize + 1.6f, high - low + 2.4f, CellSize + 1.6f));
            return cell;
        }

        private int Choose(float x, float z, float pick, float variety)
        {
            float grass = Density(x, z, 0);
            float meadow = Density(x, z, 1);
            float forest = Density(x, z, 2);
            float ash = Density(x, z, 3);
            float snow = Density(x, z, 4);
            if (pick < grass * 0.92f) return variety < 0.022f ? 5 : variety < 0.036f ? 6 : variety < 0.56f ? 0 : 1;
            pick -= grass * 0.92f;
            if (pick < meadow * 0.96f) return variety < 0.075f ? 5 : variety < 0.14f ? 7 : variety < 0.18f ? 6 : variety < 0.78f ? 2 : 0;
            pick -= meadow * 0.96f;
            if (pick < forest * 0.72f) return variety < 0.055f ? 9 : variety < 0.075f ? 8 : variety < 0.082f ? 10 : variety < 0.5f ? 0 : 1;
            pick -= forest * 0.72f;
            if (pick < ash * 0.34f) return 3;
            pick -= ash * 0.34f;
            return pick < snow * 0.07f ? 4 : -1;
        }

        private static void Append(Plant plant, Matrix4x4[] source, int count)
        {
            int copied = 0;
            while (copied < count)
            {
                int batch = plant.count / BatchSize;
                int offset = plant.count % BatchSize;
                while (plant.batches.Count <= batch) plant.batches.Add(new Matrix4x4[BatchSize]);
                int size = Mathf.Min(count - copied, BatchSize - offset);
                Array.Copy(source, copied, plant.batches[batch], offset, size);
                plant.count += size;
                copied += size;
            }
        }

        private void Submit(Plant plant, Vector3 eye)
        {
            if (plant.count == 0 || plant.lod == null || plant.lod.mesh == null) return;
            for (int start = 0, batch = 0; start < plant.count; start += BatchSize, batch++)
            {
                int count = Mathf.Min(BatchSize, plant.count - start);
                for (int sub = 0; sub < plant.lod.mesh.subMeshCount && sub < plant.lod.materials.Length; sub++)
                {
                    if (plant.lod.materials[sub] == null) continue;
                    RenderParams parameters = new RenderParams(plant.lod.materials[sub])
                    {
                        worldBounds = new Bounds(eye, new Vector3(range * 2.4f, 260f, range * 2.4f)),
                        shadowCastingMode = ShadowCastingMode.Off,
                        receiveShadows = true,
                        lightProbeUsage = LightProbeUsage.Off,
                        motionVectorMode = MotionVectorGenerationMode.Camera
                    };
                    Graphics.RenderMeshInstanced(parameters, plant.lod.mesh, sub, plant.batches[batch], count);
                }
            }
        }

        private void Trim()
        {
            expired.Clear();
            foreach (KeyValuePair<Vector2Int, Cell> pair in cells)
            {
                if (frame - pair.Value.touched > 240) expired.Add(pair.Key);
            }
            foreach (Vector2Int key in expired) cells.Remove(key);
        }
    }
}

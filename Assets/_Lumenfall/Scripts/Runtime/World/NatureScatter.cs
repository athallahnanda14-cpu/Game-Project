using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumenfall
{
    /// <summary>
    /// Menampilkan ribuan pohon, batu, dan semak. Objek dekat memakai GameObject lengkap dengan
    /// collider, bayangan, dan ray tracing; objek jauh digambar dengan GPU instancing.
    /// </summary>
    public sealed class NatureScatter : MonoBehaviour
    {
        private const float CellSize = 64f;
        private const int BatchSize = 1000;
        private const int SpawnPerFrame = 36;

        private struct Placement
        {
            public int type;
            public Vector3 position;
            public float yaw;
            public float scale;
            public Matrix4x4 matrix;
            public GameObject instance;
        }

        private sealed class Cell
        {
            public readonly List<int> items = new List<int>();
            public Bounds bounds;
        }

        private sealed class Kind
        {
            public NatureEntry entry;
            public float nearRange;
            public float farRange;
            public readonly Stack<GameObject> pool = new Stack<GameObject>();
            public readonly List<Matrix4x4[]>[] batches = { new List<Matrix4x4[]>(), new List<Matrix4x4[]>() };
            public readonly int[] counts = new int[2];
        }

        private Placement[] placements = Array.Empty<Placement>();
        private readonly Dictionary<Vector2Int, Cell> cells = new Dictionary<Vector2Int, Cell>();
        private readonly List<int> nearby = new List<int>();
        private readonly HashSet<int> spawned = new HashSet<int>();
        private readonly List<int> removal = new List<int>();
        private readonly Plane[] planes = new Plane[6];
        private Kind[] kinds = Array.Empty<Kind>();
        private Vector3 lastScan = new Vector3(0f, -9999f, 0f);
        private bool ready;
        private bool warm;

        private static Game Game => Game.Instance;

        [Serializable]
        private sealed class InfoFile
        {
            public string[] types;
        }

        private void Start()
        {
            GameCatalog catalog = GameCatalog.Instance;
            if (catalog == null || catalog.placements == null || catalog.worldInfo == null) return;
            InfoFile info = JsonUtility.FromJson<InfoFile>(catalog.worldInfo.text);
            kinds = new Kind[info.types.Length];
            for (int i = 0; i < kinds.Length; i++)
            {
                NatureEntry entry = catalog.Nature(info.types[i]);
                string kind = entry != null ? entry.kind : string.Empty;
                kinds[i] = new Kind { entry = entry };
                bool cliff = info.types[i].StartsWith("Cliff", StringComparison.Ordinal);
                kinds[i].nearRange = kind == "tree" ? 84f : cliff ? 260f : kind == "rock" ? 72f : 56f;
                kinds[i].farRange = kind == "tree" ? 1500f : cliff ? 2200f : kind == "rock" ? 420f : 260f;
            }
            Read(catalog.placements.bytes);
            ready = true;
        }

        private void Read(byte[] bytes)
        {
            using (BinaryReader reader = new BinaryReader(new MemoryStream(bytes)))
            {
                int count = reader.ReadInt32();
                placements = new Placement[count];
                for (int i = 0; i < count; i++)
                {
                    Placement item = new Placement
                    {
                        type = reader.ReadInt32(),
                        position = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle()),
                        yaw = reader.ReadSingle(),
                        scale = reader.ReadSingle()
                    };
                    item.matrix = Matrix4x4.TRS(item.position, Quaternion.Euler(0f, item.yaw, 0f), Vector3.one * item.scale);
                    placements[i] = item;
                    Vector2Int key = Key(item.position);
                    if (!cells.TryGetValue(key, out Cell cell))
                    {
                        cell = new Cell { bounds = new Bounds(item.position, Vector3.one) };
                        cells[key] = cell;
                    }
                    cell.items.Add(i);
                    cell.bounds.Encapsulate(new Bounds(item.position + Vector3.up * 6f, new Vector3(16f, 22f, 16f)));
                }
            }
        }

        private static Vector2Int Key(Vector3 position)
        {
            return new Vector2Int(Mathf.FloorToInt(position.x / CellSize), Mathf.FloorToInt(position.z / CellSize));
        }

        private void LateUpdate()
        {
            if (!ready || Game == null || Game.View == null) return;
            Vector3 eye = Game.View.transform.position;
            if ((eye - lastScan).sqrMagnitude > 64f)
            {
                lastScan = eye;
                Scan(eye);
            }
            SpawnPending(warm ? SpawnPerFrame : int.MaxValue);
            warm = true;
            DrawFar(eye);
        }

        private void Scan(Vector3 eye)
        {
            nearby.Clear();
            removal.Clear();
            foreach (int index in spawned)
            {
                Placement item = placements[index];
                float limit = kinds[item.type].nearRange + 14f;
                if (MathUtil.FlatDistance(item.position, eye) > limit) removal.Add(index);
            }
            foreach (int index in removal) Recycle(index);

            int reach = Mathf.CeilToInt(270f / CellSize);
            Vector2Int center = Key(eye);
            for (int z = -reach; z <= reach; z++)
            {
                for (int x = -reach; x <= reach; x++)
                {
                    if (!cells.TryGetValue(center + new Vector2Int(x, z), out Cell cell)) continue;
                    foreach (int index in cell.items)
                    {
                        if (spawned.Contains(index)) continue;
                        Placement item = placements[index];
                        if (MathUtil.FlatDistance(item.position, eye) < kinds[item.type].nearRange) nearby.Add(index);
                    }
                }
            }
            nearby.Sort((a, b) => (placements[b].position - eye).sqrMagnitude.CompareTo((placements[a].position - eye).sqrMagnitude));
        }

        private void SpawnPending(int limit)
        {
            for (int i = 0; i < limit && nearby.Count > 0; i++)
            {
                int index = nearby[nearby.Count - 1];
                nearby.RemoveAt(nearby.Count - 1);
                if (spawned.Contains(index)) continue;
                Placement item = placements[index];
                Kind kind = kinds[item.type];
                if (kind.entry == null || kind.entry.prefab == null) continue;
                GameObject instance = kind.pool.Count > 0 ? kind.pool.Pop() : Instantiate(kind.entry.prefab, transform);
                instance.transform.SetPositionAndRotation(item.position, Quaternion.Euler(0f, item.yaw, 0f));
                instance.transform.localScale = Vector3.one * item.scale;
                instance.SetActive(true);
                item.instance = instance;
                placements[index] = item;
                spawned.Add(index);
            }
        }

        private void Recycle(int index)
        {
            spawned.Remove(index);
            Placement item = placements[index];
            if (item.instance != null)
            {
                item.instance.SetActive(false);
                kinds[item.type].pool.Push(item.instance);
            }
            item.instance = null;
            placements[index] = item;
        }

        private void DrawFar(Vector3 eye)
        {
            GeometryUtility.CalculateFrustumPlanes(Game.View.Camera, planes);
            foreach (Kind kind in kinds)
            {
                kind.counts[0] = 0;
                kind.counts[1] = 0;
            }
            foreach (Cell cell in cells.Values)
            {
                if (!GeometryUtility.TestPlanesAABB(planes, cell.bounds)) continue;
                foreach (int index in cell.items)
                {
                    ref Placement item = ref placements[index];
                    if (item.instance != null) continue;
                    Kind kind = kinds[item.type];
                    if (kind.entry == null || kind.entry.lods == null || kind.entry.lods.Length == 0) continue;
                    float distance = MathUtil.FlatDistance(item.position, eye);
                    if (distance > kind.farRange) continue;
                    int level = distance > kind.nearRange * 1.9f ? 1 : 0;
                    Append(kind, level, item.matrix);
                }
            }
            foreach (Kind kind in kinds)
            {
                for (int level = 0; level < 2; level++) Submit(kind, level, eye);
            }
        }

        private static void Append(Kind kind, int level, Matrix4x4 matrix)
        {
            int count = kind.counts[level];
            int batch = count / BatchSize;
            List<Matrix4x4[]> list = kind.batches[level];
            while (list.Count <= batch) list.Add(new Matrix4x4[BatchSize]);
            list[batch][count % BatchSize] = matrix;
            kind.counts[level] = count + 1;
        }

        private static void Submit(Kind kind, int level, Vector3 eye)
        {
            int total = kind.counts[level];
            if (total == 0) return;
            NatureLod[] lods = kind.entry.lods;
            NatureLod lod = lods[Mathf.Min(level + 1, lods.Length - 1)];
            if (lod.mesh == null) return;
            for (int start = 0, batch = 0; start < total; start += BatchSize, batch++)
            {
                int count = Mathf.Min(BatchSize, total - start);
                for (int sub = 0; sub < lod.mesh.subMeshCount && sub < lod.materials.Length; sub++)
                {
                    if (lod.materials[sub] == null) continue;
                    RenderParams parameters = new RenderParams(lod.materials[sub])
                    {
                        worldBounds = new Bounds(eye, new Vector3(4400f, 1200f, 4400f)),
                        shadowCastingMode = level == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off,
                        receiveShadows = true,
                        lightProbeUsage = LightProbeUsage.Off,
                        motionVectorMode = MotionVectorGenerationMode.Camera
                    };
                    Graphics.RenderMeshInstanced(parameters, lod.mesh, sub, kind.batches[level][batch], count);
                }
            }
        }
    }
}

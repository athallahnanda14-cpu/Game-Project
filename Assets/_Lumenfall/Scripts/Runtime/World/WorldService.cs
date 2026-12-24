using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lumenfall
{
    public enum Surface
    {
        Grass,
        Dirt,
        Stone,
        Sand,
        Snow,
        Ash,
        Wood
    }

    public static class WorldMask
    {
        /// <summary>Karakter memakai layer bawaan "Ignore Raycast" sehingga tidak perlu layer khusus.</summary>
        public const int CharacterLayer = 2;

        public static readonly int Solid = ~((1 << 2) | (1 << 5));
    }

    [Serializable]
    public sealed class WorldPlace
    {
        public string name;
        public float x;
        public float y;
        public float z;

        public Vector3 Position => new Vector3(x, y, z);
    }

    /// <summary>Menjawab pertanyaan tentang dunia: tinggi tanah, jenis permukaan, dan wilayah.</summary>
    public sealed class WorldService : MonoBehaviour
    {
        public const float SeaLevel = 0f;
        public const float HalfSize = 1024f;

        public Terrain Terrain { get; private set; }
        public RegionData Region { get; private set; }

        private GameDatabase database;
        private float regionTimer;

        public void Initialize(GameDatabase data)
        {
            database = data;
            Terrain = Terrain.activeTerrain;
            if (Terrain == null) Terrain = FindFirstObjectByType<Terrain>();
            if (Terrain == null) Debug.LogWarning("[Lumenfall] Terrain belum ada di scene. Jalankan Tools/Lumenfall/Bangun Ulang Semua.");
        }

        public float Height(float x, float z)
        {
            if (Terrain == null) return 0f;
            return Terrain.SampleHeight(new Vector3(x, 0f, z)) + Terrain.transform.position.y;
        }

        /// <summary>Titik pijakan pada koordinat tertentu, termasuk lantai bangunan.</summary>
        public Vector3 Ground(float x, float z, float searchFrom = 60f)
        {
            float terrainHeight = Height(x, z);
            Vector3 origin = new Vector3(x, terrainHeight + searchFrom, z);
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, searchFrom + 5f, WorldMask.Solid, QueryTriggerInteraction.Ignore))
            {
                if (hit.point.y < terrainHeight + 4f) return hit.point;
            }
            return new Vector3(x, terrainHeight, z);
        }

        public Vector3 Normal(float x, float z)
        {
            if (Terrain == null) return Vector3.up;
            TerrainData data = Terrain.terrainData;
            Vector3 local = new Vector3(x, 0f, z) - Terrain.transform.position;
            return data.GetInterpolatedNormal(local.x / data.size.x, local.z / data.size.z);
        }

        public Surface SurfaceAt(Vector3 position)
        {
            if (Physics.Raycast(position + Vector3.up * 0.6f, Vector3.down, out RaycastHit hit, 2f, WorldMask.Solid, QueryTriggerInteraction.Ignore)
                && !(hit.collider is TerrainCollider))
            {
                string label = hit.collider.name;
                return label.StartsWith("Bridge", StringComparison.Ordinal) || label.StartsWith("Crate", StringComparison.Ordinal) ? Surface.Wood : Surface.Stone;
            }
            if (Terrain == null) return Surface.Grass;
            TerrainData data = Terrain.terrainData;
            Vector3 local = position - Terrain.transform.position;
            int x = Mathf.Clamp((int)(local.x / data.size.x * data.alphamapWidth), 0, data.alphamapWidth - 1);
            int z = Mathf.Clamp((int)(local.z / data.size.z * data.alphamapHeight), 0, data.alphamapHeight - 1);
            float[,,] weights = data.GetAlphamaps(x, z, 1, 1);
            int best = 0;
            for (int i = 1; i < weights.GetLength(2); i++)
            {
                if (weights[0, 0, i] > weights[0, 0, best]) best = i;
            }
            switch (best)
            {
                case 2: return Surface.Dirt;
                case 3: return Surface.Stone;
                case 4: return Surface.Sand;
                case 5: return Surface.Snow;
                case 7: return Surface.Ash;
                default: return Surface.Grass;
            }
        }

        public RegionData FindRegion(Vector3 position)
        {
            RegionData best = null;
            float bestScore = float.MaxValue;
            foreach (RegionData region in database.Regions)
            {
                float dx = position.x - region.x;
                float dz = position.z - region.z;
                float score = Mathf.Sqrt(dx * dx + dz * dz) / Mathf.Max(region.radius, 1f);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = region;
                }
            }
            return best;
        }

        private void Update()
        {
            Game game = Game.Instance;
            if (game == null || game.Player == null || game.Mode == GameMode.Title) return;
            regionTimer -= Time.deltaTime;
            if (regionTimer > 0f) return;
            regionTimer = 1f;
            RegionData region = FindRegion(game.Player.transform.position);
            if (region == null || region == Region) return;
            Region = region;
            GameEvents.RaiseRegionEntered(region.name, region.subtitle);
        }
    }
}

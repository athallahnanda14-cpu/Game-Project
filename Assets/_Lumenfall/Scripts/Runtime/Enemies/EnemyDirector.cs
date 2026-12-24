using System.Collections.Generic;
using UnityEngine;

namespace Lumenfall
{
    /// <summary>
    /// Mengatur kemunculan musuh per perkemahan, giliran menyerang, dan pencarian target.
    /// </summary>
    public sealed class EnemyDirector : MonoBehaviour
    {
        private const float SpawnDistance = 105f;
        private const float DespawnDistance = 150f;
        private const float RespawnSeconds = 420f;

        private sealed class Camp
        {
            public CampData data;
            public readonly List<Enemy> members = new List<Enemy>();
            public bool spawned;
            public bool cleared;
            public float respawnAt;
        }

        /// <summary>Satu musuh yang menunggu giliran dibuat.</summary>
        private sealed class Order
        {
            public Camp camp;
            public string group;
            public string enemy;
            public Vector3 point;
            public float yaw;
            public int level;
            public bool aggressive;
        }

        private readonly List<Order> orders = new List<Order>();
        private readonly List<Enemy> active = new List<Enemy>();
        private readonly List<Enemy> tokens = new List<Enemy>();
        private readonly List<Camp> camps = new List<Camp>();
        private readonly Dictionary<string, List<Enemy>> groups = new Dictionary<string, List<Enemy>>();
        private float slowTimer;
        private float slowScale = 1f;
        private float combatTimer;
        private float scanTimer;
        private float orderTimer;

        public IReadOnlyList<Enemy> Active => active;
        public Enemy Boss { get; private set; }
        public bool InCombat => combatTimer > 0f;
        public float GlobalSlow => slowTimer > 0f ? slowScale : 1f;
        private int MaxTokens => Game.Save.Data.adventureLevel >= 12 ? 3 : 2;

        private static Game Game => Game.Instance;

        private void Awake()
        {
            GameEvents.EnemyDefeated += OnDefeated;
        }

        private void OnDestroy()
        {
            GameEvents.EnemyDefeated -= OnDefeated;
        }

        /// <summary>Menyiapkan daftar perkemahan. Musuh baru dibuat saat pemain mendekat.</summary>
        public void Populate()
        {
            Clear();
            camps.Clear();
            foreach (CampData data in Game.Database.Camps) camps.Add(new Camp { data = data });
        }

        public void Clear()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (active[i] != null) Destroy(active[i].gameObject);
            }
            orders.Clear();
            active.Clear();
            tokens.Clear();
            groups.Clear();
            Boss = null;
            combatTimer = 0f;
        }

        /// <summary>Dipanggil musuh yang akan hilang supaya tidak ada sistem lain yang masih merujuknya.</summary>
        public void Forget(Enemy enemy)
        {
            active.Remove(enemy);
            tokens.Remove(enemy);
            if (Boss == enemy) Boss = null;
        }

        public Enemy Spawn(string id, Vector3 position, float yaw, int level, string campId)
        {
            EnemyData data = Game.Database.Enemy(id);
            if (data == null)
            {
                Debug.LogWarning("[Lumenfall] Data musuh tidak ditemukan: " + id);
                return null;
            }
            GameObject item = new GameObject(data.name) { layer = WorldMask.CharacterLayer };
            item.transform.SetParent(transform, false);
            item.AddComponent<CharacterController>();
            Enemy enemy = item.AddComponent<Enemy>();
            enemy.Setup(data, level, campId, position, yaw);
            active.Add(enemy);
            if (data.boss) Boss = enemy;
            return enemy;
        }

        /// <summary>Memunculkan kelompok musuh untuk misi dan memantau kapan semuanya kalah.</summary>
        public void SpawnGroup(string groupId, string[] enemies, Vector3 center, int level, bool aggressive)
        {
            if (Waiting(groupId) || groups.TryGetValue(groupId, out List<Enemy> existing) && existing.Exists(item => item != null && item.Alive)) return;
            groups[groupId] = new List<Enemy>();
            for (int i = 0; i < enemies.Length; i++)
            {
                Vector3 offset = enemies.Length == 1 ? Vector3.zero : Quaternion.Euler(0f, i * 360f / enemies.Length, 0f) * Vector3.forward * (3.4f + enemies.Length * 0.35f);
                Vector3 point = Game.World.Ground(center.x + offset.x, center.z + offset.z, 12f) + Vector3.up * 0.1f;
                Vector3 facing = Game.Player.transform.position - point;
                orders.Add(new Order { group = groupId, enemy = enemies[i], point = point, yaw = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg, level = level, aggressive = aggressive });
            }
            Game.Audio.Play("enemy_spawn", center, 0.8f);
        }

        public bool GroupDefeated(string groupId)
        {
            return !Waiting(groupId) && groups.TryGetValue(groupId, out List<Enemy> list) && !list.Exists(item => item != null && item.Alive);
        }

        private bool Waiting(string groupId)
        {
            return orders.Exists(item => item.group == groupId);
        }

        /// <summary>Musuh dibuat satu per satu supaya kemunculan satu kelompok tidak membuat gambar tersendat.</summary>
        private void FulfilNext()
        {
            Order order = orders[0];
            orders.RemoveAt(0);
            Enemy enemy = Spawn(order.enemy, order.point, order.yaw, order.level, order.camp != null ? order.camp.data.id : order.group);
            if (enemy == null) return;
            if (order.camp != null)
            {
                order.camp.members.Add(enemy);
                return;
            }
            if (groups.TryGetValue(order.group, out List<Enemy> list)) list.Add(enemy);
            Game.Vfx.Rune(order.point, ElementPalette.Of(Element.Umbra), 1.4f, 1.2f);
            Game.Vfx.Motes(order.point + Vector3.up, ElementPalette.Of(Element.Umbra), 18, 0.7f, 2f, 0.24f);
            if (order.aggressive) enemy.Alert(false);
        }

        public void ForgetGroup(string groupId)
        {
            orders.RemoveAll(item => item.group == groupId);
            groups.Remove(groupId);
        }

        private void OnDefeated(Enemy enemy)
        {
            tokens.Remove(enemy);
            int gold = Mathf.RoundToInt(enemy.Data.gold * (1f + enemy.Level * 0.06f));
            int experience = Mathf.RoundToInt(enemy.Data.experience * (1f + enemy.Level * 0.09f));
            Game.Save.Data.gold += gold;
            Game.Party.GainExperience(experience);
            GrantAdventure(Mathf.Max(4, enemy.Data.experience / 6));
            GameEvents.RaiseItemGained("gold", gold);
            if (Random.value < (enemy.Data.heavy ? 0.7f : 0.22f))
            {
                Game.Save.Data.ores++;
                GameEvents.RaiseItemGained("ore", 1);
            }
            if (Random.value < (enemy.Data.heavy ? 0.6f : 0.18f))
            {
                Game.Save.Data.journals++;
                GameEvents.RaiseItemGained("journal", 1);
            }
            GameEvents.RaiseInventoryChanged();
            if (enemy == Boss) Boss = null;
            CheckCamp(enemy.CampId);
        }

        public static void GrantAdventure(int amount)
        {
            int levels = Game.Inventory.AddAdventureExperience(amount);
            if (levels <= 0) return;
            GameEvents.ShowBanner("Tingkat Petualang " + Game.Save.Data.adventureLevel, "Hadiah: " + 60 * levels + " Lumen");
            Game.Audio.PlayInterface("levelup");
        }

        private void CheckCamp(string campId)
        {
            Camp camp = camps.Find(item => item.data.id == campId);
            if (camp == null || camp.cleared || orders.Exists(item => item.camp == camp) || camp.members.Exists(item => item != null && item.Alive)) return;
            camp.cleared = true;
            camp.respawnAt = Time.time + RespawnSeconds;
            GameEvents.RaiseCampCleared(campId);
        }

        public bool CampCleared(string campId)
        {
            Camp camp = camps.Find(item => item.data.id == campId);
            return camp != null && camp.cleared;
        }

        private int CampLevel(CampData data)
        {
            return Mathf.Max(data.level, Game.Save.Data.adventureLevel - 1);
        }

        private void Update()
        {
            if (Game == null || Game.Player == null || Game.Mode == GameMode.Title) return;
            active.RemoveAll(item => item == null);
            float dt = Time.deltaTime;
            slowTimer -= dt;
            combatTimer -= dt;
            foreach (Enemy enemy in active)
            {
                if (enemy.Alive && enemy.Aggro && enemy.State != EnemyState.Return && (enemy.transform.position - Game.Player.transform.position).sqrMagnitude < 1100f)
                {
                    combatTimer = 2.5f;
                    break;
                }
            }
            orderTimer -= dt;
            if (orders.Count > 0 && orderTimer <= 0f)
            {
                orderTimer = 0.08f;
                FulfilNext();
            }
            scanTimer -= dt;
            if (scanTimer > 0f) return;
            scanTimer = 0.7f;
            UpdateCamps();
        }

        private void UpdateCamps()
        {
            Vector3 player = Game.Player.transform.position;
            foreach (Camp camp in camps)
            {
                float distance = MathUtil.FlatDistance(player, new Vector3(camp.data.x, 0f, camp.data.z));
                if (camp.cleared && Time.time > camp.respawnAt && distance > SpawnDistance)
                {
                    camp.cleared = false;
                    camp.spawned = false;
                    camp.members.Clear();
                }
                if (!camp.spawned && !camp.cleared && distance < SpawnDistance) SpawnCamp(camp);
                else if (camp.spawned && !camp.cleared && distance > DespawnDistance)
                {
                    foreach (Enemy enemy in camp.members)
                    {
                        if (enemy != null) Destroy(enemy.gameObject);
                    }
                    orders.RemoveAll(item => item.camp == camp);
                    camp.members.Clear();
                    camp.spawned = false;
                }
            }
        }

        private void SpawnCamp(Camp camp)
        {
            camp.spawned = true;
            camp.members.Clear();
            int count = camp.data.enemies.Length;
            for (int i = 0; i < count; i++)
            {
                float angle = i * 360f / count + camp.data.x;
                float radius = count == 1 ? 0f : 4.5f + i % 2 * 2.4f;
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
                Vector3 point = Game.World.Ground(camp.data.x + offset.x, camp.data.z + offset.z, 12f) + Vector3.up * 0.08f;
                orders.Add(new Order { camp = camp, enemy = camp.data.enemies[i], point = point, yaw = angle + Random.Range(-60f, 60f), level = CampLevel(camp.data) });
            }
        }

        // ------------------------------------------------------------------ giliran menyerang

        public bool RequestToken(Enemy enemy)
        {
            tokens.RemoveAll(item => item == null || !item.Alive);
            if (tokens.Contains(enemy)) return true;
            if (tokens.Count >= MaxTokens && !enemy.Data.boss) return false;
            tokens.Add(enemy);
            return true;
        }

        public bool HasToken(Enemy enemy)
        {
            return tokens.Contains(enemy);
        }

        public void ReleaseToken(Enemy enemy)
        {
            tokens.Remove(enemy);
        }

        public void AlertCamp(Enemy source)
        {
            foreach (Enemy enemy in active)
            {
                if (enemy != source && enemy.CampId == source.CampId) enemy.Alert(false);
            }
        }

        // ------------------------------------------------------------------ pencarian

        public Enemy Nearest(Vector3 position, float range)
        {
            Enemy best = null;
            float bestDistance = range;
            foreach (Enemy enemy in active)
            {
                if (!enemy.Alive) continue;
                float distance = Vector3.Distance(enemy.Center, position + Vector3.up) - enemy.BodyRadius;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = enemy;
            }
            return best;
        }

        /// <summary>Target dengan nilai terbaik berdasarkan jarak dan arah.</summary>
        public Enemy BestTarget(Vector3 position, Vector3 forward, float range, float angle)
        {
            Enemy best = null;
            float bestScore = float.MaxValue;
            foreach (Enemy enemy in active)
            {
                if (!enemy.Alive) continue;
                Vector3 to = enemy.transform.position - position;
                float distance = MathUtil.Flat(to).magnitude - enemy.BodyRadius;
                if (distance > range || Mathf.Abs(to.y) > 14f) continue;
                float turn = Vector3.Angle(MathUtil.FlatDirection(forward, Vector3.forward), MathUtil.FlatDirection(to, forward));
                if (turn > angle * 0.5f && distance > 1.6f) continue;
                float score = distance + turn * 0.035f;
                if (enemy.Airborne) score -= 1f;
                if (score >= bestScore) continue;
                bestScore = score;
                best = enemy;
            }
            return best;
        }

        public Enemy FinisherCandidate(Vector3 position, float range)
        {
            Enemy best = null;
            float bestDistance = range;
            foreach (Enemy enemy in active)
            {
                if (!enemy.Alive || !enemy.Broken) continue;
                float distance = MathUtil.FlatDistance(enemy.transform.position, position) - enemy.BodyRadius;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = enemy;
            }
            return best;
        }

        /// <summary>Musuh yang serangannya akan mengenai pemain dalam waktu tertentu.</summary>
        public Enemy ThreatTo(PlayerController player, float window)
        {
            foreach (Enemy enemy in active)
            {
                if (!enemy.Alive || enemy.State != EnemyState.Attack) continue;
                float time = enemy.Brain.TimeToHit;
                if (time < 0f || time > window) continue;
                if (MathUtil.FlatDistance(enemy.transform.position, player.transform.position) <= enemy.Brain.ThreatRange + 0.9f) return enemy;
            }
            return null;
        }

        public Enemy RandomNear(Vector3 position, float range)
        {
            Enemy pick = null;
            int seen = 0;
            foreach (Enemy enemy in active)
            {
                if (!enemy.Alive || MathUtil.FlatDistance(enemy.transform.position, position) > range) continue;
                seen++;
                if (Random.Range(0, seen) == 0) pick = enemy;
            }
            return pick;
        }

        public bool AnyAliveNear(Vector3 position, float range)
        {
            foreach (Enemy enemy in active)
            {
                if (enemy.Alive && enemy.Aggro && MathUtil.FlatDistance(enemy.transform.position, position) < range) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ pengaruh area

        public void SlowAll(float scale, float seconds)
        {
            slowScale = scale;
            slowTimer = seconds;
            foreach (Enemy enemy in active)
            {
                if (enemy.Alive) enemy.Slow(scale, seconds);
            }
        }

        public void Pull(Vector3 center, float radius, float distance)
        {
            foreach (Enemy enemy in active)
            {
                if (!enemy.Alive) continue;
                Vector3 to = MathUtil.Flat(center - enemy.transform.position);
                float gap = to.magnitude;
                if (gap > radius || gap < 0.7f) continue;
                enemy.Drag(to / gap * Mathf.Min(distance, gap - 0.6f));
            }
        }

        public void FreezeNear(Vector3 center, float radius, float seconds)
        {
            foreach (Enemy enemy in active)
            {
                if (enemy.Alive && !enemy.Data.boss && MathUtil.FlatDistance(center, enemy.transform.position) < radius) enemy.FreezeSolid(seconds);
            }
        }
    }
}

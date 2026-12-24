using System.Collections.Generic;
using UnityEngine;

namespace Lumenfall
{
    /// <summary>Objek dunia yang bisa didekati dan ditekan tombol interaksinya.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        public string Id { get; protected set; }
        public abstract string Prompt { get; }
        public virtual float Range => 2.6f;
        public virtual bool Available => true;
        public virtual Vector3 Anchor => transform.position + Vector3.up * 1.6f;

        protected static Game Game => Game.Instance;

        public abstract void Interact();

        protected static GameObject SpawnNature(string model, Transform parent, Vector3 position, Quaternion rotation)
        {
            NatureEntry entry = Game.Catalog.Nature(model);
            if (entry == null || entry.prefab == null) return null;
            GameObject item = Instantiate(entry.prefab, position, rotation, parent);
            item.name = model;
            return item;
        }
    }

    /// <summary>Peti harta. Tingkatnya menentukan isi dan warna pendarnya.</summary>
    public sealed class Chest : Interactable
    {
        private ChestData data;
        private Transform lid;
        private float openAngle;
        private bool opened;
        private float sparkle;

        public override string Prompt => "Buka Peti";
        public override float Range => 2.4f;
        public override bool Available => !opened && Unlocked;
        public override Vector3 Anchor => transform.position + Vector3.up * 1.1f;
        private bool Unlocked => string.IsNullOrEmpty(campId) || Game.Enemies.CampCleared(campId);

        private string campId;

        public void Setup(ChestData chest, string guardedBy, float yaw)
        {
            data = chest;
            Id = chest.id;
            campId = guardedBy;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            SpawnNature("ChestBody", transform, transform.position, transform.rotation);
            GameObject top = SpawnNature("ChestLid", transform, transform.position, transform.rotation);
            if (top != null)
            {
                foreach (Collider item in top.GetComponentsInChildren<Collider>()) item.enabled = false;
                NatureEntry body = Game.Catalog.Nature("ChestBody");
                Vector3 hinge = new Vector3(0f, body.boundsMax.y, body.boundsMin.z);
                GameObject pivot = new GameObject("Engsel");
                pivot.transform.SetParent(transform, false);
                pivot.transform.localPosition = hinge;
                top.transform.SetParent(pivot.transform, true);
                top.transform.position = pivot.transform.position;
                lid = pivot.transform;
            }
            Refresh();
        }

        public void Refresh()
        {
            opened = Game.Save.Data.openedChests.Contains(Id);
            openAngle = opened ? -105f : 0f;
            if (lid != null) lid.localRotation = Quaternion.Euler(openAngle, 0f, 0f);
        }

        private Color Glow => data.tier == "precious" ? new Color(1f, 0.82f, 0.40f) : data.tier == "exquisite" ? new Color(0.72f, 0.58f, 1f) : new Color(0.56f, 0.86f, 1f);

        public override void Interact()
        {
            if (opened) return;
            opened = true;
            SaveData save = Game.Save.Data;
            save.openedChests.Add(Id);
            int lumen = data.tier == "precious" ? 60 : data.tier == "exquisite" ? 30 : 15;
            int gold = data.tier == "precious" ? 3200 : data.tier == "exquisite" ? 1500 : 700;
            save.lumen += lumen;
            save.gold += gold;
            GameEvents.RaiseItemGained("lumen", lumen);
            GameEvents.RaiseItemGained("gold", gold);
            int books = data.tier == "precious" ? 3 : data.tier == "exquisite" ? 2 : 1;
            save.journals += books;
            save.ores += books;
            GameEvents.RaiseItemGained("journal", books);
            GameEvents.RaiseItemGained("ore", books);
            if (data.tier == "precious")
            {
                save.limitedTickets++;
                GameEvents.RaiseItemGained("ticket", 1);
            }
            EnemyDirector.GrantAdventure(data.tier == "precious" ? 60 : 30);
            Vector3 center = transform.position + Vector3.up * 0.6f;
            Game.Vfx.Pillar(transform.position, Glow, 7f, 1.6f, 1f);
            Game.Vfx.Star(center, Glow, 4.4f, 0.5f);
            Game.Vfx.Motes(center, Glow, 50, 0.7f, 3.4f, 0.22f);
            Game.Vfx.Light(center, Glow, 9f, 2.4f, 0.9f);
            Game.Audio.Play("chest_open", center, 1f);
            GameEvents.RaiseChestOpened(Id);
            GameEvents.RaiseInventoryChanged();
        }

        private void Update()
        {
            if (opened && openAngle > -105f)
            {
                openAngle = MathUtil.Damp(openAngle, -106f, 6f, Time.deltaTime);
                if (lid != null) lid.localRotation = Quaternion.Euler(openAngle, 0f, 0f);
            }
            if (opened || Game == null || Game.Player == null) return;
            sparkle -= Time.deltaTime;
            if (sparkle > 0f || (transform.position - Game.Player.transform.position).sqrMagnitude > 1600f) return;
            sparkle = Unlocked ? 0.28f : 0.6f;
            if (Unlocked) Game.Vfx.Motes(transform.position + Vector3.up * 0.4f, Glow, 1, 0.6f, 0.9f, 0.16f);
            else Game.Vfx.Rune(transform.position, new Color(1f, 0.32f, 0.24f, 0.6f), 1.3f, 1f);
        }
    }

    /// <summary>Titik teleportasi. Sekali diaktifkan dapat dituju dari peta.</summary>
    public sealed class Waypoint : Interactable
    {
        private WaypointData data;
        private Transform crystal;
        private float pulse;

        public bool Unlocked => Game.Save.Data.waypoints.Contains(Id);
        public override string Prompt => Unlocked ? "Pulihkan Tim" : "Aktifkan Titik Teleportasi";
        public override float Range => 3.4f;
        public override Vector3 Anchor => transform.position + Vector3.up * 2.1f;
        public WaypointData Data => data;

        public Vector3 ArrivalPoint
        {
            get
            {
                Vector3 forward = Quaternion.Euler(0f, 200f, 0f) * Vector3.forward * 2.6f;
                return Game.World.Ground(transform.position.x + forward.x, transform.position.z + forward.z, 10f) + Vector3.up * 0.1f;
            }
        }

        public void Setup(WaypointData waypoint)
        {
            data = waypoint;
            Id = waypoint.id;
            SpawnNature("Waypoint", transform, transform.position, transform.rotation);
            GameObject gem = SpawnNature("WaypointCrystal", transform, transform.position + Vector3.up * 1.45f, transform.rotation);
            if (gem == null) return;
            foreach (Collider item in gem.GetComponentsInChildren<Collider>()) item.enabled = false;
            crystal = gem.transform;
        }

        public override void Interact()
        {
            Color color = new Color(0.52f, 0.88f, 1f);
            Vector3 center = transform.position + Vector3.up * 1.5f;
            if (Unlocked)
            {
                Game.Party.RestoreAll();
                Game.Audio.Play("heal", center, 0.9f);
                Game.Vfx.Motes(Game.Player.Center, new Color(0.6f, 1f, 0.8f), 30, 0.9f, 2f, 0.2f);
                GameEvents.ShowToast("Seluruh tim pulih");
                Game.SaveNow();
                return;
            }
            SaveData save = Game.Save.Data;
            save.waypoints.Add(Id);
            save.lumen += 40;
            GameEvents.RaiseItemGained("lumen", 40);
            EnemyDirector.GrantAdventure(50);
            Game.Vfx.Pillar(transform.position, color, 40f, 3f, 1.6f);
            Game.Vfx.Shockwave(transform.position, color, 9f, 0.9f);
            Game.Vfx.Star(center, Color.white, 6f, 0.6f);
            Game.Vfx.Motes(center, color, 60, 1.6f, 4f, 0.26f);
            Game.Vfx.Light(center, color, 14f, 3f, 1.3f);
            Game.View.Shake(0.3f);
            Game.Audio.Play("waypoint_on", center, 1f);
            Game.Party.RestoreAll();
            GameEvents.ShowBanner(data.name, "Titik teleportasi aktif");
            GameEvents.RaiseWaypointUnlocked(Id);
            GameEvents.RaiseInventoryChanged();
            Game.SaveNow();
        }

        private void Update()
        {
            if (crystal == null || Game == null || Game.Player == null) return;
            bool on = Unlocked;
            float bob = Mathf.Sin(Time.time * 1.4f + transform.position.x) * 0.12f;
            crystal.localPosition = new Vector3(0f, 1.45f + bob, 0f);
            crystal.Rotate(0f, (on ? 38f : 12f) * Time.deltaTime, 0f, Space.World);
            pulse -= Time.deltaTime;
            if (pulse > 0f || (transform.position - Game.Player.transform.position).sqrMagnitude > 3600f) return;
            pulse = on ? 0.16f : 0.5f;
            Color color = on ? new Color(0.5f, 0.88f, 1f) : new Color(1f, 0.55f, 0.35f);
            Game.Vfx.Motes(crystal.position, color, 1, 0.8f, 1.1f, 0.2f);
        }
    }

    /// <summary>Serpihan Cahaya yang tersebar di dunia; otomatis terambil saat disentuh.</summary>
    public sealed class LightShard : MonoBehaviour
    {
        private string id;
        private float phase;
        private float trail;

        public void Setup(string shardId)
        {
            id = shardId;
            phase = transform.position.x;
        }

        private void Update()
        {
            Game game = Game.Instance;
            if (game == null || game.Player == null || game.Mode != GameMode.Playing) return;
            Vector3 to = game.Player.Center - transform.position;
            float distance = to.magnitude;
            if (distance > 80f) return;
            trail -= Time.deltaTime;
            Color color = new Color(1f, 0.92f, 0.62f);
            Vector3 position = transform.position + Vector3.up * (Mathf.Sin(Time.time * 1.8f + phase) * 0.12f);
            if (trail <= 0f)
            {
                trail = 0.11f;
                game.Vfx.Star(position, color, 1.5f, 0.4f);
                game.Vfx.Motes(position, color, 1, 0.3f, 0.7f, 0.22f);
            }
            if (distance > 2.6f) return;
            transform.position += to.normalized * (Mathf.Max(6f, 16f / Mathf.Max(distance, 0.4f)) * Time.deltaTime);
            if (distance > 0.6f) return;
            game.Save.Data.shards.Add(id);
            game.Save.Data.lumen += 20;
            GameEvents.RaiseItemGained("lumen", 20);
            GameEvents.RaisePerformed("shard");
            GameEvents.RaiseInventoryChanged();
            game.Audio.Play("pickup", position, 0.8f);
            game.Vfx.Star(position, Color.white, 3f, 0.35f);
            game.Vfx.Motes(position, color, 20, 0.5f, 2f, 0.2f);
            Destroy(gameObject);
        }
    }

    /// <summary>Penduduk dunia dengan animasi santai, dialog, dan layanan.</summary>
    public sealed class Npc : Interactable
    {
        private NpcData data;
        private CharacterVisual visual;
        private Quaternion homeRotation;
        private float talkTimer;

        public NpcData Data => data;
        public CharacterVisual Visual => visual;
        public override string Prompt => data.service == "shop" ? "Berbelanja dengan " + data.name : data.service == "forge" ? "Menempa bersama " + data.name : "Berbicara dengan " + data.name;
        public override float Range => 2.9f;
        public override Vector3 Anchor => transform.position + Vector3.up * 1.95f;
        public override bool Available => gameObject.activeInHierarchy;

        public void Setup(NpcData npc)
        {
            data = npc;
            Id = npc.id;
            homeRotation = Quaternion.Euler(0f, npc.facing, 0f);
            transform.rotation = homeRotation;
            GameObject prefab = Game.Catalog.Prefab(npc.prefab);
            if (prefab == null) return;
            GameObject model = Instantiate(prefab, transform);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            visual = model.GetComponent<CharacterVisual>();
            if (visual != null)
            {
                visual.Prepare();
                visual.animationPlayer?.Play(string.IsNullOrEmpty(npc.idleClip) ? "Idle" : npc.idleClip, 0f);
            }
            CapsuleCollider body = gameObject.AddComponent<CapsuleCollider>();
            body.height = 1.6f;
            body.radius = 0.3f;
            body.center = new Vector3(0f, 0.8f, 0f);
        }

        public void SpeakAnimation(float seconds, string mood)
        {
            talkTimer = seconds;
            if (visual == null) return;
            if (visual.face != null)
            {
                visual.face.SetMood(mood, seconds + 1f);
                visual.face.Talk(seconds);
            }
            visual.animationPlayer?.Play("Talk", 0.25f, 1f, false);
        }

        public override void Interact()
        {
            Game.Quests.TalkTo(this);
        }

        private void Update()
        {
            if (visual == null || Game == null || Game.Player == null) return;
            float dt = Time.deltaTime;
            Vector3 to = Game.Player.transform.position - transform.position;
            float distance = to.magnitude;
            bool visible = distance < 90f;
            visual.SetVisibleIfChanged(visible);
            if (!visible) return;
            bool facing = distance < 4.5f && (Game.Mode == GameMode.Dialogue || distance < 3.2f);
            Quaternion target = facing ? Quaternion.LookRotation(MathUtil.FlatDirection(to, transform.forward)) : homeRotation;
            transform.rotation = MathUtil.Damp(transform.rotation, target, 4.5f, dt);
            if (talkTimer > 0f)
            {
                talkTimer -= dt;
                if (talkTimer <= 0f) visual.animationPlayer?.Play(string.IsNullOrEmpty(data.idleClip) ? "Idle" : data.idleClip, 0.35f);
            }
            visual.Wind = Game.Lighting.WindVector * 2.4f;
            visual.Tick(dt);
        }
    }

    /// <summary>Membangun NPC, peti, titik teleportasi, dan serpihan; lalu memilih interaksi terdekat.</summary>
    public sealed class InteractionSystem : MonoBehaviour
    {
        private const int ShardCount = 48;

        private readonly List<Interactable> items = new List<Interactable>();
        private readonly List<Chest> chests = new List<Chest>();
        private readonly List<Waypoint> waypoints = new List<Waypoint>();
        private readonly List<Npc> npcs = new List<Npc>();
        private readonly List<GameObject> shards = new List<GameObject>();

        public Interactable Current { get; private set; }
        public IReadOnlyList<Waypoint> Waypoints => waypoints;
        public IReadOnlyList<Chest> Chests => chests;
        public IReadOnlyList<Npc> Npcs => npcs;

        private static Game Game => Game.Instance;

        public void Build()
        {
            GameDatabase database = Game.Database;
            foreach (WaypointData data in database.Waypoints)
            {
                Waypoint waypoint = Create<Waypoint>("Titik " + data.name, data.x, data.z);
                waypoint.Setup(data);
                waypoints.Add(waypoint);
                items.Add(waypoint);
            }
            foreach (ChestData data in database.Chests)
            {
                Chest chest = Create<Chest>("Peti " + data.id, data.x, data.z);
                chest.Setup(data, string.Empty, data.x * 7f % 360f);
                chests.Add(chest);
                items.Add(chest);
            }
            foreach (CampData camp in database.Camps)
            {
                if (string.IsNullOrEmpty(camp.chest)) continue;
                Chest chest = Create<Chest>("Peti " + camp.id, camp.x + 1.2f, camp.z + 1.2f);
                chest.Setup(new ChestData { id = "camp_" + camp.id, tier = camp.chest }, camp.id, camp.x % 360f);
                chests.Add(chest);
                items.Add(chest);
            }
            foreach (NpcData data in database.Npcs)
            {
                Npc npc = Create<Npc>(data.name, data.x, data.z);
                npc.Setup(data);
                npcs.Add(npc);
                items.Add(npc);
            }
        }

        private T Create<T>(string label, float x, float z) where T : Component
        {
            GameObject item = new GameObject(label);
            item.transform.SetParent(transform, false);
            item.transform.position = Game.World.Ground(x, z, 14f);
            return item.AddComponent<T>();
        }

        /// <summary>Menyamakan keadaan dunia dengan berkas simpanan.</summary>
        public void RefreshState()
        {
            foreach (Chest chest in chests) chest.Refresh();
            foreach (GameObject shard in shards)
            {
                if (shard != null) Destroy(shard);
            }
            shards.Clear();
            System.Random random = new System.Random(4127);
            for (int i = 0; i < ShardCount; i++)
            {
                double angle = random.NextDouble() * System.Math.PI * 2.0;
                double radius = System.Math.Sqrt(random.NextDouble()) * 760.0;
                float x = (float)(System.Math.Cos(angle) * radius);
                float z = (float)(System.Math.Sin(angle) * radius);
                float height = (float)random.NextDouble();
                string id = "shard_" + i;
                if (Game.Save.Data.shards.Contains(id) || Game.World.Height(x, z) < 2f) continue;
                GameObject item = new GameObject("Serpihan Cahaya");
                item.transform.SetParent(transform, false);
                item.transform.position = new Vector3(x, Game.World.Height(x, z) + 1.1f + (height > 0.8f ? 5f : 0f), z);
                item.AddComponent<LightShard>().Setup(id);
                shards.Add(item);
            }
        }

        public Npc FindNpc(string id)
        {
            return npcs.Find(item => item.Id == id);
        }

        public Waypoint NearestUnlocked(Vector3 position)
        {
            Waypoint best = null;
            float bestDistance = float.MaxValue;
            foreach (Waypoint waypoint in waypoints)
            {
                if (!waypoint.Unlocked) continue;
                float distance = MathUtil.FlatDistance(waypoint.transform.position, position);
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = waypoint;
            }
            return best;
        }

        private void Update()
        {
            if (Game == null || Game.Player == null || Game.Mode != GameMode.Playing)
            {
                Current = null;
                return;
            }
            Vector3 position = Game.Player.transform.position;
            Current = null;
            float best = float.MaxValue;
            foreach (Interactable item in items)
            {
                if (item == null || !item.Available) continue;
                Vector3 to = item.transform.position - position;
                if (Mathf.Abs(to.y) > 3f) continue;
                float distance = MathUtil.Flat(to).magnitude;
                if (distance > item.Range || distance >= best) continue;
                best = distance;
                Current = item;
            }
            if (Current == null || Game.Player.FinisherTarget != null || !Game.Controls.InteractPressed) return;
            if (Game.Enemies.InCombat && !(Current is Waypoint)) return;
            Current.Interact();
        }
    }
}

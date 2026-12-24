using System.Collections.Generic;
using UnityEngine;

namespace Lumenfall
{
    /// <summary>Tokoh cerita yang hadir sementara di dunia selama ia dibutuhkan sebuah percakapan.</summary>
    public sealed class SceneActor : MonoBehaviour
    {
        private const float FadeSpeed = 1.3f;

        private CharacterVisual visual;
        private Color color;
        private string idleClip;
        private string talkClip;
        private float talkTimer;
        private float leaveTimer = -1f;

        public string Id { get; private set; }

        /// <summary>Perbandingan tinggi terhadap karakter biasa, dipakai untuk membingkai kamera.</summary>
        public float Size { get; private set; } = 1f;

        public bool Leaving => leaveTimer >= 0f;

        private static Game Game => Game.Instance;

        public void Setup(string id, CharacterData data)
        {
            idleClip = "Idle";
            talkClip = "Talk";
            Build(id, data.prefab, ElementPalette.Of(data.Element));
        }

        public void Setup(string id, EnemyData data)
        {
            idleClip = data.boss ? "BossIdle" : "EnemyIdle";
            Size = data.height / 1.62f;
            Build(id, data.prefab, ElementPalette.Of(data.Element));
            if (visual == null) return;
            if (visual.model != null) visual.model.localScale = Vector3.one * (data.scale > 0f ? data.scale : 1f);
            if (!string.IsNullOrEmpty(data.weapon)) visual.EquipWeapon(data.weapon, WeaponKind.Sword);
        }

        private void Build(string id, string prefabName, Color tint)
        {
            Id = id;
            color = tint;
            GameObject prefab = Game.Catalog.Prefab(prefabName);
            if (prefab == null) return;
            GameObject model = Instantiate(prefab, transform);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            visual = model.GetComponent<CharacterVisual>();
            if (visual == null) return;
            visual.Prepare();
            visual.animationPlayer?.Play(idleClip, 0f);
            visual.SetDissolveInstant(1f);
            visual.SetDissolve(0f, FadeSpeed, color);
            Game.Vfx.Motes(transform.position + Vector3.up * Size, color, 26, 0.7f, 1.8f, 0.2f);
        }

        public void Speak(float seconds, string mood)
        {
            if (visual == null) return;
            talkTimer = seconds;
            if (visual.face != null)
            {
                visual.face.SetMood(mood, seconds + 1f);
                visual.face.Talk(seconds);
            }
            if (talkClip != null) visual.animationPlayer?.Play(talkClip, 0.25f, 1f, false);
        }

        /// <summary>Memudar menjadi butiran cahaya lalu menghilang.</summary>
        public void Leave()
        {
            if (Leaving) return;
            leaveTimer = 1f / FadeSpeed + 0.2f;
            if (visual != null) visual.SetDissolve(1f, FadeSpeed, color);
            Game.Vfx.Motes(transform.position + Vector3.up * Size, color, 34, 0.7f, 2.2f, 0.2f);
        }

        private void Update()
        {
            if (Game == null || Game.Player == null || Game.Mode == GameMode.Title)
            {
                Destroy(gameObject);
                return;
            }
            float dt = Time.deltaTime;
            Vector3 toPlayer = Game.Player.transform.position - transform.position;
            if (toPlayer.sqrMagnitude > 3600f) Leave();
            if (Leaving)
            {
                leaveTimer -= dt;
                if (leaveTimer < 0f)
                {
                    Destroy(gameObject);
                    return;
                }
            }
            transform.rotation = MathUtil.Damp(transform.rotation, Quaternion.LookRotation(MathUtil.FlatDirection(toPlayer, transform.forward)), 5f, dt);
            if (talkTimer > 0f)
            {
                talkTimer -= dt;
                if (talkTimer <= 0f) visual.animationPlayer?.Play(idleClip, 0.35f);
            }
            if (visual == null) return;
            visual.Wind = Game.Lighting.WindVector * 2.4f;
            visual.Tick(dt);
        }
    }

    /// <summary>
    /// Mengumpulkan pemeran percakapan. Tokoh yang berbicara tetapi tidak berdiri di dunia dimunculkan
    /// di dekat pemain, lalu pergi saat perannya selesai.
    /// </summary>
    public sealed class SceneCast
    {
        private static readonly float[] Angles = { 30f, -36f, 68f, -74f, 108f, -114f, 158f };

        private readonly List<SceneActor> actors = new List<SceneActor>();

        private static Game Game => Game.Instance;

        public SceneActor Find(string id)
        {
            return actors.Find(item => item != null && !item.Leaving && item.Id == id);
        }

        /// <summary>Menyiapkan semua pembicara sebelum baris pertama ditampilkan.</summary>
        public void Gather(DialogueData dialogue, Npc npc)
        {
            actors.RemoveAll(item => item == null || item.Leaving);
            BringLead(dialogue);
            foreach (DialogueLineData line in dialogue.lines)
            {
                string id = line.speaker;
                if (Find(id) != null || Game.Interactions.FindNpc(id) != null || IsActive(id)) continue;
                CharacterData character = Game.Database.Character(id);
                EnemyData enemy = character == null ? Game.Database.Enemy(id) : null;
                if (character == null && enemy == null) continue;
                Vector3 point = enemy != null ? EnemyPlace(id) : FreePlace(npc);
                GameObject item = new GameObject("Tokoh " + id);
                item.transform.SetPositionAndRotation(point, Quaternion.LookRotation(MathUtil.FlatDirection(Game.Player.transform.position - point, Vector3.forward)));
                SceneActor actor = item.AddComponent<SceneActor>();
                if (character != null) actor.Setup(id, character);
                else actor.Setup(id, enemy);
                actors.Add(actor);
            }
        }

        /// <summary>Melepas tokoh yang sudah tidak punya baris lagi, kecuali yang masih muncul di langkah misi berikutnya.</summary>
        public void Release(DialogueData dialogue, int index)
        {
            foreach (SceneActor actor in actors)
            {
                if (actor == null || actor.Leaving) continue;
                bool foe = Game.Database.Character(actor.Id) == null;
                bool finished = index >= dialogue.lines.Length;
                if (!finished && (!foe || SpeaksAfter(dialogue, index, actor.Id))) continue;
                if (finished && !foe && Game.Quests.ReturnsLater(actor.Id)) continue;
                actor.Leave();
            }
        }

        private static bool SpeaksAfter(DialogueData dialogue, int index, string id)
        {
            for (int i = index; i < dialogue.lines.Length; i++)
            {
                if (dialogue.lines[i].speaker == id) return true;
            }
            return false;
        }

        private static bool IsActive(string id)
        {
            return Game.Party.Active != null && Game.Party.Active.Data.id == id;
        }

        /// <summary>Lyra maju ke depan bila ia ikut berbicara dan ada di dalam tim.</summary>
        private static void BringLead(DialogueData dialogue)
        {
            const string Lead = "lyra";
            if (IsActive(Lead) || !SpeaksAfter(dialogue, 0, Lead)) return;
            for (int i = 0; i < Game.Party.Members.Count; i++)
            {
                if (Game.Party.Members[i].Data.id == Lead && Game.Party.Members[i].Alive) Game.Party.Switch(i, true);
            }
        }

        /// <summary>Musuh berdiri di tempat ia akan bertarung, atau beberapa langkah di depan pemain.</summary>
        private static Vector3 EnemyPlace(string id)
        {
            QuestStepData battle = Game.Quests.Next;
            if (battle != null && battle.type == "boss" && battle.target == id) return Game.World.Ground(battle.x, battle.z, 12f);
            Vector3 ahead = Game.Player.transform.position + Game.Player.transform.forward * 4.4f;
            return Game.World.Ground(ahead.x, ahead.z, 6f);
        }

        /// <summary>Tempat lapang di sekitar pemain yang tidak ditempati tokoh lain.</summary>
        private Vector3 FreePlace(Npc npc)
        {
            Transform player = Game.Player.transform;
            foreach (float angle in Angles)
            {
                Vector3 point = player.position + Quaternion.Euler(0f, angle, 0f) * player.forward * 2.1f;
                point = Game.World.Ground(point.x, point.z, 5f);
                if (Mathf.Abs(point.y - player.position.y) > 1f || point.y < WorldService.SeaLevel) continue;
                if (npc != null && MathUtil.FlatDistance(npc.transform.position, point) < 1.1f) continue;
                if (actors.Exists(item => item != null && MathUtil.FlatDistance(item.transform.position, point) < 1.1f)) continue;
                if (Physics.CheckCapsule(point + Vector3.up * 0.55f, point + Vector3.up * 1.4f, 0.3f, WorldMask.Solid, QueryTriggerInteraction.Ignore)) continue;
                return point;
            }
            Vector3 fallback = player.position + player.forward * 2.1f;
            return Game.World.Ground(fallback.x, fallback.z, 5f);
        }
    }
}

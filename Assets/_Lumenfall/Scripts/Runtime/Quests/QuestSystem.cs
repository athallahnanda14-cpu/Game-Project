using System;
using UnityEngine;

namespace Lumenfall
{
    /// <summary>
    /// Alur cerita utama. Setiap misi terdiri dari langkah berurutan yang didefinisikan
    /// di Data/story.json, sehingga cerita bisa diperpanjang tanpa mengubah kode.
    /// </summary>
    public sealed class QuestSystem : MonoBehaviour
    {
        private const float SpawnRange = 34f;

        private bool stepReady;
        private bool groupSpawned;
        private float delay;

        public QuestData Current { get; private set; }
        public QuestStepData Step => Current != null && Save.questStep < Current.steps.Length ? Current.steps[Save.questStep] : null;
        public int Progress => Save.questProgress;
        public QuestStepData Next => Current != null && Save.questStep + 1 < Current.steps.Length ? Current.steps[Save.questStep + 1] : null;
        public bool StoryFinished => Current == null && Save.finishedQuests.Count >= Game.Database.Quests.Length;

        private static Game Game => Game.Instance;
        private static SaveData Save => Game.Save.Data;

        public void Initialize()
        {
            GameEvents.Performed += OnPerformed;
            GameEvents.WaypointUnlocked += OnWaypoint;
            GameEvents.ChestOpened += OnChest;
        }

        private void OnDestroy()
        {
            GameEvents.Performed -= OnPerformed;
            GameEvents.WaypointUnlocked -= OnWaypoint;
            GameEvents.ChestOpened -= OnChest;
        }

        /// <summary>Melanjutkan misi dari berkas simpanan atau memulai misi pertama.</summary>
        public void Resume()
        {
            Current = null;
            QuestData[] quests = Game.Database.Quests;
            if (!string.IsNullOrEmpty(Save.activeQuest)) Current = Array.Find(quests, item => item.id == Save.activeQuest);
            if (Current == null) Current = Array.Find(quests, item => !Save.finishedQuests.Contains(item.id));
            if (Current != null && Save.activeQuest != Current.id)
            {
                Save.activeQuest = Current.id;
                Save.questStep = 0;
                Save.questProgress = 0;
            }
            BeginStep();
        }

        public Vector3? MarkerPosition
        {
            get
            {
                QuestStepData step = Step;
                if (step == null) return null;
                if (step.type == "talk")
                {
                    Npc npc = Game.Interactions.FindNpc(step.target);
                    if (npc != null) return npc.Anchor;
                }
                if (step.type == "waypoint")
                {
                    foreach (Waypoint waypoint in Game.Interactions.Waypoints)
                    {
                        if (waypoint.Id == step.target) return waypoint.Anchor;
                    }
                }
                if (Mathf.Approximately(step.x, 0f) && Mathf.Approximately(step.z, 0f)) return null;
                return new Vector3(step.x, Game.World.Height(step.x, step.z) + 1.8f, step.z);
            }
        }

        private void BeginStep()
        {
            stepReady = false;
            groupSpawned = false;
            delay = 0.35f;
            GameEvents.RaiseQuestChanged();
        }

        private void Update()
        {
            if (Game == null || Game.Player == null || Game.Mode != GameMode.Playing) return;
            QuestStepData step = Step;
            if (step == null) return;
            if (!stepReady)
            {
                delay -= Time.deltaTime;
                if (delay > 0f) return;
                stepReady = true;
                if (step.type == "reward")
                {
                    GrantReward(step.reward);
                    CompleteStep();
                    return;
                }
                if (step.type == "waypoint" && Save.waypoints.Contains(step.target))
                {
                    CompleteStep();
                    return;
                }
            }

            switch (step.type)
            {
                case "dialogue":
                    if (Game.Enemies.InCombat || !Game.Player.Grounded) return;
                    PlayDialogue(step.dialogue, CompleteStep);
                    break;
                case "goto":
                    if (WithinStep(step)) CompleteStep();
                    break;
                case "defeat":
                case "boss":
                    UpdateBattle(step);
                    break;
            }
        }

        private static bool WithinStep(QuestStepData step)
        {
            Vector3 position = Game.Player.transform.position;
            float dx = position.x - step.x;
            float dz = position.z - step.z;
            float radius = step.radius > 0f ? step.radius : 10f;
            return dx * dx + dz * dz <= radius * radius;
        }

        private void UpdateBattle(QuestStepData step)
        {
            string group = "quest_" + Current.id + "_" + Save.questStep;
            if (!groupSpawned)
            {
                Vector3 position = Game.Player.transform.position;
                float dx = position.x - step.x;
                float dz = position.z - step.z;
                float range = step.radius > 0f ? step.radius : SpawnRange;
                if (dx * dx + dz * dz > range * range) return;
                groupSpawned = true;
                int level = Mathf.Max(step.count, Save.adventureLevel);
                Game.Enemies.SpawnGroup(group, step.target.Split(','), new Vector3(step.x, 0f, step.z), level, step.type == "defeat");
                return;
            }
            if (!Game.Enemies.GroupDefeated(group)) return;
            Game.Enemies.ForgetGroup(group);
            CompleteStep();
        }

        private void OnPerformed(string action)
        {
            QuestStepData step = Step;
            if (step == null || step.type != "perform" || step.target != action) return;
            Save.questProgress++;
            GameEvents.RaiseQuestChanged();
            if (Save.questProgress >= Mathf.Max(1, step.count)) CompleteStep();
        }

        private void OnWaypoint(string id)
        {
            QuestStepData step = Step;
            if (step != null && step.type == "waypoint" && step.target == id) CompleteStep();
        }

        private void OnChest(string id)
        {
            OnPerformed("chest");
        }

        /// <summary>Benar bila tokoh ini masih berbicara lagi di langkah berikutnya dari misi yang sama.</summary>
        public bool ReturnsLater(string speaker)
        {
            if (Current == null) return false;
            for (int i = Save.questStep + 1; i < Current.steps.Length; i++)
            {
                DialogueData dialogue = Game.Database.Dialogue(Current.steps[i].dialogue);
                if (dialogue != null && Array.Exists(dialogue.lines, line => line.speaker == speaker)) return true;
            }
            return false;
        }

        /// <summary>Dipanggil saat pemain berbicara dengan NPC.</summary>
        public void TalkTo(Npc npc)
        {
            QuestStepData step = Step;
            if (step != null && step.type == "talk" && step.target == npc.Id)
            {
                PlayDialogue(step.dialogue, CompleteStep, npc);
                return;
            }
            Action after = null;
            if (npc.Data.service == "shop") after = () => Game.Ui.OpenShop();
            else if (npc.Data.service == "forge") after = () => Game.Ui.OpenCharacters("weapon");
            PlayDialogue(npc.Data.dialogue, after, npc);
        }

        private void PlayDialogue(string id, Action finished, Npc npc = null)
        {
            DialogueData dialogue = Game.Database.Dialogue(id);
            if (dialogue == null || dialogue.lines == null || dialogue.lines.Length == 0)
            {
                finished?.Invoke();
                return;
            }
            Game.Ui.PlayDialogue(dialogue, npc, () =>
            {
                GameEvents.RaiseDialogueFinished(id);
                finished?.Invoke();
            });
        }

        private void CompleteStep()
        {
            if (Current == null) return;
            Save.questStep++;
            Save.questProgress = 0;
            Game.Audio.PlayInterface("quest_step", 0.7f);
            if (Save.questStep >= Current.steps.Length) FinishQuest();
            else BeginStep();
        }

        private void FinishQuest()
        {
            QuestData finished = Current;
            Save.finishedQuests.Add(finished.id);
            Save.lumen += finished.lumen;
            Save.gold += finished.gold;
            if (finished.lumen > 0) GameEvents.RaiseItemGained("lumen", finished.lumen);
            if (finished.gold > 0) GameEvents.RaiseItemGained("gold", finished.gold);
            EnemyDirector.GrantAdventure(140);
            Game.Party.GainExperience(700);
            if (!string.IsNullOrEmpty(finished.unlockCharacter)) GrantReward("character:" + finished.unlockCharacter);
            GameEvents.ShowBanner("Misi Selesai", finished.name);
            Game.Audio.PlayInterface("quest_complete");
            Save.activeQuest = string.Empty;
            Save.questStep = 0;
            Save.questProgress = 0;
            GameEvents.RaiseInventoryChanged();
            Resume();
            Game.SaveNow();
        }

        /// <summary>Hadiah berformat "jenis:nilai", misalnya "character:sylvie" atau "limited:5".</summary>
        private static void GrantReward(string reward)
        {
            if (string.IsNullOrEmpty(reward)) return;
            foreach (string part in reward.Split(','))
            {
                string[] pair = part.Split(':');
                string kind = pair[0].Trim();
                string value = pair.Length > 1 ? pair[1].Trim() : "1";
                int amount = int.TryParse(value, out int parsed) ? parsed : 1;
                switch (kind)
                {
                    case "character":
                        bool isNew = !Game.Inventory.Owns(value);
                        Game.Inventory.GrantCharacter(value);
                        Game.Party.Rebuild();
                        CharacterData data = Game.Database.Character(value);
                        if (isNew && data != null) GameEvents.ShowBanner(data.name, "Bergabung ke dalam tim");
                        break;
                    case "weapon":
                        Game.Inventory.GrantWeapon(value);
                        break;
                    case "lumen":
                        Save.lumen += amount;
                        GameEvents.RaiseItemGained("lumen", amount);
                        break;
                    case "limited":
                        Save.limitedTickets += amount;
                        GameEvents.RaiseItemGained("ticket", amount);
                        break;
                    case "standard":
                        Save.standardTickets += amount;
                        GameEvents.RaiseItemGained("ticket", amount);
                        break;
                    case "journal":
                        Save.journals += amount;
                        GameEvents.RaiseItemGained("journal", amount);
                        break;
                }
            }
            GameEvents.RaiseInventoryChanged();
        }
    }
}

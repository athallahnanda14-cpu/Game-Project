using System;
using UnityEngine;

namespace Lumenfall
{
    public struct DamageText
    {
        public Vector3 Position;
        public float Amount;
        public Element Element;
        public bool Critical;
        public bool OnPlayer;
        public string Label;
    }

    /// <summary>Saluran pesan antar sistem supaya UI, misi, dan pertarungan tidak saling terikat.</summary>
    public static class GameEvents
    {
        public static event Action<DamageText> DamageShown;
        public static event Action<Enemy> EnemyDefeated;
        public static event Action<string> CampCleared;
        public static event Action<string> ChestOpened;
        public static event Action<string> WaypointUnlocked;
        public static event Action<string> DialogueFinished;
        public static event Action<string> Performed;
        public static event Action<string> Toast;
        public static event Action<string, int> ItemGained;
        public static event Action InventoryChanged;
        public static event Action PartyChanged;
        public static event Action QuestChanged;
        public static event Action<string, string> RegionEntered;
        public static event Action<string, string> Banner;

        public static void ShowDamage(DamageText value) => DamageShown?.Invoke(value);
        public static void RaiseEnemyDefeated(Enemy enemy) => EnemyDefeated?.Invoke(enemy);
        public static void RaiseCampCleared(string id) => CampCleared?.Invoke(id);
        public static void RaiseChestOpened(string id) => ChestOpened?.Invoke(id);
        public static void RaiseWaypointUnlocked(string id) => WaypointUnlocked?.Invoke(id);
        public static void RaiseDialogueFinished(string id) => DialogueFinished?.Invoke(id);
        public static void RaisePerformed(string action) => Performed?.Invoke(action);
        public static void ShowToast(string message) => Toast?.Invoke(message);
        public static void RaiseItemGained(string item, int amount) => ItemGained?.Invoke(item, amount);
        public static void RaiseInventoryChanged() => InventoryChanged?.Invoke();
        public static void RaisePartyChanged() => PartyChanged?.Invoke();
        public static void RaiseQuestChanged() => QuestChanged?.Invoke();
        public static void RaiseRegionEntered(string title, string subtitle) => RegionEntered?.Invoke(title, subtitle);
        public static void ShowBanner(string title, string subtitle) => Banner?.Invoke(title, subtitle);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            DamageShown = null;
            EnemyDefeated = null;
            CampCleared = null;
            ChestOpened = null;
            WaypointUnlocked = null;
            DialogueFinished = null;
            Performed = null;
            Toast = null;
            ItemGained = null;
            InventoryChanged = null;
            PartyChanged = null;
            QuestChanged = null;
            RegionEntered = null;
            Banner = null;
        }
    }
}

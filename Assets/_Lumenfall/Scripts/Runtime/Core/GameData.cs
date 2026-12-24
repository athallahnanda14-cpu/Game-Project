using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lumenfall
{
    [Serializable]
    public sealed class ConstellationData
    {
        public string name;
        public string description;
    }

    [Serializable]
    public sealed class CharacterData
    {
        public string id;
        public string name;
        public string shortName;
        public string title;
        public string element;
        public string weapon;
        public int rarity;
        public string prefab;
        public string defaultWeapon;
        public string color;
        public float baseHp;
        public float baseAttack;
        public float baseDefense;
        public float energyCost;
        public string skillName;
        public string skillDescription;
        public float skillCooldown;
        public string ultimateName;
        public string ultimateDescription;
        public float ultimateCooldown;
        public string passiveName;
        public string passiveDescription;
        public string story;
        public string greeting;
        public ConstellationData[] constellations;

        public Element Element => DataParse.Enum(element, Element.None);
        public WeaponKind Weapon => DataParse.Enum(weapon, WeaponKind.Sword);
        public Color Color => DataParse.Color(color);
    }

    [Serializable]
    public sealed class WeaponData
    {
        public string id;
        public string name;
        public string kind;
        public int rarity;
        public string model;
        public float attack;
        public string bonusStat;
        public float bonusValue;
        public string passiveName;
        public string passiveDescription;
        public string lore;
        public bool gacha;

        public WeaponKind Kind => DataParse.Enum(kind, WeaponKind.Sword);
    }

    [Serializable]
    public sealed class EnemyData
    {
        public string id;
        public string name;
        public string prefab;
        public string weapon;
        public string behaviour;
        public string element;
        public float hp;
        public float attack;
        public float defense;
        public float poise;
        public float breakGauge;
        public float walkSpeed;
        public float runSpeed;
        public float radius;
        public float height;
        public float scale;
        public int experience;
        public int gold;
        public bool heavy;
        public bool boss;

        public Element Element => DataParse.Enum(element, Element.None);
    }

    [Serializable]
    public sealed class BannerData
    {
        public string id;
        public string name;
        public string subtitle;
        public string description;
        public string type;
        public string ticket;
        public string color;
        public string[] featuredFive;
        public string[] featuredFour;
        public string[] standardFive;
        public string[] standardFour;
        public string[] standardThree;
        public float baseRateFive;
        public float baseRateFour;
        public int softPity;
        public int hardPity;
        public int pityFour;
        public float featuredShare;

        public bool IsWeaponBanner => type == "weapon";
        public bool IsStandard => type == "standard";
        public Color Color => DataParse.Color(color);
    }

    [Serializable]
    public sealed class QuestStepData
    {
        public string type;
        public string target;
        public string text;
        public string dialogue;
        public string reward;
        public int count;
        public float x;
        public float z;
        public float radius;
    }

    [Serializable]
    public sealed class QuestData
    {
        public string id;
        public string chapter;
        public string name;
        public string summary;
        public int lumen;
        public int gold;
        public string unlockCharacter;
        public QuestStepData[] steps;
    }

    [Serializable]
    public sealed class DialogueLineData
    {
        public string speaker;
        public string text;
        public string mood;
    }

    [Serializable]
    public sealed class DialogueData
    {
        public string id;
        public DialogueLineData[] lines;
    }

    [Serializable]
    public sealed class NpcData
    {
        public string id;
        public string name;
        public string role;
        public string prefab;
        public float x;
        public float z;
        public float facing;
        public string idleClip;
        public string dialogue;
        public string service;
    }

    [Serializable]
    public sealed class WaypointData
    {
        public string id;
        public string name;
        public float x;
        public float z;
    }

    [Serializable]
    public sealed class CampData
    {
        public string id;
        public string name;
        public float x;
        public float z;
        public int level;
        public string[] enemies;
        public string chest;
    }

    [Serializable]
    public sealed class ChestData
    {
        public string id;
        public string tier;
        public float x;
        public float z;
    }

    [Serializable]
    public sealed class RegionData
    {
        public string id;
        public string name;
        public string subtitle;
        public string music;
        public float x;
        public float z;
        public float radius;
    }

    [Serializable]
    internal sealed class CharacterFile
    {
        public CharacterData[] characters;
    }

    [Serializable]
    internal sealed class WeaponFile
    {
        public WeaponData[] weapons;
    }

    [Serializable]
    internal sealed class EnemyFile
    {
        public EnemyData[] enemies;
    }

    [Serializable]
    internal sealed class BannerFile
    {
        public BannerData[] banners;
    }

    [Serializable]
    internal sealed class StoryFile
    {
        public QuestData[] quests;
        public DialogueData[] dialogues;
    }

    [Serializable]
    internal sealed class WorldFile
    {
        public NpcData[] npcs;
        public WaypointData[] waypoints;
        public CampData[] camps;
        public ChestData[] chests;
        public RegionData[] regions;
    }

    public static class DataParse
    {
        public static T Enum<T>(string value, T fallback) where T : struct
        {
            return !string.IsNullOrEmpty(value) && System.Enum.TryParse(value, true, out T parsed) ? parsed : fallback;
        }

        public static Color Color(string html)
        {
            return !string.IsNullOrEmpty(html) && ColorUtility.TryParseHtmlString(html, out Color color) ? color : UnityEngine.Color.white;
        }
    }

    /// <summary>Basis data permainan yang dibaca dari berkas JSON di folder Data.</summary>
    public sealed class GameDatabase
    {
        public CharacterData[] Characters { get; private set; }
        public WeaponData[] Weapons { get; private set; }
        public EnemyData[] Enemies { get; private set; }
        public BannerData[] Banners { get; private set; }
        public QuestData[] Quests { get; private set; }
        public NpcData[] Npcs { get; private set; }
        public WaypointData[] Waypoints { get; private set; }
        public CampData[] Camps { get; private set; }
        public ChestData[] Chests { get; private set; }
        public RegionData[] Regions { get; private set; }

        private readonly Dictionary<string, CharacterData> characterById = new Dictionary<string, CharacterData>();
        private readonly Dictionary<string, WeaponData> weaponById = new Dictionary<string, WeaponData>();
        private readonly Dictionary<string, EnemyData> enemyById = new Dictionary<string, EnemyData>();
        private readonly Dictionary<string, DialogueData> dialogueById = new Dictionary<string, DialogueData>();
        private readonly Dictionary<string, NpcData> npcById = new Dictionary<string, NpcData>();

        public GameDatabase(string characters, string weapons, string enemies, string banners, string story, string world)
        {
            Characters = JsonUtility.FromJson<CharacterFile>(characters).characters;
            Weapons = JsonUtility.FromJson<WeaponFile>(weapons).weapons;
            Enemies = JsonUtility.FromJson<EnemyFile>(enemies).enemies;
            Banners = JsonUtility.FromJson<BannerFile>(banners).banners;
            StoryFile storyFile = JsonUtility.FromJson<StoryFile>(story);
            Quests = storyFile.quests;
            WorldFile worldFile = JsonUtility.FromJson<WorldFile>(world);
            Npcs = worldFile.npcs;
            Waypoints = worldFile.waypoints;
            Camps = worldFile.camps;
            Chests = worldFile.chests;
            Regions = worldFile.regions;

            foreach (CharacterData item in Characters) characterById[item.id] = item;
            foreach (WeaponData item in Weapons) weaponById[item.id] = item;
            foreach (EnemyData item in Enemies) enemyById[item.id] = item;
            foreach (DialogueData item in storyFile.dialogues) dialogueById[item.id] = item;
            foreach (NpcData item in Npcs) npcById[item.id] = item;
        }

        public CharacterData Character(string id)
        {
            return id != null && characterById.TryGetValue(id, out CharacterData value) ? value : null;
        }

        public WeaponData Weapon(string id)
        {
            return id != null && weaponById.TryGetValue(id, out WeaponData value) ? value : null;
        }

        public EnemyData Enemy(string id)
        {
            return id != null && enemyById.TryGetValue(id, out EnemyData value) ? value : null;
        }

        public DialogueData Dialogue(string id)
        {
            return id != null && dialogueById.TryGetValue(id, out DialogueData value) ? value : null;
        }

        public NpcData Npc(string id)
        {
            return id != null && npcById.TryGetValue(id, out NpcData value) ? value : null;
        }

        /// <summary>Nama yang tampil untuk karakter maupun senjata.</summary>
        public string DisplayName(string id)
        {
            CharacterData character = Character(id);
            if (character != null) return character.name;
            WeaponData weapon = Weapon(id);
            return weapon != null ? weapon.name : id;
        }

        public int Rarity(string id)
        {
            CharacterData character = Character(id);
            if (character != null) return character.rarity;
            WeaponData weapon = Weapon(id);
            return weapon != null ? weapon.rarity : 3;
        }
    }
}

using System;
using System.Collections.Generic;

namespace Lumenfall
{
    [Serializable]
    public sealed class CharacterSave
    {
        public string id;
        public int level = 1;
        public int experience;
        public int constellation;
        public int weapon = -1;
        public float healthRatio = 1f;
        public float energy;
    }

    [Serializable]
    public sealed class WeaponSave
    {
        public int uid;
        public string id;
        public int level = 1;
        public int refinement = 1;
    }

    [Serializable]
    public sealed class PitySave
    {
        public string group;
        public int sinceFive;
        public int sinceFour;
        public bool guaranteedFive;
        public bool guaranteedFour;
        public int total;
    }

    [Serializable]
    public sealed class WishRecord
    {
        public string item;
        public string banner;
        public string time;
        public int rarity;
        public int pity;
    }

    [Serializable]
    public sealed class SaveData
    {
        public int version = 1;
        public int lumen = 1600;
        public int gold = 5000;
        public int stardust;
        public int starglitter;
        public int limitedTickets = 10;
        public int standardTickets = 10;
        public int journals = 6;
        public int ores = 6;
        public int adventureLevel = 1;
        public int adventureExperience;
        public int nextWeaponUid = 1;
        public int activeSlot;
        public List<string> party = new List<string>();
        public List<CharacterSave> characters = new List<CharacterSave>();
        public List<WeaponSave> weapons = new List<WeaponSave>();
        public List<string> openedChests = new List<string>();
        public List<string> waypoints = new List<string>();
        public List<string> shards = new List<string>();
        public List<string> finishedQuests = new List<string>();
        public string activeQuest = string.Empty;
        public int questStep;
        public int questProgress;
        public List<PitySave> pity = new List<PitySave>();
        public List<WishRecord> history = new List<WishRecord>();
        public float positionX;
        public float positionY;
        public float positionZ;
        public float yaw;
        public bool hasPosition;
        public float timeOfDay = 8.5f;
        public float playSeconds;
        public bool introSeen;

        public CharacterSave Character(string id)
        {
            return characters.Find(item => item.id == id);
        }

        public WeaponSave Weapon(int uid)
        {
            return weapons.Find(item => item.uid == uid);
        }
    }
}

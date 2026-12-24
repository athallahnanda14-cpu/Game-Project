using System;
using System.Collections.Generic;

namespace Lumenfall
{
    /// <summary>Aturan kepemilikan karakter, senjata, dan bahan. Tidak bergantung pada scene.</summary>
    public sealed class Inventory
    {
        public const int MaxCharacterLevel = 60;
        public const int MaxWeaponLevel = 60;
        public const int MaxConstellation = 6;
        public const int MaxRefinement = 5;
        public const int JournalExperience = 1000;

        private readonly GameDatabase database;
        private readonly Func<SaveData> source;

        public Inventory(GameDatabase database, Func<SaveData> source)
        {
            this.database = database;
            this.source = source;
        }

        private SaveData Save => source();

        public bool Owns(string characterId)
        {
            return Save.Character(characterId) != null;
        }

        /// <summary>Menambah karakter. Duplikat menaikkan konstelasi atau menjadi mata uang.</summary>
        public string GrantCharacter(string id)
        {
            CharacterData data = database.Character(id);
            if (data == null) return string.Empty;
            CharacterSave owned = Save.Character(id);
            if (owned == null)
            {
                WeaponSave weapon = GrantWeapon(data.defaultWeapon);
                Save.characters.Add(new CharacterSave { id = id, level = StartingLevel(), weapon = weapon != null ? weapon.uid : -1 });
                if (Save.party.Count < 4) Save.party.Add(id);
                return "Karakter baru";
            }
            if (owned.constellation < MaxConstellation)
            {
                owned.constellation++;
                Save.starglitter += data.rarity >= 5 ? 10 : 2;
                return "Konstelasi " + owned.constellation;
            }
            int glitter = data.rarity >= 5 ? 25 : 5;
            Save.starglitter += glitter;
            return "Kilau Bintang +" + glitter;
        }

        private int StartingLevel()
        {
            return Math.Max(1, Math.Min(MaxCharacterLevel, Save.adventureLevel));
        }

        public WeaponSave GrantWeapon(string id)
        {
            WeaponData data = database.Weapon(id);
            if (data == null) return null;
            WeaponSave weapon = new WeaponSave { uid = Save.nextWeaponUid++, id = id };
            Save.weapons.Add(weapon);
            return weapon;
        }

        public static int ExperienceForLevel(int level)
        {
            return 320 + level * 160 + level * level * 14;
        }

        public static int GoldForWeaponLevel(int level)
        {
            return 120 + level * 45;
        }

        /// <summary>Memakai satu Jurnal Pengembara untuk menambah pengalaman karakter.</summary>
        public bool UseJournal(CharacterSave character)
        {
            const int Cost = 200;
            if (character.level >= MaxCharacterLevel || Save.journals <= 0 || Save.gold < Cost) return false;
            Save.journals--;
            Save.gold -= Cost;
            AddExperience(character, JournalExperience);
            return true;
        }

        public static int AddExperience(CharacterSave character, int amount)
        {
            int gained = 0;
            character.experience += amount;
            while (character.level < MaxCharacterLevel && character.experience >= ExperienceForLevel(character.level))
            {
                character.experience -= ExperienceForLevel(character.level);
                character.level++;
                gained++;
            }
            if (character.level >= MaxCharacterLevel) character.experience = 0;
            return gained;
        }

        public bool UpgradeWeapon(WeaponSave weapon)
        {
            if (weapon == null || weapon.level >= MaxWeaponLevel) return false;
            int gold = GoldForWeaponLevel(weapon.level);
            if (Save.ores <= 0 || Save.gold < gold) return false;
            Save.ores--;
            Save.gold -= gold;
            weapon.level++;
            return true;
        }

        /// <summary>Menyatukan duplikat senjata untuk menaikkan tingkat tempaan.</summary>
        public bool RefineWeapon(WeaponSave weapon)
        {
            if (weapon == null || weapon.refinement >= MaxRefinement) return false;
            WeaponSave duplicate = Save.weapons.Find(item => item.id == weapon.id && item.uid != weapon.uid && !IsEquipped(item.uid));
            if (duplicate == null) return false;
            Save.weapons.Remove(duplicate);
            weapon.refinement = Math.Min(MaxRefinement, weapon.refinement + duplicate.refinement);
            return true;
        }

        public bool IsEquipped(int uid)
        {
            return Save.characters.Exists(item => item.weapon == uid);
        }

        public CharacterSave Wielder(int uid)
        {
            return Save.characters.Find(item => item.weapon == uid);
        }

        public void Equip(CharacterSave character, WeaponSave weapon)
        {
            CharacterSave previous = Wielder(weapon.uid);
            int old = character.weapon;
            character.weapon = weapon.uid;
            if (previous != null && previous != character) previous.weapon = old;
        }

        public List<WeaponSave> WeaponsFor(WeaponKind kind)
        {
            List<WeaponSave> result = Save.weapons.FindAll(item =>
            {
                WeaponData data = database.Weapon(item.id);
                return data != null && data.Kind == kind;
            });
            result.Sort((a, b) =>
            {
                int rarity = database.Weapon(b.id).rarity.CompareTo(database.Weapon(a.id).rarity);
                return rarity != 0 ? rarity : b.level.CompareTo(a.level);
            });
            return result;
        }

        public int AddAdventureExperience(int amount)
        {
            int gained = 0;
            Save.adventureExperience += amount;
            while (Save.adventureLevel < 60 && Save.adventureExperience >= AdventureRequirement(Save.adventureLevel))
            {
                Save.adventureExperience -= AdventureRequirement(Save.adventureLevel);
                Save.adventureLevel++;
                Save.lumen += 60;
                gained++;
            }
            return gained;
        }

        public static int AdventureRequirement(int level)
        {
            return 180 + level * 70;
        }
    }
}

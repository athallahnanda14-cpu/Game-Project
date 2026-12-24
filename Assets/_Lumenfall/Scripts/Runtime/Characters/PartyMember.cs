using UnityEngine;

namespace Lumenfall
{
    public struct CharacterStats
    {
        public float MaxHealth;
        public float Attack;
        public float Defense;
        public float CritRate;
        public float CritDamage;
        public float ElementBonus;
        public float EnergyRecharge;
        public float SkillBonus;
        public float UltimateBonus;
        public float SkillCooldown;
        public float UltimateCooldown;
        public float EnergyCost;
    }

    /// <summary>Keadaan tempur satu anggota tim: atribut, nyawa, energi, dan jeda kemampuan.</summary>
    public sealed class PartyMember
    {
        public CharacterData Data { get; }
        public CharacterSave Save { get; }
        public WeaponSave WeaponSave { get; private set; }
        public WeaponData Weapon { get; private set; }
        public Moveset Moves { get; }
        public CharacterVisual Visual { get; set; }
        public WeaponTrail Trail { get; set; }
        public CharacterStats Stats { get; private set; }

        public float Health { get; private set; }
        public float Energy { get; private set; }
        public float SkillTimer { get; private set; }
        public float UltimateTimer { get; private set; }
        public bool Alive => Health > 0f;
        public bool SkillReady => SkillTimer <= 0f;
        public bool UltimateReady => UltimateTimer <= 0f && Energy >= Stats.EnergyCost - 0.01f;

        private float attackBuff;
        private float attackBuffTimer;
        private float infusionTimer;

        /// <summary>Selama infusi aktif, serangan biasa membawa elemen karakter.</summary>
        public bool Infused => infusionTimer > 0f;

        public PartyMember(CharacterData data, CharacterSave save)
        {
            Data = data;
            Save = save;
            Moves = MovesetLibrary.For(data.Weapon);
        }

        public void Refresh(GameDatabase database, SaveData save)
        {
            float ratio = Stats.MaxHealth > 0f ? Health / Stats.MaxHealth : Mathf.Clamp01(Save.healthRatio);
            WeaponSave = save.Weapon(Save.weapon);
            Weapon = WeaponSave != null ? database.Weapon(WeaponSave.id) : database.Weapon(Data.defaultWeapon);
            Stats = Compute(Data, Save, Weapon, WeaponSave);
            Health = Mathf.Clamp(ratio * Stats.MaxHealth, 0f, Stats.MaxHealth);
            Energy = Mathf.Clamp(Energy, 0f, Stats.EnergyCost);
        }

        /// <summary>Atribut akhir dari level, senjata, tempaan, dan konstelasi.</summary>
        public static CharacterStats Compute(CharacterData data, CharacterSave save, WeaponData weapon, WeaponSave weaponSave)
        {
            float scale = DamageFormula.LevelScale(save.level);
            int weaponLevel = weaponSave != null ? weaponSave.level : 1;
            int refinement = weaponSave != null ? weaponSave.refinement : 1;
            float weaponAttack = weapon != null ? weapon.attack * (1f + (weaponLevel - 1) * 0.075f) : 0f;
            CharacterStats stats = new CharacterStats
            {
                MaxHealth = data.baseHp * scale,
                Attack = data.baseAttack * scale + weaponAttack,
                Defense = data.baseDefense * scale,
                CritRate = 0.12f,
                CritDamage = 0.6f,
                EnergyRecharge = 1f,
                SkillCooldown = data.skillCooldown,
                UltimateCooldown = data.ultimateCooldown,
                EnergyCost = data.energyCost
            };

            if (weapon != null)
            {
                float value = weapon.bonusValue * (1f + (weaponLevel - 1) * 0.02f) * (1f + (refinement - 1) * 0.25f);
                switch (weapon.bonusStat)
                {
                    case "attack": stats.Attack *= 1f + value; break;
                    case "hp": stats.MaxHealth *= 1f + value; break;
                    case "defense": stats.Defense *= 1f + value; break;
                    case "crit": stats.CritRate += value; break;
                    case "critDamage": stats.CritDamage += value; break;
                    case "energy": stats.EnergyRecharge += value; break;
                    case "element": stats.ElementBonus += value; break;
                }
            }

            if (save.constellation >= 1) stats.SkillCooldown *= 0.85f;
            if (save.constellation >= 2) stats.Attack *= 1.12f;
            if (save.constellation >= 3) stats.SkillBonus += 0.25f;
            if (save.constellation >= 4) stats.CritRate += 0.08f;
            if (save.constellation >= 5) stats.UltimateBonus += 0.30f;
            if (save.constellation >= 6)
            {
                stats.ElementBonus += 0.20f;
                stats.EnergyCost *= 0.8f;
            }
            return stats;
        }

        public float CurrentAttack => Stats.Attack * (1f + (attackBuffTimer > 0f ? attackBuff : 0f));

        public void Tick(float deltaTime)
        {
            SkillTimer = Mathf.Max(0f, SkillTimer - deltaTime);
            UltimateTimer = Mathf.Max(0f, UltimateTimer - deltaTime);
            attackBuffTimer = Mathf.Max(0f, attackBuffTimer - deltaTime);
            infusionTimer = Mathf.Max(0f, infusionTimer - deltaTime);
        }

        public void BuffAttack(float amount, float seconds)
        {
            attackBuff = Mathf.Max(attackBuffTimer > 0f ? attackBuff : 0f, amount);
            attackBuffTimer = Mathf.Max(attackBuffTimer, seconds);
        }

        public void Infuse(float seconds)
        {
            infusionTimer = Mathf.Max(infusionTimer, seconds);
        }

        public void StartSkillCooldown()
        {
            SkillTimer = Stats.SkillCooldown;
        }

        public void SpendUltimate()
        {
            Energy = 0f;
            UltimateTimer = Stats.UltimateCooldown;
        }

        public void GainEnergy(float amount)
        {
            Energy = Mathf.Min(Stats.EnergyCost, Energy + amount * Stats.EnergyRecharge);
        }

        public void Damage(float amount)
        {
            Health = Mathf.Max(0f, Health - amount);
        }

        public float Heal(float amount)
        {
            if (Health <= 0f) return 0f;
            float before = Health;
            Health = Mathf.Min(Stats.MaxHealth, Health + amount);
            return Health - before;
        }

        public void Revive(float ratio)
        {
            Health = Mathf.Max(Health, Stats.MaxHealth * ratio);
        }

        public void RestoreAll()
        {
            Health = Stats.MaxHealth;
            Energy = Stats.EnergyCost;
            SkillTimer = 0f;
            UltimateTimer = 0f;
        }

        public void StoreState()
        {
            Save.healthRatio = Stats.MaxHealth > 0f ? Health / Stats.MaxHealth : 1f;
            Save.energy = Energy;
        }

        public void RestoreEnergy(float value)
        {
            Energy = Mathf.Clamp(value, 0f, Stats.EnergyCost);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Lumenfall
{
    /// <summary>Mengelola empat slot tim: model, pergantian karakter, penyembuhan, dan energi.</summary>
    public sealed class PartyController : MonoBehaviour
    {
        private const float SwitchDelay = 0.8f;

        private readonly List<PartyMember> members = new List<PartyMember>();
        private float switchTimer;

        public IReadOnlyList<PartyMember> Members => members;
        public int ActiveIndex { get; private set; }
        public PartyMember Active => members.Count > 0 ? members[Mathf.Clamp(ActiveIndex, 0, members.Count - 1)] : null;
        public float SwitchCooldown => switchTimer;
        public bool AnyAlive => members.Exists(item => item.Alive);

        private static Game Game => Game.Instance;

        /// <summary>Menyusun ulang tim dari data simpanan, misalnya setelah susunan diubah di menu.</summary>
        public void Rebuild()
        {
            StoreState();
            foreach (PartyMember member in members)
            {
                if (member.Trail != null) Destroy(member.Trail.gameObject);
                if (member.Visual != null) Destroy(member.Visual.gameObject);
            }
            members.Clear();

            SaveData save = Game.Save.Data;
            foreach (string id in save.party)
            {
                CharacterData data = Game.Database.Character(id);
                CharacterSave state = save.Character(id);
                if (data == null || state == null || members.Count >= 4) continue;
                PartyMember member = new PartyMember(data, state);
                member.Refresh(Game.Database, save);
                member.RestoreEnergy(state.energy);
                CreateVisual(member);
                members.Add(member);
            }
            ActiveIndex = Mathf.Clamp(save.activeSlot, 0, Mathf.Max(0, members.Count - 1));
            if (members.Count > 0 && !Active.Alive)
            {
                int alive = members.FindIndex(item => item.Alive);
                if (alive >= 0) ActiveIndex = alive;
                else Active.Revive(0.5f);
            }
            for (int i = 0; i < members.Count; i++) members[i].Visual.SetVisible(i == ActiveIndex);
            if (Active != null) Game.Player.OnMemberChanged(Active, false);
            GameEvents.RaisePartyChanged();
        }

        private void CreateVisual(PartyMember member)
        {
            GameObject prefab = Game.Catalog.Prefab(member.Data.prefab);
            GameObject instance = prefab != null ? Instantiate(prefab, Game.Player.transform) : new GameObject(member.Data.prefab);
            if (prefab == null) instance.transform.SetParent(Game.Player.transform, false);
            instance.name = member.Data.prefab;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            CharacterVisual visual = instance.GetComponent<CharacterVisual>();
            if (visual == null) visual = instance.AddComponent<CharacterVisual>();
            member.Visual = visual;
            visual.Prepare();
            if (member.Weapon != null) visual.EquipWeapon(member.Weapon.model, member.Data.Weapon);
            member.Trail = WeaponTrail.Create(visual);
        }

        /// <summary>Menghitung ulang atribut dan senjata tanpa membuat ulang model.</summary>
        public void RefreshStats()
        {
            foreach (PartyMember member in members)
            {
                member.Refresh(Game.Database, Game.Save.Data);
                if (member.Weapon != null) member.Visual.EquipWeapon(member.Weapon.model, member.Data.Weapon);
            }
            GameEvents.RaisePartyChanged();
        }

        public bool CanSwitch(int index)
        {
            return index >= 0 && index < members.Count && index != ActiveIndex && members[index].Alive && switchTimer <= 0f;
        }

        public bool Switch(int index, bool forced = false)
        {
            if (!forced && !CanSwitch(index)) return false;
            if (index < 0 || index >= members.Count || !members[index].Alive) return false;
            PartyMember previous = Active;
            previous.Visual.ShowWings(false);
            previous.Visual.SetVisible(false);
            if (previous.Trail != null) previous.Trail.Stop();
            ActiveIndex = index;
            Game.Save.Data.activeSlot = index;
            switchTimer = SwitchDelay;
            PartyMember next = Active;
            next.Visual.SetVisible(true);
            Vector3 center = Game.Player.Center;
            Color color = ElementPalette.Of(next.Data.Element);
            Game.Vfx.Ring(center, color, 2.4f, 0.3f);
            Game.Vfx.Motes(center, color, 16, 0.7f, 2.2f, 0.2f);
            next.Visual.Flash(Color.Lerp(color, Color.white, 0.5f), 0.9f);
            Game.Audio.Play("switch", center, 0.7f);
            Game.Player.OnMemberChanged(next, true);
            GameEvents.RaisePartyChanged();
            return true;
        }

        public bool SwitchToNextAlive()
        {
            for (int i = 1; i <= members.Count; i++)
            {
                int index = (ActiveIndex + i) % members.Count;
                if (members[index].Alive) return Switch(index, true);
            }
            return false;
        }

        public void HealAll(float amount, Vector3 at)
        {
            foreach (PartyMember member in members)
            {
                float healed = member.Heal(amount);
                if (member == Active && healed >= 1f)
                {
                    GameEvents.ShowDamage(new DamageText { Position = at + Vector3.up * 0.6f, Amount = healed, OnPlayer = true, Label = "heal" });
                }
            }
            Game.Audio.Play("heal", at, 0.6f);
        }

        public void RestoreAll()
        {
            foreach (PartyMember member in members) member.RestoreAll();
        }

        public void ReviveAll(float ratio)
        {
            foreach (PartyMember member in members)
            {
                if (!member.Alive) member.Revive(ratio);
            }
        }

        /// <summary>Energi mengisi penuh karakter aktif dan sebagian untuk cadangan.</summary>
        public void ShareEnergy(float amount)
        {
            for (int i = 0; i < members.Count; i++) members[i].GainEnergy(i == ActiveIndex ? amount : amount * 0.6f);
        }

        public void GainExperience(int amount)
        {
            foreach (PartyMember member in members)
            {
                int levels = Inventory.AddExperience(member.Save, amount);
                if (levels <= 0) continue;
                member.Refresh(Game.Database, Game.Save.Data);
                member.Heal(member.Stats.MaxHealth * 0.3f);
                GameEvents.ShowToast(member.Data.shortName + " naik ke Lv. " + member.Save.level);
            }
        }

        public void StoreState()
        {
            foreach (PartyMember member in members) member.StoreState();
        }

        private void Update()
        {
            if (Game == null || Game.Mode == GameMode.Title) return;
            float dt = Time.deltaTime;
            switchTimer = Mathf.Max(0f, switchTimer - dt);
            foreach (PartyMember member in members)
            {
                member.Tick(dt);
                if (!Game.Enemies.InCombat && member.Alive) member.Heal(member.Stats.MaxHealth * 0.006f * dt);
            }
        }
    }
}

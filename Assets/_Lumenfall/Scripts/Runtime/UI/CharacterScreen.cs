using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumenfall
{
    /// <summary>
    /// Layar karakter: model 3D yang bisa diputar, atribut, senjata, konstelasi, dan kisah.
    /// </summary>
    public sealed class CharacterScreen : UiScreen
    {
        private static readonly int ClearId = Shader.PropertyToID("_LF_GrassClear");
        private static readonly string[] TabIds = { "stats", "weapon", "constellation", "story" };
        private static readonly string[] TabNames = { "Atribut", "Senjata", "Konstelasi", "Kisah" };

        private const float CameraDistance = 3.5f;
        private const float CameraHeight = 0.92f;
        private const float CameraTurn = 14f;

        private readonly string firstTab;
        private VisualElement roster;
        private VisualElement panel;
        private VisualElement partyRow;
        private string tab;
        private string selected;
        private CharacterVisual preview;
        private Transform stage;
        private bool dragging;
        private float showTimer;
        private Label journals;
        private Label ores;
        private Label gold;

        public override bool PausesWorld => false;

        public CharacterScreen(string tab)
        {
            firstTab = tab;
        }

        private static SaveData Save => Game.Save.Data;

        public override void Build(VisualElement parent)
        {
            Root = UiKit.Solid(parent, "screen screen-clear");
            VisualElement shade = UiKit.Box(Root, "layer");
            shade.style.right = StyleKeyword.Auto;
            shade.style.width = 236f;
            shade.style.backgroundColor = new Color(0.03f, 0.04f, 0.10f, 0.34f);
            VisualElement header = Header("Karakter", false);
            journals = Currency(header, "icon_journal", Save.journals);
            ores = Currency(header, "icon_ore", Save.ores);
            gold = Currency(header, "icon_gold", Save.gold);
            header.Q<Button>().BringToFront();

            VisualElement handle = UiKit.Solid(Root, "layer");
            handle.style.top = 92f;
            handle.style.left = 230f;
            handle.style.right = 660f;
            handle.RegisterCallback<PointerDownEvent>(evt =>
            {
                dragging = true;
                handle.CapturePointer(evt.pointerId);
            });
            handle.RegisterCallback<PointerUpEvent>(evt =>
            {
                dragging = false;
                handle.ReleasePointer(evt.pointerId);
            });
            handle.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (dragging) Game.View.RotateOrbit(evt.deltaPosition.x * 0.35f);
            });

            roster = UiKit.Box(Root, "roster");
            panel = UiKit.Solid(Root, "side-panel panel");
            partyRow = UiKit.Box(Root, "row");
            partyRow.style.position = Position.Absolute;
            partyRow.style.left = 250f;
            partyRow.style.bottom = 44f;

            GameObject item = new GameObject("Panggung Karakter");
            stage = item.transform;
            float facing = ClearFacing(Game.Player.transform.position, Game.Player.transform.eulerAngles.y);
            stage.SetPositionAndRotation(Game.Player.transform.position, Quaternion.Euler(0f, facing, 0f));
            Game.Player.Visual.SetVisible(false);
            Vector3 center = stage.position;
            Shader.SetGlobalVector(ClearId, new Vector4(center.x, center.y, center.z, 5.5f));
            tab = firstTab;
            Select(Game.Party.Active.Data.id);
            Game.View.Orbit(stage, facing - CameraTurn, CameraDistance, CameraHeight);
        }

        /// <summary>Arah hadap yang pandangan kameranya paling bebas dari pohon, tiang, atau dinding, dicari mulai dari arah pemain sekarang.</summary>
        private static float ClearFacing(Vector3 center, float yaw)
        {
            Vector3 middle = center + Vector3.up * CameraHeight;
            float best = yaw;
            int fewest = int.MaxValue;
            for (int i = 0; i < 24 && fewest > 0; i++)
            {
                float candidate = yaw + (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * 15f;
                Quaternion view = Quaternion.Euler(4f, candidate - CameraTurn, 0f);
                Vector3 eye = middle + view * Vector3.forward * CameraDistance;
                int blocked = Physics.CheckSphere(eye, 0.45f, WorldMask.Solid, QueryTriggerInteraction.Ignore) ? 20 : 0;
                for (int side = -2; side <= 2; side++)
                {
                    for (int level = -1; level <= 1; level++)
                    {
                        Vector3 path = middle + view * Vector3.right * (side * 0.6f) + Vector3.up * (level * 0.7f) - eye;
                        if (Physics.SphereCast(eye, 0.1f, path.normalized, out _, path.magnitude - 0.55f, WorldMask.Solid, QueryTriggerInteraction.Ignore)) blocked++;
                    }
                }
                if (blocked >= fewest) continue;
                fewest = blocked;
                best = candidate;
            }
            return best;
        }

        /// <summary>Menampilkan karakter tertentu di panggung.</summary>
        public void Select(string id)
        {
            selected = id;
            SpawnPreview();
            Refresh();
        }

        private void SpawnPreview()
        {
            if (preview != null) Object.Destroy(preview.gameObject);
            CharacterData data = Game.Database.Character(selected);
            GameObject prefab = Game.Catalog.Prefab(data.prefab);
            if (prefab == null) return;
            GameObject item = Object.Instantiate(prefab, stage);
            item.transform.localPosition = Vector3.zero;
            item.transform.localRotation = Quaternion.identity;
            preview = item.GetComponent<CharacterVisual>();
            if (preview == null) return;
            preview.Prepare();
            WeaponData weapon = CurrentWeapon(out _);
            if (weapon != null) preview.EquipWeapon(weapon.model, data.Weapon);
            preview.PresentWeapon();
            Moveset moves = MovesetLibrary.For(data.Weapon);
            preview.animationPlayer?.Play(moves.Show, 0f);
            ClipEntry show = Game.Catalog.Clip(moves.Show);
            showTimer = show != null ? show.length : 1f;
            if (preview.face != null) preview.face.SetMood("smile", 3f);
            Game.Vfx.Motes(stage.position + Vector3.up, ElementPalette.Of(data.Element), 40, 0.8f, 1.8f, 0.2f);
        }

        private WeaponData CurrentWeapon(out WeaponSave state)
        {
            CharacterSave owned = Save.Character(selected);
            state = owned != null ? Save.Weapon(owned.weapon) : null;
            return state != null ? Game.Database.Weapon(state.id) : Game.Database.Weapon(Game.Database.Character(selected).defaultWeapon);
        }

        private void Refresh()
        {
            journals.text = UiKit.Number(Save.journals);
            ores.text = UiKit.Number(Save.ores);
            gold.text = UiKit.Number(Save.gold);
            BuildRoster();
            BuildPartyRow();
            panel.Clear();
            CharacterData data = Game.Database.Character(selected);
            CharacterSave owned = Save.Character(selected);
            Color color = ElementPalette.Of(data.Element);
            VisualElement titleRow = UiKit.Box(panel, "row");
            UiKit.Image(titleRow, "element_" + data.Element.ToString().ToLowerInvariant(), "currency-icon").style.width = 40f;
            UiKit.Title(titleRow, data.name, "heading");
            UiKit.Text(panel, UiKit.Stars(data.rarity), "gold");
            Label title = UiKit.Text(panel, data.title + "   \u2022   " + ElementPalette.NameOf(data.Element) + "   \u2022   " + WeaponName(data.Weapon), "small");
            title.style.color = color;

            VisualElement tabs = UiKit.Box(panel, "row");
            tabs.style.marginTop = 14f;
            for (int i = 0; i < TabIds.Length; i++)
            {
                string id = TabIds[i];
                UiKit.Button(tabs, TabNames[i], () =>
                {
                    tab = id;
                    Refresh();
                }, id == tab ? "tab tab-active" : "tab");
            }
            UiKit.Box(panel, "divider").style.marginTop = 0f;
            ScrollView body = UiKit.Scroll(panel);
            if (owned == null)
            {
                UiKit.Text(body, "Karakter ini belum bergabung. Temui ia lewat cerita atau Panggilan Bintang.", "wrap-text muted");
                if (tab != "story") BuildSkills(body, data);
                else BuildStory(body, data);
                return;
            }
            switch (tab)
            {
                case "weapon": BuildWeapon(body, data, owned); break;
                case "constellation": BuildConstellation(body, data, owned); break;
                case "story": BuildStory(body, data); break;
                default: BuildStats(body, data, owned); break;
            }
        }

        private static string WeaponName(WeaponKind kind)
        {
            switch (kind)
            {
                case WeaponKind.Greatsword: return "Pedang Besar";
                case WeaponKind.Polearm: return "Senjata Galah";
                case WeaponKind.Tome: return "Kitab Sihir";
                default: return "Pedang";
            }
        }

        private void BuildRoster()
        {
            roster.Clear();
            ScrollView scroll = UiKit.Scroll(roster);
            foreach (CharacterData data in Game.Database.Characters)
            {
                CharacterSave owned = Save.Character(data.id);
                string id = data.id;
                Button card = UiKit.Card(scroll, id, owned != null ? "Lv. " + owned.level : string.Empty, id == selected, () => Select(id));
                if (owned == null) card.style.opacity = 0.45f;
            }
        }

        private void BuildPartyRow()
        {
            partyRow.Clear();
            bool inParty = Save.party.Contains(selected);
            bool owned = Save.Character(selected) != null;
            if (!owned) return;
            if (inParty)
            {
                Button remove = UiKit.Button(partyRow, "Keluarkan dari Tim", () => ToggleParty(false), "btn btn-dark");
                remove.SetEnabled(Save.party.Count > 1);
                int index = Save.party.IndexOf(selected);
                UiKit.Text(partyRow, "Slot tim " + (index + 1), "gold pill");
                return;
            }
            Button add = UiKit.Button(partyRow, "Masukkan ke Tim", () => ToggleParty(true));
            add.SetEnabled(Save.party.Count < 4);
            if (Save.party.Count >= 4) UiKit.Text(partyRow, "Tim penuh (4 karakter)", "muted pill");
        }

        private void ToggleParty(bool add)
        {
            if (add) Save.party.Add(selected);
            else Save.party.Remove(selected);
            Save.activeSlot = 0;
            Game.Party.Rebuild();
            Game.Player.Visual.SetVisible(false);
            Refresh();
        }

        // ------------------------------------------------------------------ isi tab

        private void BuildStats(VisualElement body, CharacterData data, CharacterSave owned)
        {
            WeaponData weapon = CurrentWeapon(out WeaponSave weaponState);
            CharacterStats stats = PartyMember.Compute(data, owned, weapon, weaponState);
            UiKit.Text(body, "Level " + owned.level + " / " + Inventory.MaxCharacterLevel, "bold");
            HealthBar progress = new HealthBar(string.Empty, new Color(0.95f, 0.80f, 0.48f));
            body.Add(progress);
            progress.style.marginTop = 8f;
            progress.style.marginBottom = 12f;
            progress.Snap(owned.level >= Inventory.MaxCharacterLevel ? 1f : owned.experience / (float)Inventory.ExperienceForLevel(owned.level));
            VisualElement buttons = UiKit.Box(body, "row");
            Button one = UiKit.Button(buttons, "Naikkan (1 jurnal)", () => LevelUp(owned, 1));
            Button many = UiKit.Button(buttons, "5 jurnal", () => LevelUp(owned, 5), "btn btn-dark");
            bool possible = Save.journals > 0 && Save.gold >= 200 && owned.level < Inventory.MaxCharacterLevel;
            one.SetEnabled(possible);
            many.SetEnabled(possible);
            UiKit.Box(body, "divider");
            UiKit.StatRow(body, "HP Maksimum", UiKit.Number(stats.MaxHealth), true);
            UiKit.StatRow(body, "ATK", UiKit.Number(stats.Attack), false);
            UiKit.StatRow(body, "DEF", UiKit.Number(stats.Defense), true);
            UiKit.StatRow(body, "Peluang Kritis", UiKit.Percent(stats.CritRate), false);
            UiKit.StatRow(body, "Kerusakan Kritis", UiKit.Percent(stats.CritDamage), true);
            UiKit.StatRow(body, "Bonus Elemen", UiKit.Percent(stats.ElementBonus), false);
            UiKit.StatRow(body, "Pengisian Energi", UiKit.Percent(stats.EnergyRecharge), true);
            UiKit.Box(body, "divider");
            BuildSkills(body, data);
        }

        private static void BuildSkills(VisualElement body, CharacterData data)
        {
            Ability(body, "Skill Elemen", data.skillName, data.skillDescription + "  Jeda " + data.skillCooldown.ToString("0.#") + " detik.");
            Ability(body, "Ultimate", data.ultimateName, data.ultimateDescription + "  Energi " + data.energyCost.ToString("0") + ".");
            Ability(body, "Bakat", data.passiveName, data.passiveDescription);
        }

        private static void Ability(VisualElement body, string kind, string name, string description)
        {
            UiKit.Text(body, kind, "tiny muted").style.marginTop = 10f;
            UiKit.Text(body, name, "bold gold");
            UiKit.Text(body, description, "small wrap-text");
        }

        private void LevelUp(CharacterSave owned, int count)
        {
            int before = owned.level;
            for (int i = 0; i < count; i++)
            {
                if (!Game.Inventory.UseJournal(owned)) break;
            }
            if (owned.level > before)
            {
                Game.Audio.PlayInterface("levelup", 0.8f);
                Game.Vfx.Pillar(stage.position, new Color(1f, 0.86f, 0.5f), 5f, 1.8f, 0.8f);
                Game.Vfx.Motes(stage.position + Vector3.up, new Color(1f, 0.9f, 0.6f), 40, 0.8f, 2.4f, 0.2f);
            }
            else
            {
                Game.Audio.PlayInterface("pickup", 0.5f);
            }
            Game.Party.RefreshStats();
            Game.Player.Visual.SetVisible(false);
            Refresh();
        }

        private void BuildWeapon(VisualElement body, CharacterData data, CharacterSave owned)
        {
            WeaponData weapon = CurrentWeapon(out WeaponSave state);
            if (weapon != null && state != null)
            {
                UiKit.Text(body, weapon.name, "bold gold");
                UiKit.Text(body, UiKit.Stars(weapon.rarity) + "   Lv. " + state.level + " / " + Inventory.MaxWeaponLevel + "   Tempaan " + state.refinement, "small");
                UiKit.StatRow(body, "ATK Senjata", UiKit.Number(weapon.attack * (1f + (state.level - 1) * 0.075f)), true);
                UiKit.StatRow(body, StatName(weapon.bonusStat), "+" + UiKit.Percent(weapon.bonusValue * (1f + (state.level - 1) * 0.02f) * (1f + (state.refinement - 1) * 0.25f)), false);
                UiKit.Text(body, weapon.passiveName, "bold").style.marginTop = 8f;
                UiKit.Text(body, weapon.passiveDescription, "small wrap-text");
                UiKit.Text(body, weapon.lore, "tiny muted wrap-text").style.marginTop = 6f;
                VisualElement buttons = UiKit.Box(body, "wrap");
                buttons.style.marginTop = 10f;
                int gold = Inventory.GoldForWeaponLevel(state.level);
                Button upgrade = UiKit.Button(buttons, "Tempa (1 kristal, " + gold + " emas)", () =>
                {
                    if (!Game.Inventory.UpgradeWeapon(state)) return;
                    Game.Audio.PlayInterface("forge", 0.7f);
                    AfterWeaponChange();
                });
                upgrade.SetEnabled(Save.ores > 0 && Save.gold >= gold && state.level < Inventory.MaxWeaponLevel);
                Button refine = UiKit.Button(buttons, "Satukan", () =>
                {
                    if (!Game.Inventory.RefineWeapon(state)) return;
                    Game.Audio.PlayInterface("levelup", 0.7f);
                    AfterWeaponChange();
                }, "btn btn-dark");
                refine.SetEnabled(state.refinement < Inventory.MaxRefinement && Save.weapons.Exists(item => item.id == state.id && item.uid != state.uid && !Game.Inventory.IsEquipped(item.uid)));
            }
            UiKit.Box(body, "divider");
            UiKit.Text(body, "Ganti senjata", "muted small");
            VisualElement grid = UiKit.Box(body, "wrap");
            List<WeaponSave> weapons = Game.Inventory.WeaponsFor(data.Weapon);
            foreach (WeaponSave item in weapons)
            {
                CharacterSave wielder = Game.Inventory.Wielder(item.uid);
                string badge = wielder != null ? Game.Database.Character(wielder.id).shortName : "Lv. " + item.level;
                WeaponSave captured = item;
                UiKit.Card(grid, item.id, badge, state != null && item.uid == state.uid, () =>
                {
                    Game.Inventory.Equip(owned, captured);
                    AfterWeaponChange();
                });
            }
        }

        private static string StatName(string stat)
        {
            switch (stat)
            {
                case "attack": return "ATK";
                case "hp": return "HP";
                case "defense": return "DEF";
                case "crit": return "Peluang Kritis";
                case "critDamage": return "Kerusakan Kritis";
                case "energy": return "Pengisian Energi";
                case "element": return "Bonus Elemen";
                default: return "Bonus";
            }
        }

        private void AfterWeaponChange()
        {
            Game.Party.RefreshStats();
            Game.Player.Visual.SetVisible(false);
            WeaponData weapon = CurrentWeapon(out _);
            if (preview != null && weapon != null)
            {
                preview.EquipWeapon(weapon.model, Game.Database.Character(selected).Weapon);
                preview.PresentWeapon();
            }
            Refresh();
        }

        private static void BuildConstellation(VisualElement body, CharacterData data, CharacterSave owned)
        {
            UiKit.Text(body, "Konstelasi terbuka setiap kali karakter yang sama didapat lagi.", "small muted wrap-text").style.marginBottom = 10f;
            for (int i = 0; i < data.constellations.Length; i++)
            {
                bool on = i < owned.constellation;
                VisualElement node = UiKit.Box(body, on ? "node node-on" : "node");
                UiKit.Text(node, (i + 1).ToString(), "node-mark bold");
                VisualElement text = UiKit.Box(node, "grow");
                UiKit.Text(text, data.constellations[i].name, on ? "gold bold" : "bold");
                UiKit.Text(text, data.constellations[i].description, "small wrap-text");
            }
        }

        private static void BuildStory(VisualElement body, CharacterData data)
        {
            UiKit.Text(body, "\u201C" + data.greeting + "\u201D", "gold wrap-text");
            UiKit.Text(body, data.story, "wrap-text").style.marginTop = 14f;
        }

        // ------------------------------------------------------------------ pembaruan

        public override void Tick(float deltaTime)
        {
            if (preview == null) return;
            showTimer -= deltaTime;
            if (showTimer <= 0f && showTimer + deltaTime > 0f) preview.animationPlayer?.Play(MovesetLibrary.For(Game.Database.Character(selected).Weapon).Idle, 0.3f);
            preview.Wind = Game.Lighting.WindVector * 2f;
            preview.Tick(deltaTime);
        }

        public override void Closed()
        {
            Game.View.StopOrbit();
            Shader.SetGlobalVector(ClearId, Vector4.zero);
            if (stage != null) Object.Destroy(stage.gameObject);
            if (Game.Player.Visual != null) Game.Player.Visual.SetVisible(true);
        }
    }
}

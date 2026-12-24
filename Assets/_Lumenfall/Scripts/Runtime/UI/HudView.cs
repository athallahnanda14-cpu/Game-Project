using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumenfall
{
    /// <summary>Tampilan saat bermain: nyawa, tim, kemampuan, peta mini, gaya, dan angka kerusakan.</summary>
    public sealed class HudView
    {
        private const float MapPixels = 1720f;
        private const float MiniSize = 206f;

        private sealed class PartySlot
        {
            public VisualElement root;
            public VisualElement portrait;
            public Label name;
            public HealthBar health;
            public RadialElement energy;
            public string id;
        }

        private sealed class EnemyBar
        {
            public VisualElement root;
            public Label level;
            public HealthBar health;
            public HealthBar stagger;
            public Enemy enemy;
        }

        private sealed class Floating
        {
            public Label label;
            public Vector3 position;
            public Vector2 drift;
            public float age;
            public float life;
            public float size;
            public bool active;
        }

        private readonly VisualElement root;
        private readonly VisualElement world;
        private readonly VisualElement miniImage;
        private readonly VisualElement miniArrow;
        private readonly VisualElement miniDots;
        private readonly Label clock;
        private readonly VisualElement tracker;
        private readonly Label questName;
        private readonly Label questStep;
        private readonly VisualElement party;
        private readonly PartySlot[] slots = new PartySlot[4];
        private readonly HealthBar vitalsBar;
        private readonly Label vitalsText;
        private readonly VisualElement abilities;
        private readonly RadialElement skillRing;
        private readonly RadialElement ultimateRing;
        private readonly Label skillTime;
        private readonly Label ultimateTime;
        private readonly VisualElement skillIcon;
        private readonly VisualElement ultimateIcon;
        private readonly Label skillKey;
        private readonly Label ultimateKey;
        private readonly VisualElement styleRoot;
        private readonly Label styleRank;
        private readonly Label styleTitle;
        private readonly Label styleAction;
        private readonly Label styleHits;
        private readonly HealthBar styleBar;
        private readonly VisualElement bossRoot;
        private readonly Label bossName;
        private readonly HealthBar bossHealth;
        private readonly HealthBar bossBreak;
        private readonly VisualElement prompt;
        private readonly Label promptKey;
        private readonly Label promptText;
        private readonly VisualElement finisher;
        private readonly Label finisherKey;
        private readonly LockElement lockMark;
        private readonly VisualElement stamina;
        private readonly RadialElement staminaRing;
        private readonly VisualElement questMark;
        private readonly Label questDistance;
        private readonly Label fps;
        private readonly VisualElement toasts;
        private readonly VisualElement hint;
        private readonly Label hintText;
        private readonly List<EnemyBar> enemyBars = new List<EnemyBar>();
        private readonly List<Floating> floats = new List<Floating>();
        private readonly List<VisualElement> dots = new List<VisualElement>();
        private float staminaAlpha;
        private float hintTimer;
        private float fpsTimer;
        private int fpsFrames;
        private int lastRank = -1;
        private Element iconElement = (Element)(-1);
        private Enemy shownBoss;
        private float rankPulse;

        private static Game Game => Game.Instance;

        public VisualElement Root => root;

        public HudView(VisualElement parent, System.Action<string> openScreen)
        {
            root = UiKit.Box(parent, "layer");
            world = UiKit.Box(root, "layer");

            VisualElement corner = UiKit.Box(root, "hud-corner-tl");
            VisualElement mini = UiKit.Box(corner, "minimap");
            miniImage = UiKit.Box(mini, "minimap-image");
            if (Game.Catalog.worldMap != null) miniImage.style.backgroundImage = new StyleBackground(Game.Catalog.worldMap);
            miniDots = UiKit.Box(mini, "layer");
            miniArrow = UiKit.Image(mini, "icon_arrow", "minimap-arrow");
            clock = UiKit.Text(corner, string.Empty, "hud-clock shadow-text");

            tracker = UiKit.Box(root, "quest-tracker");
            questName = UiKit.Text(tracker, string.Empty, "quest-name shadow-text");
            questStep = UiKit.Text(tracker, string.Empty, "quest-step shadow-text");

            VisualElement quick = UiKit.Box(root, "quick-keys");
            QuickKey(quick, "icon_wish", "V", () => openScreen("gacha"));
            QuickKey(quick, "icon_character", "C", () => openScreen("character"));
            QuickKey(quick, "icon_bag", "B", () => openScreen("inventory"));
            QuickKey(quick, "icon_quest", "J", () => openScreen("quest"));
            QuickKey(quick, "icon_map", "M", () => openScreen("map"));
            QuickKey(quick, "icon_menu", "Esc", () => openScreen("menu"));

            party = UiKit.Box(root, "party");
            for (int i = 0; i < slots.Length; i++) slots[i] = CreateSlot(i);

            VisualElement vitals = UiKit.Box(root, "vitals");
            vitalsBar = new HealthBar("vitals-bar", new Color(0.58f, 0.87f, 0.45f));
            vitals.Add(vitalsBar);
            vitalsText = UiKit.Text(vitals, string.Empty, "vitals-text shadow-text");

            abilities = UiKit.Box(root, "abilities");
            VisualElement skill = UiKit.Box(abilities, "ability");
            skillRing = new RadialElement().Configure(Color.white, Color.clear, 6f);
            skillIcon = UiKit.Box(skill, "ability-icon");
            skill.Add(skillRing);
            skillTime = UiKit.Text(skill, string.Empty, "ability-time shadow-text");
            skillKey = UiKit.Text(skill, "E", "ability-key shadow-text");
            VisualElement ultimate = UiKit.Box(abilities, "ability ability-large");
            ultimateRing = new RadialElement().Configure(Color.white, new Color(0f, 0f, 0f, 0.3f), 8f);
            ultimateIcon = UiKit.Box(ultimate, "ability-icon");
            ultimate.Add(ultimateRing);
            ultimateTime = UiKit.Text(ultimate, string.Empty, "ability-time shadow-text");
            ultimateKey = UiKit.Text(ultimate, "Q", "ability-key shadow-text");

            styleRoot = UiKit.Box(root, "style-meter");
            styleRank = UiKit.Title(styleRoot, "D", "style-rank shadow-text");
            styleTitle = UiKit.Text(styleRoot, string.Empty, "style-title shadow-text");
            styleBar = new HealthBar("style-bar", new Color(1f, 0.84f, 0.5f));
            styleRoot.Add(styleBar);
            styleHits = UiKit.Text(styleRoot, string.Empty, "style-hits shadow-text");
            styleAction = UiKit.Text(styleRoot, string.Empty, "style-action shadow-text");

            bossRoot = UiKit.Box(root, "boss");
            bossName = UiKit.Title(bossRoot, string.Empty, "boss-name shadow-text");
            bossHealth = new HealthBar("boss-bar", new Color(0.86f, 0.28f, 0.30f));
            bossRoot.Add(bossHealth);
            bossBreak = new HealthBar("boss-break", new Color(1f, 0.80f, 0.42f));
            bossRoot.Add(bossBreak);
            UiKit.Show(bossRoot, false);

            prompt = UiKit.Box(root, "prompt");
            promptKey = UiKit.Text(prompt, "F", "prompt-key");
            promptText = UiKit.Text(prompt, string.Empty);
            finisher = UiKit.Box(root, "prompt finisher-prompt");
            finisherKey = UiKit.Text(finisher, "F", "prompt-key");
            UiKit.Text(finisher, "EKSEKUSI", "bold gold");

            lockMark = new LockElement { Tint = new Color(1f, 0.92f, 0.66f) };
            world.Add(lockMark);
            questMark = UiKit.Image(world, "icon_star", "lock");
            questDistance = UiKit.Text(world, string.Empty, "damage small");
            stamina = UiKit.Box(world, "stamina");
            staminaRing = new RadialElement().Configure(new Color(1f, 0.86f, 0.38f), new Color(0f, 0f, 0f, 0.35f), 7f);
            stamina.Add(staminaRing);

            toasts = UiKit.Box(root, "toast-column");
            hint = UiKit.Box(root, "hint");
            VisualElement hintBox = UiKit.Box(hint, "hint-box");
            hintText = UiKit.Text(hintBox, string.Empty);
            UiKit.Show(hint, false);
            fps = UiKit.Text(root, string.Empty, "fps");

            GameEvents.DamageShown += ShowDamage;
            GameEvents.Toast += message => AddToast(message);
            GameEvents.ItemGained += OnItemGained;
            GameEvents.PartyChanged += RefreshParty;
            GameEvents.QuestChanged += RefreshQuest;
        }

        private static void QuickKey(VisualElement parent, string icon, string key, System.Action action)
        {
            VisualElement item = UiKit.Solid(parent, "quick-key");
            UiKit.Image(item, icon, "quick-icon");
            UiKit.Text(item, key, "quick-label shadow-text");
            item.RegisterCallback<ClickEvent>(_ => action());
        }

        private PartySlot CreateSlot(int index)
        {
            PartySlot slot = new PartySlot { root = UiKit.Box(party, "party-slot") };
            VisualElement holder = UiKit.Box(slot.root, "party-portrait");
            slot.portrait = UiKit.Box(holder, "layer");
            slot.portrait.style.borderTopLeftRadius = slot.portrait.style.borderTopRightRadius = 32f;
            slot.portrait.style.borderBottomLeftRadius = slot.portrait.style.borderBottomRightRadius = 32f;
            slot.energy = new RadialElement().Configure(Color.white, Color.clear, 4f);
            holder.Add(slot.energy);
            VisualElement info = UiKit.Box(slot.root, "party-info");
            slot.name = UiKit.Text(info, string.Empty, "party-name shadow-text");
            slot.health = new HealthBar(string.Empty, new Color(0.58f, 0.87f, 0.45f));
            info.Add(slot.health);
            UiKit.Text(slot.root, (index + 1).ToString(), "party-key");
            return slot;
        }

        // ------------------------------------------------------------------ data

        public void RefreshParty()
        {
            IReadOnlyList<PartyMember> members = Game.Party.Members;
            for (int i = 0; i < slots.Length; i++)
            {
                PartySlot slot = slots[i];
                bool used = i < members.Count;
                UiKit.Show(slot.root, used);
                if (!used) continue;
                PartyMember member = members[i];
                if (slot.id != member.Data.id)
                {
                    slot.id = member.Data.id;
                    UiKit.SetImage(slot.portrait, "portrait_" + member.Data.id);
                    slot.name.text = member.Data.shortName;
                    slot.health.Snap(member.Health / member.Stats.MaxHealth);
                }
                slot.root.EnableInClassList("party-slot-active", i == Game.Party.ActiveIndex);
            }
        }

        public void RefreshQuest()
        {
            QuestData quest = Game.Quests.Current;
            QuestStepData step = Game.Quests.Step;
            UiKit.Show(tracker, Game.Quests.StoryFinished || (quest != null && step != null));
            if (quest == null || step == null)
            {
                questName.text = Game.Quests.StoryFinished ? "Aurelis Menunggumu" : string.Empty;
                questStep.text = Game.Quests.StoryFinished ? "Jelajahi dunia, kumpulkan Serpihan Cahaya, dan tantang kembali Takhta Gerhana." : string.Empty;
                return;
            }
            questName.text = quest.name;
            string progress = step.type == "perform" && step.count > 1 ? "  (" + Game.Quests.Progress + "/" + step.count + ")" : string.Empty;
            questStep.text = step.text + progress;
        }

        public void ShowHint(string text, float seconds)
        {
            hintText.text = text;
            hintTimer = seconds;
            UiKit.Show(hint, true);
        }

        public void AddToast(string message, string icon = null)
        {
            while (toasts.childCount > 5) toasts.RemoveAt(0);
            VisualElement toast = UiKit.Box(toasts, "toast row");
            if (icon != null) UiKit.Image(toast, icon, "currency-icon");
            UiKit.Text(toast, message);
            toast.style.opacity = 0f;
            toast.style.translate = new Translate(-30f, 0f);
            toast.schedule.Execute(() =>
            {
                toast.style.opacity = 1f;
                toast.style.translate = new Translate(0f, 0f);
            }).StartingIn(20);
            toast.schedule.Execute(() => toast.style.opacity = 0f).StartingIn(3600);
            toast.schedule.Execute(() => toast.RemoveFromHierarchy()).StartingIn(3950);
        }

        private void OnItemGained(string item, int amount)
        {
            string label;
            string icon;
            switch (item)
            {
                case "lumen": label = "Lumen"; icon = "icon_lumen"; break;
                case "gold": label = "Keping Emas"; icon = "icon_gold"; break;
                case "ticket": label = "Benang Takdir"; icon = "icon_ticket"; break;
                case "journal": label = "Jurnal Pengembara"; icon = "icon_journal"; break;
                case "ore": label = "Kristal Tempa"; icon = "icon_ore"; break;
                default: label = item; icon = null; break;
            }
            AddToast(label + "  +" + UiKit.Number(amount), icon);
        }

        // ------------------------------------------------------------------ setiap frame

        public void Update(bool visible)
        {
            UiKit.Show(root, visible);
            if (!visible || Game.Player.Member == null) return;
            float dt = Time.unscaledDeltaTime;
            UpdateMiniMap();
            UpdateParty(dt);
            UpdateAbilities();
            UpdateStyle(dt);
            UpdateBoss(dt);
            UpdatePrompts();
            UpdateEnemyBars(dt);
            UpdateWorldMarks(dt);
            UpdateFloats(dt);
            UpdateHint(dt);
            UpdateFps(dt);
        }

        private void UpdateHint(float dt)
        {
            if (hintTimer <= 0f) return;
            hintTimer -= dt;
            if (hintTimer <= 0f) UiKit.Show(hint, false);
        }

        private void UpdateFps(float dt)
        {
            bool show = Game.Graphics.Settings.showFps;
            UiKit.Show(fps, show);
            if (!show) return;
            fpsFrames++;
            fpsTimer += dt;
            if (fpsTimer < 0.5f) return;
            fps.text = Mathf.RoundToInt(fpsFrames / fpsTimer) + " FPS";
            fpsFrames = 0;
            fpsTimer = 0f;
        }

        private void UpdateMiniMap()
        {
            Vector3 position = Game.Player.transform.position;
            float scale = MapPixels / (WorldService.HalfSize * 2f);
            float x = (position.x + WorldService.HalfSize) * scale;
            float y = (WorldService.HalfSize - position.z) * scale;
            miniImage.style.translate = new Translate(MiniSize * 0.5f - 3f - x, MiniSize * 0.5f - 3f - y);
            miniArrow.style.rotate = new Rotate(Angle.Degrees(Game.Player.transform.eulerAngles.y));

            int used = 0;
            foreach (Enemy enemy in Game.Enemies.Active)
            {
                if (enemy.Alive && enemy.Aggro) PlaceDot(ref used, enemy.transform.position, position, scale, new Color(1f, 0.36f, 0.30f), false);
            }
            foreach (Waypoint waypoint in Game.Interactions.Waypoints) PlaceDot(ref used, waypoint.transform.position, position, scale, waypoint.Unlocked ? new Color(0.45f, 0.85f, 1f) : new Color(0.65f, 0.65f, 0.72f), false);
            foreach (Npc npc in Game.Interactions.Npcs) PlaceDot(ref used, npc.transform.position, position, scale, new Color(0.62f, 0.95f, 0.66f), false);
            Vector3? target = Game.Quests.MarkerPosition;
            if (target.HasValue) PlaceDot(ref used, target.Value, position, scale, new Color(1f, 0.84f, 0.36f), true);
            for (int i = used; i < dots.Count; i++) UiKit.Show(dots[i], false);

            float hour = Game.Lighting.TimeOfDay;
            int minutes = (int)(hour % 1f * 60f);
            string region = Game.World.Region != null ? Game.World.Region.name : "Aurelis";
            clock.text = region + "   " + ((int)hour).ToString("00") + "." + minutes.ToString("00");
        }

        private void PlaceDot(ref int used, Vector3 point, Vector3 player, float scale, Color color, bool clamp)
        {
            Vector2 offset = new Vector2(point.x - player.x, player.z - point.z) * scale;
            float limit = MiniSize * 0.5f - 12f;
            if (offset.magnitude > limit)
            {
                if (!clamp) return;
                offset = offset.normalized * limit;
            }
            if (used >= dots.Count) dots.Add(UiKit.Box(miniDots, "dot"));
            VisualElement dot = dots[used++];
            UiKit.Show(dot, true);
            dot.style.backgroundColor = color;
            dot.style.translate = new Translate(MiniSize * 0.5f - 3f + offset.x, MiniSize * 0.5f - 3f + offset.y);
        }

        private void UpdateParty(float dt)
        {
            IReadOnlyList<PartyMember> members = Game.Party.Members;
            for (int i = 0; i < members.Count && i < slots.Length; i++)
            {
                PartyMember member = members[i];
                slots[i].health.Set(member.Health / Mathf.Max(member.Stats.MaxHealth, 1f), dt);
                Color color = ElementPalette.Of(member.Data.Element);
                slots[i].energy.Set(member.Energy / Mathf.Max(member.Stats.EnergyCost, 1f), member.UltimateReady ? color : color * 0.8f);
                slots[i].root.EnableInClassList("party-fallen", !member.Alive);
            }
            PartyMember active = Game.Party.Active;
            float ratio = active.Health / Mathf.Max(active.Stats.MaxHealth, 1f);
            vitalsBar.Set(ratio, dt);
            vitalsBar.SetColor(ratio < 0.28f ? new Color(0.94f, 0.36f, 0.32f) : new Color(0.58f, 0.87f, 0.45f));
            vitalsText.text = "Lv. " + active.Save.level + "    " + UiKit.Number(active.Health) + " / " + UiKit.Number(active.Stats.MaxHealth);
        }

        private void UpdateAbilities()
        {
            PartyMember member = Game.Party.Active;
            Color color = ElementPalette.Of(member.Data.Element);
            if (iconElement != member.Data.Element)
            {
                iconElement = member.Data.Element;
                string key = iconElement.ToString().ToLowerInvariant();
                UiKit.SetImage(skillIcon, "skill_" + key);
                UiKit.SetImage(ultimateIcon, "element_" + key);
            }
            bool pad = Game.Controls.UsingGamepad;
            skillKey.text = pad ? "RB" : "E";
            ultimateKey.text = pad ? "RT" : "Q";
            promptKey.text = finisherKey.text = pad ? "LT" : "F";

            bool skillReady = member.SkillReady;
            skillRing.Set(skillReady ? 1f : 1f - member.SkillTimer / Mathf.Max(member.Stats.SkillCooldown, 0.1f), skillReady ? color : new Color(1f, 1f, 1f, 0.55f));
            skillTime.text = skillReady ? string.Empty : member.SkillTimer.ToString("0.0");
            skillIcon.style.opacity = skillReady ? 1f : 0.35f;

            bool ultimateReady = member.UltimateReady;
            float energy = member.Energy / Mathf.Max(member.Stats.EnergyCost, 1f);
            ultimateRing.Set(energy, ultimateReady ? color : color * 0.75f);
            ultimateTime.text = member.UltimateTimer > 0f ? member.UltimateTimer.ToString("0.0") : string.Empty;
            ultimateIcon.style.opacity = ultimateReady ? 1f : 0.35f;
            float pulse = ultimateReady ? 1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.025f : 1f;
            ultimateRing.parent.style.scale = new Scale(new Vector3(pulse, pulse, 1f));
        }

        private void UpdateStyle(float dt)
        {
            StyleMeter style = Game.Style;
            bool show = style.Active && (style.Hits > 1 || style.Points > 20f);
            styleRoot.style.opacity = show ? 1f : 0f;
            styleRoot.style.translate = new Translate(show ? 0f : 40f, 0f);
            if (!show)
            {
                lastRank = -1;
                return;
            }
            int rank = style.Rank;
            if (rank != lastRank)
            {
                if (rank > lastRank && lastRank >= 0) Game.Audio.PlayInterface("rank_up", 0.4f, 0.9f + rank * 0.06f);
                lastRank = rank;
                rankPulse = 1f;
                styleRank.text = StyleMeter.Ranks[rank];
                styleTitle.text = StyleMeter.Titles[rank];
                styleRank.style.color = RankColor(rank);
            }
            rankPulse = Mathf.MoveTowards(rankPulse, 0f, dt * 4f);
            float scale = 1f + rankPulse * rankPulse * 0.55f;
            styleRank.style.scale = new Scale(new Vector3(scale, scale, 1f));
            styleBar.Set(style.RankProgress, dt);
            styleHits.text = style.Hits + " HIT";
            styleAction.text = style.LastAction;
        }

        private static Color RankColor(int rank)
        {
            switch (rank)
            {
                case 0: return new Color(0.78f, 0.82f, 0.90f);
                case 1: return new Color(0.62f, 0.86f, 1f);
                case 2: return new Color(0.52f, 0.95f, 0.78f);
                case 3: return new Color(1f, 0.90f, 0.48f);
                case 4: return new Color(1f, 0.68f, 0.32f);
                case 5: return new Color(1f, 0.44f, 0.36f);
                default: return new Color(0.92f, 0.52f, 1f);
            }
        }

        private void UpdateBoss(float dt)
        {
            Enemy boss = Game.Enemies.Boss;
            bool show = boss != null && boss.Aggro && boss.Alive;
            UiKit.Show(bossRoot, show);
            if (!show)
            {
                shownBoss = null;
                return;
            }
            if (boss != shownBoss)
            {
                shownBoss = boss;
                bossName.text = boss.Data.name + "    Lv. " + boss.Level;
                bossHealth.Snap(1f);
                bossBreak.Snap(1f);
            }
            bossHealth.Set(boss.Health / boss.MaxHealth, dt);
            bossBreak.Set(1f - boss.BreakValue / Mathf.Max(boss.Data.breakGauge, 1f), dt);
            bossBreak.SetColor(boss.Broken ? new Color(1f, 0.45f, 0.35f) : new Color(1f, 0.80f, 0.42f));
        }

        private void UpdatePrompts()
        {
            Interactable current = Game.Interactions.Current;
            bool canFinish = Game.Player.FinisherTarget != null;
            UiKit.Show(finisher, canFinish);
            bool show = current != null && !canFinish;
            UiKit.Show(prompt, show);
            if (show) promptText.text = current.Prompt;
        }

        private bool Project(Vector3 point, out Vector2 panel)
        {
            Camera camera = Game.View.Camera;
            Vector3 local = camera.transform.InverseTransformPoint(point);
            panel = Vector2.zero;
            if (local.z < 0.2f || root.panel == null) return false;
            panel = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, point, camera);
            return true;
        }

        private void UpdateEnemyBars(float dt)
        {
            int used = 0;
            Vector3 eye = Game.View.transform.position;
            foreach (Enemy enemy in Game.Enemies.Active)
            {
                if (!enemy.Alive || !enemy.Aggro || enemy.Data.boss) continue;
                if ((enemy.transform.position - eye).sqrMagnitude > 900f) continue;
                if (!Project(enemy.transform.position + Vector3.up * (enemy.BodyHeight + 0.45f), out Vector2 panel)) continue;
                if (used >= enemyBars.Count) enemyBars.Add(CreateEnemyBar());
                EnemyBar bar = enemyBars[used++];
                UiKit.Show(bar.root, true);
                if (bar.enemy != enemy)
                {
                    bar.enemy = enemy;
                    bar.health.Snap(enemy.Health / enemy.MaxHealth);
                    bar.level.text = "Lv. " + enemy.Level;
                }
                bar.health.Set(enemy.Health / enemy.MaxHealth, dt);
                bar.stagger.Set(1f - enemy.BreakValue / Mathf.Max(enemy.Data.breakGauge, 1f), dt);
                bar.root.style.translate = new Translate(panel.x - 56f, panel.y - 26f);
            }
            for (int i = used; i < enemyBars.Count; i++)
            {
                UiKit.Show(enemyBars[i].root, false);
                enemyBars[i].enemy = null;
            }
        }

        private EnemyBar CreateEnemyBar()
        {
            EnemyBar bar = new EnemyBar { root = UiKit.Box(world, "enemy-bar") };
            bar.level = UiKit.Text(bar.root, string.Empty, "enemy-level shadow-text");
            bar.health = new HealthBar("enemy-hp", new Color(0.92f, 0.33f, 0.31f));
            bar.root.Add(bar.health);
            bar.stagger = new HealthBar("enemy-break", new Color(1f, 0.82f, 0.45f));
            bar.root.Add(bar.stagger);
            return bar;
        }

        private void UpdateWorldMarks(float dt)
        {
            Enemy target = Game.Player.LockTarget;
            Vector2 panel;
            bool showLock = target != null && Project(target.Center, out panel);
            UiKit.Show(lockMark, showLock);
            if (showLock)
            {
                Project(target.Center, out panel);
                lockMark.style.translate = new Translate(panel.x, panel.y);
            }

            Vector3? goal = Game.Quests.MarkerPosition;
            bool showQuest = goal.HasValue && !Game.Enemies.InCombat && Project(goal.Value, out panel);
            UiKit.Show(questMark, showQuest);
            UiKit.Show(questDistance, showQuest);
            if (showQuest)
            {
                Project(goal.Value, out panel);
                Rect area = root.contentRect;
                panel.x = Mathf.Clamp(panel.x, 60f, Mathf.Max(area.width - 60f, 60f));
                panel.y = Mathf.Clamp(panel.y, 60f, Mathf.Max(area.height - 90f, 60f));
                questMark.style.translate = new Translate(panel.x, panel.y);
                questDistance.text = Mathf.RoundToInt(MathUtil.FlatDistance(goal.Value, Game.Player.transform.position)) + " m";
                questDistance.style.translate = new Translate(panel.x - 24f, panel.y + 24f);
            }

            float amount = Game.Player.Stamina / PlayerController.MaxStamina;
            staminaAlpha = Mathf.MoveTowards(staminaAlpha, amount < 0.995f ? 1f : 0f, dt * 3.4f);
            bool showStamina = staminaAlpha > 0.01f && Project(Game.Player.transform.position + Vector3.up * 1.25f + Game.View.PlanarRight * 0.75f, out panel);
            UiKit.Show(stamina, showStamina);
            if (!showStamina) return;
            Project(Game.Player.transform.position + Vector3.up * 1.25f + Game.View.PlanarRight * 0.75f, out panel);
            stamina.style.opacity = staminaAlpha;
            stamina.style.translate = new Translate(panel.x - 37f, panel.y - 37f);
            staminaRing.Set(amount, amount < 0.25f ? new Color(1f, 0.38f, 0.30f) : new Color(1f, 0.86f, 0.38f));
        }

        // ------------------------------------------------------------------ angka kerusakan

        private void ShowDamage(DamageText data)
        {
            if (!Game.Graphics.Settings.damageNumbers) return;
            bool heal = data.Label == "heal";
            string text = data.Amount > 0f ? UiKit.Number(data.Amount) : string.Empty;
            Color color = ElementPalette.Of(data.Element);
            float size = data.Critical ? 46f : 31f;
            if (heal)
            {
                text = "+" + text;
                color = new Color(0.56f, 1f, 0.58f);
                size = 30f;
            }
            else if (data.OnPlayer)
            {
                color = new Color(1f, 0.42f, 0.38f);
                size = 34f;
            }
            if (text.Length > 0) Spawn(text, data.Position, color, size, data.Critical ? 0.95f : 0.75f);
            if (string.IsNullOrEmpty(data.Label) || heal) return;
            bool special = data.Amount <= 0f;
            Spawn(data.Label, data.Position + Vector3.up * 0.55f, special ? new Color(1f, 0.90f, 0.56f) : color, special ? 44f : 27f, special ? 1.1f : 0.9f);
        }

        private void Spawn(string text, Vector3 position, Color color, float size, float life)
        {
            Floating item = floats.Find(candidate => !candidate.active);
            if (item == null)
            {
                item = new Floating { label = UiKit.Text(world, string.Empty, "damage") };
                floats.Add(item);
            }
            item.active = true;
            item.position = position;
            item.age = 0f;
            item.life = life;
            item.size = size;
            item.drift = new Vector2(Random.Range(-46f, 46f), Random.Range(-96f, -64f));
            item.label.text = text;
            item.label.style.color = color;
            item.label.style.fontSize = size;
            UiKit.Show(item.label, true);
        }

        private void UpdateFloats(float dt)
        {
            foreach (Floating item in floats)
            {
                if (!item.active) continue;
                item.age += dt;
                float t = item.age / item.life;
                if (t >= 1f || !Project(item.position, out Vector2 panel))
                {
                    item.active = false;
                    UiKit.Show(item.label, false);
                    continue;
                }
                float rise = MathUtil.EaseOut(t);
                float pop = item.age < 0.13f ? Mathf.Lerp(1.75f, 1f, item.age / 0.13f) : 1f;
                item.label.style.opacity = 1f - Mathf.Clamp01((t - 0.62f) / 0.38f);
                item.label.style.scale = new Scale(new Vector3(pop, pop, 1f));
                float half = item.label.resolvedStyle.width * 0.5f;
                if (float.IsNaN(half)) half = 0f;
                item.label.style.translate = new Translate(panel.x - half + item.drift.x * rise, panel.y - item.size * 0.6f + item.drift.y * rise);
            }
        }
    }
}

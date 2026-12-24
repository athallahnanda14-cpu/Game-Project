using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumenfall
{
    /// <summary>Layar Panggilan Bintang: banner, pity, rincian peluang, dan riwayat.</summary>
    public sealed class GachaScreen : UiScreen
    {
        private VisualElement art;
        private VisualElement bottom;
        private VisualElement popup;
        private int selected;

        public override string Music => "music_gacha";

        public GachaScreen(int banner = 0)
        {
            selected = banner;
        }

        private BannerData Banner => Game.Database.Banners[selected];

        public override void Build(VisualElement parent)
        {
            Root = UiKit.Solid(parent, "screen");
            Refresh();
        }

        private void Refresh()
        {
            Root.Clear();
            Header("Panggilan Bintang", true);
            art = UiKit.Box(Root, "gacha-art");
            bottom = UiKit.Box(Root, "gacha-bottom");
            BuildArt();
            BuildBottom();
        }

        private void BuildArt()
        {
            BannerData banner = Banner;
            Color tint = banner.Color;
            art.style.backgroundColor = new Color(tint.r * 0.34f, tint.g * 0.34f, tint.b * 0.42f, 1f);
            UiKit.Image(art, "banner_" + banner.id, "layer").style.unityBackgroundImageTintColor = new Color(1f, 1f, 1f, 0.92f);
            string hero = banner.featuredFive != null && banner.featuredFive.Length > 0 ? banner.featuredFive[0] : banner.standardFive[0];
            if (banner.IsWeaponBanner)
            {
                VisualElement weapon = UiKit.Image(art, "weapon_" + Game.Database.Weapon(hero).model, "gacha-splash");
                weapon.style.top = 60f;
                weapon.style.bottom = 60f;
            }
            else
            {
                UiKit.Image(art, "splash_" + hero, "gacha-splash");
            }

            VisualElement info = UiKit.Box(art, "gacha-info");
            UiKit.Text(info, banner.subtitle, "gacha-sub");
            UiKit.Title(info, banner.name, "gacha-name");
            UiKit.Text(info, banner.description, "gacha-desc").style.marginTop = 12f;
            if (banner.featuredFour != null && banner.featuredFour.Length > 0)
            {
                UiKit.Text(info, "Peluang meningkat", "small gold").style.marginTop = 18f;
                VisualElement row = UiKit.Box(info, "row");
                foreach (string item in banner.featuredFive) MiniCard(row, item);
                foreach (string item in banner.featuredFour) MiniCard(row, item);
            }

            PitySave pity = Game.Gacha.Pity(banner);
            VisualElement box = UiKit.Box(info, "gacha-pity");
            int toFive = banner.hardPity - pity.sinceFive;
            UiKit.Text(box, "Jaminan bintang 5 dalam " + toFive + " panggilan", "bold");
            UiKit.Text(box, "Jaminan bintang 4 dalam " + Mathf.Max(1, banner.pityFour - pity.sinceFour) + " panggilan", "small");
            if (!banner.IsStandard) UiKit.Text(box, pity.guaranteedFive ? "Bintang 5 berikutnya pasti yang ditampilkan" : "Bintang 5 berikutnya: " + UiKit.Percent(banner.featuredShare) + " yang ditampilkan", "small gold");
            UiKit.Text(box, "Peluang saat ini: " + UiKit.Percent(GachaSystem.FiveStarRate(banner, pity.sinceFive)), "small muted");
        }

        private static void MiniCard(VisualElement parent, string item)
        {
            Button card = UiKit.Card(parent, item, string.Empty, false, null);
            card.style.width = 104f;
            card.style.height = 136f;
            card.Q<Label>(className: "card-label").style.fontSize = 13f;
        }

        private void BuildBottom()
        {
            BannerData[] banners = Game.Database.Banners;
            for (int i = 0; i < banners.Length; i++)
            {
                int index = i;
                Button tab = UiKit.Button(bottom, banners[i].name, () =>
                {
                    selected = index;
                    Refresh();
                }, "btn btn-dark banner-tab");
                if (i == selected) tab.style.borderBottomColor = tab.style.borderTopColor = tab.style.borderLeftColor = tab.style.borderRightColor = new Color(1f, 0.88f, 0.56f);
            }
            UiKit.Box(bottom, "grow");
            UiKit.Button(bottom, "Rincian", ShowDetails, "btn btn-dark");
            UiKit.Button(bottom, "Riwayat", ShowHistory, "btn btn-dark");
            WishButton(1);
            WishButton(10);
        }

        private void WishButton(int count)
        {
            BannerData banner = Banner;
            int lumen = Game.Gacha.LumenNeeded(banner, count);
            string cost = lumen > 0 ? UiKit.Number(lumen) + " Lumen" : count + " " + (banner.ticket == "standard" ? "Benang Awal" : "Benang Takdir");
            Button button = UiKit.Button(bottom, "Panggil " + count + "x\n" + cost, () => Wish(count), "btn wish-button");
            button.SetEnabled(Game.Gacha.CanWish(banner, count));
        }

        private void Wish(int count)
        {
            // Tombol ini masih tersorot di bawah animasi, jadi menekan Spasi atau A berarti melanjutkan, bukan memanggil lagi.
            if (active != null)
            {
                active.Next();
                return;
            }
            List<WishResult> results = Game.Gacha.Wish(Banner, count);
            if (results.Count == 0) return;
            foreach (WishResult result in results)
            {
                if (!result.IsCharacter || !result.IsNew) continue;
                Game.Party.Rebuild();
                break;
            }
            Game.Party.RefreshStats();
            GameEvents.RaiseInventoryChanged();
            GameEvents.RaisePerformed("wish");
            Game.SaveNow();
            GachaReveal reveal = new GachaReveal(results, Refresh);
            Root.Add(reveal.Root);
            active = reveal;
        }

        private GachaReveal active;

        public override void Tick(float deltaTime)
        {
            if (active == null) return;
            active.Tick(deltaTime);
            if (active.Done) active = null;
        }

        public override bool Back()
        {
            if (active != null)
            {
                active.Skip();
                return true;
            }
            if (popup == null) return false;
            ClosePopup();
            return true;
        }

        private void ClosePopup()
        {
            popup?.RemoveFromHierarchy();
            popup = null;
        }

        private ScrollView Popup(string title)
        {
            ClosePopup();
            popup = UiKit.Solid(Root, "screen center");
            VisualElement panel = UiKit.Solid(popup, "panel");
            panel.style.width = 1080f;
            panel.style.height = 800f;
            VisualElement row = UiKit.Box(panel, "row");
            UiKit.Title(row, title, "heading grow");
            UiKit.Button(row, "\u2715", ClosePopup, "btn-round");
            UiKit.Box(panel, "divider");
            return UiKit.Scroll(panel);
        }

        private void ShowDetails()
        {
            BannerData banner = Banner;
            ScrollView body = Popup("Rincian Peluang");
            string rules = "Peluang dasar bintang 5 adalah " + UiKit.Percent(banner.baseRateFive) + ". Mulai panggilan ke-" + banner.softPity
                + " peluangnya naik setiap kali, dan panggilan ke-" + banner.hardPity + " pasti menghasilkan bintang 5.\n\nPeluang dasar bintang 4 adalah "
                + UiKit.Percent(banner.baseRateFour) + ", dengan jaminan minimal satu dalam " + banner.pityFour + " panggilan.";
            if (!banner.IsStandard)
            {
                rules += "\n\nKetika mendapat bintang 5, peluang " + UiKit.Percent(banner.featuredShare)
                    + " adalah item yang ditampilkan. Bila bukan, bintang 5 berikutnya pasti item yang ditampilkan. Jaminan ini terbawa ke banner sejenis.";
            }
            rules += "\n\nSemua mata uang didapat dari bermain. Permainan ini tidak memiliki pembelian dengan uang sungguhan.";
            UiKit.Text(body, rules, "wrap-text");
            Pool(body, "Bintang 5", banner.featuredFive, banner.standardFive);
            Pool(body, "Bintang 4", banner.featuredFour, banner.standardFour);
            Pool(body, "Bintang 3", null, banner.standardThree);
        }

        private static void Pool(VisualElement body, string title, string[] featured, string[] standard)
        {
            UiKit.Text(body, title, "gold bold").style.marginTop = 18f;
            List<string> names = new List<string>();
            if (featured != null)
            {
                foreach (string item in featured) names.Add(Game.Database.DisplayName(item) + " (ditampilkan)");
            }
            if (standard != null)
            {
                foreach (string item in standard) names.Add(Game.Database.DisplayName(item));
            }
            UiKit.Text(body, string.Join(", ", names), "wrap-text small");
        }

        private void ShowHistory()
        {
            ScrollView body = Popup("Riwayat Panggilan");
            List<WishRecord> history = Game.Save.Data.history;
            if (history.Count == 0)
            {
                UiKit.Text(body, "Belum ada panggilan.", "muted");
                return;
            }
            for (int i = 0; i < history.Count; i++)
            {
                WishRecord record = history[i];
                VisualElement row = UiKit.Box(body, i % 2 == 0 ? "stat-row stat-row-alt" : "stat-row");
                Label name = UiKit.Text(row, Game.Database.DisplayName(record.item), "stat-name");
                name.style.color = UiKit.RarityColor(record.rarity);
                UiKit.Text(row, UiKit.Stars(record.rarity), "gold small").style.width = 110f;
                UiKit.Text(row, "pity " + record.pity, "small muted").style.width = 100f;
                UiKit.Text(row, record.banner, "small").style.width = 260f;
                UiKit.Text(row, record.time, "small muted").style.width = 170f;
            }
        }
    }

    /// <summary>Animasi pengungkapan: bintang jatuh, satu per satu, lalu ringkasan.</summary>
    public sealed class GachaReveal
    {
        private enum Phase
        {
            Meteor,
            Item,
            Summary
        }

        private readonly List<WishResult> results;
        private readonly System.Action closed;
        private readonly VisualElement content;
        private readonly MeteorElement meteor;
        private Phase phase = Phase.Meteor;
        private float age;
        private int index = -1;
        private VisualElement image;
        private VisualElement nameBlock;
        private RaysElement rays;
        private readonly int bestRarity;

        private static Game Game => Game.Instance;

        public VisualElement Root { get; }
        public bool Done { get; private set; }

        public GachaReveal(List<WishResult> wishes, System.Action onClosed)
        {
            results = wishes;
            closed = onClosed;
            foreach (WishResult result in results) bestRarity = Mathf.Max(bestRarity, result.Rarity);
            Root = UiKit.Solid(null, "reveal");
            content = UiKit.Box(Root, "layer");
            meteor = new MeteorElement(UiKit.RarityColor(bestRarity), results.Count);
            content.Add(meteor);
            Button skip = UiKit.Button(Root, "Lewati", Skip, "btn btn-dark");
            skip.style.position = Position.Absolute;
            skip.style.right = 40f;
            skip.style.top = 30f;
            Root.RegisterCallback<ClickEvent>(evt =>
            {
                if (evt.target is Button) return;
                Next();
            });
            Game.Audio.Duck(0.7f, 4f);
            Game.Audio.PlayInterface("gacha_meteor", 1f);
        }

        public void Tick(float deltaTime)
        {
            age += deltaTime;
            switch (phase)
            {
                case Phase.Meteor:
                    meteor.Progress = age / 2.5f;
                    if (age >= 2.5f) ShowItem(0);
                    break;
                case Phase.Item:
                    AnimateItem();
                    break;
            }
        }

        /// <summary>Maju ke hadiah berikutnya, ke ringkasan, atau menutup animasinya.</summary>
        public void Next()
        {
            if (age < 0.25f) return;
            switch (phase)
            {
                case Phase.Meteor: ShowItem(0); break;
                case Phase.Item: ShowItem(index + 1); break;
                default: Finish(); break;
            }
        }

        public void Skip()
        {
            if (phase == Phase.Summary)
            {
                Finish();
                return;
            }
            for (int i = index + 1; i < results.Count; i++)
            {
                if (results[i].Rarity < 5) continue;
                ShowItem(i);
                return;
            }
            ShowSummary();
        }

        private void ShowItem(int next)
        {
            if (next >= results.Count)
            {
                ShowSummary();
                return;
            }
            index = next;
            phase = Phase.Item;
            age = 0f;
            content.Clear();
            WishResult result = results[index];
            Color color = UiKit.RarityColor(result.Rarity);
            rays = new RaysElement(color, result.Rarity);
            content.Add(rays);
            CharacterData character = Game.Database.Character(result.Item);
            WeaponData weapon = Game.Database.Weapon(result.Item);
            image = UiKit.Image(content, character != null ? "splash_" + result.Item : "weapon_" + (weapon != null ? weapon.model : string.Empty), "reveal-splash");
            if (character == null)
            {
                image.style.left = image.style.right = Length.Percent(30f);
                image.style.top = image.style.bottom = Length.Percent(12f);
            }
            nameBlock = UiKit.Box(content, "reveal-name");
            Label stars = UiKit.Text(nameBlock, UiKit.Stars(result.Rarity), "gold");
            stars.style.fontSize = 44f;
            UiKit.Title(nameBlock, Game.Database.DisplayName(result.Item), "gacha-name");
            UiKit.Text(nameBlock, character != null ? character.title : "Senjata", "gacha-sub");
            UiKit.Text(nameBlock, result.IsNew ? "BARU!   " + result.Note : result.Note, "bold");
            Game.Audio.PlayInterface("gacha_reveal" + Mathf.Clamp(result.Rarity, 3, 5), 0.95f);
        }

        private void AnimateItem()
        {
            float t = MathUtil.EaseOut(age / 0.55f);
            float rarity = results[index].Rarity;
            float scale = Mathf.Lerp(1.35f, 1f, t) + Mathf.Sin(age * 0.8f) * 0.006f;
            image.style.opacity = Mathf.Clamp01(age / 0.25f);
            image.style.scale = new Scale(new Vector3(scale, scale, 1f));
            float white = Mathf.Clamp01(1f - age / (rarity >= 5f ? 0.55f : 0.3f));
            image.style.unityBackgroundImageTintColor = Color.Lerp(Color.white, new Color(1f, 1f, 1f, 0.2f), white * 0.6f);
            nameBlock.style.opacity = Mathf.Clamp01((age - 0.35f) / 0.3f);
            nameBlock.style.translate = new Translate(Mathf.Lerp(-60f, 0f, MathUtil.EaseOut((age - 0.35f) / 0.4f)), 0f);
            rays.Phase = age;
        }

        private void ShowSummary()
        {
            phase = Phase.Summary;
            age = 0f;
            content.Clear();
            content.Add(new MeteorElement(UiKit.RarityColor(bestRarity), 0));
            List<WishResult> sorted = new List<WishResult>(results);
            sorted.Sort((a, b) => b.Rarity.CompareTo(a.Rarity));
            VisualElement row = UiKit.Box(content, "reveal-cards");
            for (int i = 0; i < sorted.Count; i++)
            {
                WishResult result = sorted[i];
                Color color = UiKit.RarityColor(result.Rarity);
                VisualElement card = UiKit.Box(row, "reveal-card");
                UiKit.Tint(card, new Color(color.r * 0.16f, color.g * 0.16f, color.b * 0.24f, 0.96f), new Color(color.r * 0.72f, color.g * 0.66f, color.b * 0.74f, 0.96f));
                card.style.borderTopColor = card.style.borderBottomColor = card.style.borderLeftColor = card.style.borderRightColor = color;
                CharacterData character = Game.Database.Character(result.Item);
                WeaponData weapon = Game.Database.Weapon(result.Item);
                // Gambar senjata miring, jadi diputar tegak agar pas di kartu yang tinggi dan ramping.
                string look = "reveal-card-weapon";
                if (character != null) look = "reveal-card-image";
                else if (weapon != null && weapon.Kind == WeaponKind.Tome) look = "reveal-card-tome";
                else if (weapon != null && weapon.model.Contains("Scythe")) look = "reveal-card-scythe";
                UiKit.Image(card, character != null ? "splash_" + result.Item : "weapon_" + (weapon != null ? weapon.model : string.Empty), look);
                UiKit.Text(card, Game.Database.DisplayName(result.Item), "reveal-card-name shadow-text");
                Label stars = UiKit.Text(card, UiKit.Stars(result.Rarity), "card-stars");
                stars.style.bottom = 62f;
                if (result.IsNew) UiKit.Text(card, "BARU", "card-badge").style.right = 44f;
                card.style.opacity = 0f;
                card.style.translate = new Translate(0f, 60f);
                int delay = 60 + i * 60;
                card.schedule.Execute(() =>
                {
                    card.style.transitionProperty = new List<StylePropertyName> { new StylePropertyName("opacity"), new StylePropertyName("translate") };
                    card.style.transitionDuration = new List<TimeValue> { new TimeValue(0.3f), new TimeValue(0.3f) };
                    card.style.opacity = 1f;
                    card.style.translate = new Translate(0f, 0f);
                }).StartingIn(delay);
            }
            Label note = UiKit.Text(content, "Klik di mana saja untuk menutup", "shadow-text");
            note.style.position = Position.Absolute;
            note.style.bottom = 50f;
            note.style.left = 0f;
            note.style.right = 0f;
            note.style.unityTextAlign = TextAnchor.MiddleCenter;
            Game.Audio.PlayInterface("gacha_summary", 0.8f);
        }

        private void Finish()
        {
            Done = true;
            Root.RemoveFromHierarchy();
            closed?.Invoke();
        }
    }

    /// <summary>Langit malam dengan bintang jatuh yang warnanya menandakan hadiah terbaik.</summary>
    public sealed class MeteorElement : VisualElement
    {
        /// <summary>Perkiraan warna langit di belakang pijar bintang jatuh.</summary>
        private static readonly Color Night = new Color(0.075f, 0.075f, 0.25f);

        private readonly Color color;
        private readonly int count;
        private readonly Haze[] hazes = new Haze[3];
        private readonly Vector3[] stars = new Vector3[150];
        private float progress;

        /// <summary>Tanpa bintang jatuh (streaks = 0) elemen ini menjadi latar langit yang diam.</summary>
        public MeteorElement(Color tint, int streaks)
        {
            color = tint;
            count = Mathf.Clamp(streaks, 0, 10);
            pickingMode = PickingMode.Ignore;
            AddToClassList("layer");
            System.Random random = new System.Random(77);
            for (int i = 0; i < stars.Length; i++) stars[i] = new Vector3((float)random.NextDouble(), Mathf.Pow((float)random.NextDouble(), 1.25f), (float)random.NextDouble());
            generateVisualContent += Draw;
        }

        public float Progress
        {
            set
            {
                progress = value;
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            Rect rect = contentRect;
            if (rect.width < 2f) return;
            float reveal = count == 0 ? 1f : MathUtil.EaseInOut((progress - 0.35f) / 0.2f);
            Color tint = Color.Lerp(new Color(0.62f, 0.80f, 1f), color, reveal);

            hazes[0] = new Haze(new Vector2(0.22f, 0.30f), new Vector2(0.62f, 0.80f), new Color(0.32f, 0.24f, 0.78f, 0.36f));
            hazes[1] = new Haze(new Vector2(0.80f, 0.22f), new Vector2(0.60f, 0.76f), new Color(0.10f, 0.42f, 0.78f, 0.32f));
            hazes[2] = new Haze(new Vector2(0.58f, 1.02f), new Vector2(0.95f, 0.80f), SoftShapes.Fade(tint, 0.42f + reveal * 0.24f));
            Color horizon = Color.Lerp(new Color(0.12f, 0.14f, 0.36f), tint, 0.18f + reveal * 0.16f);
            SoftShapes.Backdrop(context, rect, new Color(0.015f, 0.022f, 0.085f), new Color(0.050f, 0.065f, 0.20f), horizon, hazes);
            Vector2 size = rect.size;

            for (int i = 0; i < stars.Length; i++)
            {
                Vector2 point = new Vector2(stars[i].x * size.x, stars[i].y * size.y);
                float twinkle = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(progress * 6f + i * 1.7f));
                Color light = Color.Lerp(new Color(0.72f, 0.84f, 1f), new Color(1f, 0.93f, 0.80f), stars[i].z);
                light.a = twinkle;
                if (i % 9 == 0) SoftShapes.Spark(context, point, 13f + stars[i].z * 15f, light);
                else SoftShapes.Glow(context, point, Vector2.one * (4.2f + stars[i].z * 5.4f), light, 8);
            }

            // Semua pijar digambar lebih dulu supaya tidak meredupkan ekor bintang di sebelahnya.
            for (int i = count - 1; i >= 0; i--)
            {
                if (Falling(size, i, out Vector2 head, out _)) SoftShapes.Glow(context, head, Vector2.one * (170f * Girth(i)), SoftShapes.Fade(tint, 0.90f), 40, Night);
            }
            Color pale = Color.Lerp(tint, Color.white, 0.55f);
            for (int i = count - 1; i >= 0; i--)
            {
                if (!Falling(size, i, out Vector2 head, out Vector2 tail)) continue;
                float girth = Girth(i);
                SoftShapes.Beam(context, tail, head, 3f * girth, 40f * girth, SoftShapes.Fade(tint, 0f), SoftShapes.Fade(tint, 0.62f));
                SoftShapes.Beam(context, Vector2.Lerp(tail, head, 0.25f), head, 1f, 13f * girth, SoftShapes.Fade(pale, 0f), pale);
                SoftShapes.Glow(context, head, Vector2.one * (52f * girth), Color.white, 24);
                if (i == 0) SoftShapes.Spark(context, head, 120f, new Color(1f, 1f, 1f, 0.75f));
            }

            float flash = count == 0 ? 0f : Mathf.Clamp01((progress - 0.70f) / 0.30f);
            if (flash <= 0f) return;
            Vector2 center = new Vector2(size.x * 0.62f, size.y * 0.78f);
            float radius = size.x * (0.10f + 2.1f * flash * flash);
            SoftShapes.Glow(context, center, Vector2.one * (radius * 1.7f), SoftShapes.Fade(tint, 0.95f), 64);
            SoftShapes.Glow(context, center, Vector2.one * (radius * 1.25f), new Color(1f, 1f, 1f, Mathf.Clamp01(flash * 1.6f)), 64);
            SoftShapes.Veil(context, rect, new Color(1f, 1f, 1f, Mathf.Clamp01((flash - 0.45f) / 0.5f)));
        }

        private static float Girth(int index)
        {
            return index == 0 ? 1f : 0.42f;
        }

        /// <summary>Letak kepala dan ekor sebuah bintang jatuh; salah bila belum muncul atau sudah mendarat.</summary>
        private bool Falling(Vector2 size, int index, out Vector2 head, out Vector2 tail)
        {
            float t = Mathf.Clamp01((progress - 0.08f - index * 0.028f) / 0.62f);
            float ease = t * t;
            Vector2 from = new Vector2(size.x * (0.10f + index * 0.045f), -40f - index * 18f);
            Vector2 to = new Vector2(size.x * (0.62f + index * 0.02f), size.y * (0.78f - index * 0.012f));
            head = Vector2.Lerp(from, to, ease);
            tail = Vector2.Lerp(from, to, Mathf.Max(0f, ease - 0.24f - ease * 0.14f));
            return t > 0f && t < 1f;
        }
    }

    /// <summary>Cahaya dan berkas yang berputar di belakang hadiah; makin langka makin meriah.</summary>
    public sealed class RaysElement : VisualElement
    {
        private readonly Color color;
        private readonly int rarity;
        private readonly Haze[] hazes = new Haze[1];
        private float phase;

        public RaysElement(Color tint, int stars)
        {
            color = tint;
            rarity = stars;
            pickingMode = PickingMode.Ignore;
            AddToClassList("layer");
            generateVisualContent += Draw;
        }

        public float Phase
        {
            set
            {
                phase = value;
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            Rect rect = contentRect;
            if (rect.width < 2f) return;
            Vector2 size = rect.size;
            Vector2 center = rect.center;
            Color deep = new Color(color.r * 0.10f, color.g * 0.10f, color.b * 0.18f, 1f);
            float open = MathUtil.EaseOut(phase / 0.6f);
            hazes[0] = new Haze(new Vector2(0.5f, 0.5f), new Vector2(0.88f, 1.20f) * open, SoftShapes.Fade(color, 0.80f));
            SoftShapes.Backdrop(context, rect, deep, Color.Lerp(deep, color, 0.10f), Color.Lerp(deep, color, 0.26f), hazes);

            int count = rarity >= 5 ? 26 : rarity == 4 ? 20 : 14;
            float length = size.x * 0.74f * open;
            for (int i = 0; i < count; i++)
            {
                bool wide = i % 2 == 0;
                float angle = (i * 360f / count + phase * (wide ? 7f : -5f)) * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Color light = Color.Lerp(color, Color.white, 0.35f);
                float strength = (wide ? 0.34f : 0.22f) * (0.75f + 0.25f * Mathf.Sin(phase * 1.7f + i * 2.1f));
                SoftShapes.Beam(context, center + direction * 40f, center + direction * (length * (wide ? 1f : 0.82f)), 8f, wide ? 118f : 66f, SoftShapes.Fade(light, strength), SoftShapes.Fade(light, 0f));
            }

            // Cincin cahaya yang melebar sesaat setelah hadiah muncul.
            float ring = phase / (rarity >= 5 ? 1.1f : 0.8f);
            if (ring < 1f)
            {
                float radius = Mathf.Lerp(60f, size.x * 0.62f, MathUtil.EaseOut(ring));
                Ring(context, center, radius, 26f + 40f * ring, SoftShapes.Fade(Color.Lerp(color, Color.white, 0.6f), 1f - ring));
                if (rarity >= 5) Ring(context, center, radius * 0.72f, 18f + 26f * ring, SoftShapes.Fade(Color.white, 0.8f * (1f - ring)));
            }

            int sparks = rarity >= 5 ? 60 : rarity == 4 ? 40 : 26;
            for (int i = 0; i < sparks; i++)
            {
                float t = Mathf.Repeat(phase * 0.20f + i * 0.137f, 1f);
                float angle = i * 2.399f;
                Vector2 point = center + new Vector2(Mathf.Cos(angle) * size.x * 0.46f, Mathf.Sin(angle) * size.y * 0.46f) * (0.32f + t * 0.80f) + Vector2.down * (t * 40f);
                Color light = Color.Lerp(color, new Color(1f, 0.97f, 0.88f), 0.7f);
                light.a = Mathf.Sin(t * Mathf.PI) * 0.95f;
                if (i % 3 == 0) SoftShapes.Spark(context, point, 12f + i % 5 * 5f, light);
                else SoftShapes.Glow(context, point, Vector2.one * (7f + i % 4 * 3f), light, 10);
            }
        }

        private static void Ring(MeshGenerationContext context, Vector2 center, float radius, float width, Color tint)
        {
            const int Segments = 48;
            for (int i = 0; i < Segments; i++)
            {
                float a = i * Mathf.PI * 2f / Segments;
                float b = (i + 1) * Mathf.PI * 2f / Segments;
                Vector2 from = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                Vector2 to = center + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * radius;
                SoftShapes.Beam(context, from, to, width * 0.5f, width * 0.5f, tint, tint);
            }
        }
    }
}

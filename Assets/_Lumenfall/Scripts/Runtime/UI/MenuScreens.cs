using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumenfall
{
    /// <summary>Layar judul dengan pemandangan dunia sebagai latar.</summary>
    public sealed class TitleScreen : UiScreen
    {
        private GameObject focus;
        private float angle = 200f;

        public override bool PausesWorld => false;

        public override void Build(VisualElement parent)
        {
            Root = UiKit.Box(parent, "layer center");
            VisualElement shade = UiKit.Box(Root, "layer");
            shade.style.backgroundColor = new Color(0.02f, 0.03f, 0.10f, 0.12f);
            VisualElement column = UiKit.Box(Root, "column center");
            // Tiap huruf diletakkan sendiri agar jaraknya rata; pasangan seperti "FA" biasanya dirapatkan fon.
            VisualElement logo = UiKit.Box(column, "row");
            foreach (char letter in "LUMENFALL") UiKit.Title(logo, letter.ToString(), "title-logo title-letter");
            UiKit.Text(column, "KETIKA BINTANG TERAKHIR JATUH", "title-tagline");
            VisualElement menu = UiKit.Box(column, "title-menu");
            bool saved = Game.Save.Exists;
            if (saved) UiKit.Button(menu, "Lanjutkan Petualangan", () => Start(true), "btn title-button");
            Button fresh = null;
            bool confirmed = !saved;
            fresh = UiKit.Button(menu, saved ? "Petualangan Baru" : "Mulai Petualangan", () =>
            {
                if (confirmed)
                {
                    Start(false);
                    return;
                }
                confirmed = true;
                fresh.text = "Mulai dari awal? Klik lagi";
            }, saved ? "btn btn-dark title-button" : "btn title-button");
            UiKit.Button(menu, "Pengaturan", () => Game.Ui.Replace(new SettingsScreen(true)), "btn btn-dark title-button");
            UiKit.Button(menu, "Keluar", Quit, "btn btn-dark title-button");

            focus = new GameObject("Fokus Judul");
            float x = -70f;
            float z = -470f;
            focus.transform.position = new Vector3(x, Game.World.Height(x, z), z);
            Game.View.Orbit(focus.transform, angle, 46f, 15f);
            if (Game.Player.Visual != null) Game.Player.Visual.SetVisible(false);
        }

        private static void Start(bool continueSave)
        {
            Game.Ui.FadeThrough(() => Game.Begin(continueSave), 0.6f);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public override void Tick(float deltaTime)
        {
            angle += deltaTime * 2.4f;
            Game.View.RotateOrbit(deltaTime * 2.4f);
        }

        public override void Closed()
        {
            Game.View.StopOrbit();
            if (focus != null) Object.Destroy(focus);
        }
    }

    /// <summary>Menu utama di dalam permainan.</summary>
    public sealed class MenuScreen : UiScreen
    {
        public override void Build(VisualElement parent)
        {
            Root = UiKit.Solid(parent, "screen screen-clear");
            VisualElement side = UiKit.Solid(Root, "menu-side");
            SaveData save = Game.Save.Data;
            UiKit.Title(side, "Lumenfall", "title-text");
            UiKit.Text(side, "Tingkat Petualang " + save.adventureLevel + "   \u2022   " + PlayTime(save.playSeconds), "muted small");
            HealthBar progress = new HealthBar(string.Empty, new Color(0.95f, 0.80f, 0.48f));
            progress.style.marginTop = 10f;
            side.Add(progress);
            progress.Snap(save.adventureExperience / (float)Inventory.AdventureRequirement(save.adventureLevel));

            VisualElement grid = UiKit.Box(side, "menu-grid");
            Tile(grid, "icon_character", "Karakter", () => OpenCharacters());
            Tile(grid, "icon_bag", "Tas", () => Game.Ui.Replace(new InventoryScreen()));
            Tile(grid, "icon_wish", "Panggilan", () => Game.Ui.Replace(new GachaScreen()));
            Tile(grid, "icon_map", "Peta", () => Game.Ui.Replace(new MapScreen()));
            Tile(grid, "icon_quest", "Misi", () => Game.Ui.Replace(new QuestScreen()));
            Tile(grid, "icon_shop", "Penukaran", () => Game.Ui.Replace(new ShopScreen()));
            Tile(grid, "icon_controls", "Kendali", () => Game.Ui.Replace(new ControlsScreen()));
            Tile(grid, "icon_settings", "Pengaturan", () => Game.Ui.Replace(new SettingsScreen()));
            Tile(grid, "icon_save", "Simpan", SaveGame);

            VisualElement spacer = UiKit.Box(side, "grow");
            spacer.style.minHeight = 20f;
            UiKit.Button(side, "Kembali Bermain", () => Game.Ui.CloseScreen());
            UiKit.Button(side, "Kembali ke Layar Judul", ReturnToTitle, "btn btn-dark");
        }

        private static string PlayTime(float seconds)
        {
            int minutes = Mathf.FloorToInt(seconds / 60f);
            return minutes / 60 + " jam " + minutes % 60 + " menit";
        }

        private static void Tile(VisualElement parent, string icon, string label, System.Action action)
        {
            Button tile = UiKit.Button(parent, string.Empty, action, "menu-tile");
            UiKit.Image(tile, icon, "menu-tile-icon");
            UiKit.Text(tile, label);
        }

        private static void OpenCharacters()
        {
            if (Game.Enemies.InCombat)
            {
                GameEvents.ShowToast("Tidak bisa dibuka saat bertarung");
                Game.Ui.CloseScreen();
                return;
            }
            Game.Ui.CloseScreen();
            Game.Ui.OpenCharacters("stats");
        }

        private static void SaveGame()
        {
            Game.SaveNow();
            Game.Ui.CloseScreen();
            GameEvents.ShowToast("Kemajuan tersimpan");
        }

        private static void ReturnToTitle()
        {
            Game.SaveNow();
            Game.Ui.CloseScreen();
            Game.Ui.FadeThrough(() =>
            {
                Game.Enemies.Clear();
                Game.SetMode(GameMode.Title);
                Game.Ui.ShowTitle();
            }, 0.5f);
        }
    }

    /// <summary>Daftar tombol untuk keyboard dan gamepad.</summary>
    public sealed class ControlsScreen : UiScreen
    {
        private static readonly string[,] Rows =
        {
            { "Bergerak", "W A S D", "Stik kiri" },
            { "Kamera / zoom", "Mouse / roda", "Stik kanan" },
            { "Serangan beruntun", "Klik kiri", "X" },
            { "Serangan berat", "Tahan klik kiri", "Tahan X" },
            { "Peluncur, tebasan jatuh di udara", "R", "Y" },
            { "Ikut naik setelah peluncur", "Tahan R", "Tahan Y" },
            { "Parry, tahan untuk bertahan", "Klik kanan", "LB" },
            { "Elak, tahan untuk berlari", "Shift", "B" },
            { "Lompat, melayang, pijakan musuh", "Spasi", "A" },
            { "Skill elemen", "E", "RB" },
            { "Ultimate", "Q", "RT" },
            { "Kunci target", "Tab / klik tengah", "R3" },
            { "Interaksi, eksekusi", "F", "LT" },
            { "Ganti karakter", "1 2 3 4", "D-pad" },
            { "Peta / menu", "M / Esc", "Select / Start" },
            { "Panggilan / karakter / tas / misi", "V / C / B / J", "Lewat menu" },
            { "Memilih / kembali di menu", "Klik / Esc", "D-pad dan A / B" },
            { "Tampilkan kursor", "Tahan Alt", "-" }
        };

        public override void Build(VisualElement parent)
        {
            Root = UiKit.Solid(parent, "screen");
            Header("Kendali", false);
            ScrollView scroll = UiKit.Scroll(Root);
            scroll.style.paddingLeft = scroll.style.paddingRight = 200f;
            scroll.style.paddingTop = 26f;
            VisualElement head = UiKit.Box(scroll, "stat-row");
            UiKit.Text(head, "Aksi", "stat-name gold");
            Fixed(UiKit.Text(head, "Keyboard dan mouse", "gold"), 420f);
            Fixed(UiKit.Text(head, "Gamepad", "gold"), 260f);
            for (int i = 0; i < Rows.GetLength(0); i++)
            {
                VisualElement row = UiKit.Box(scroll, i % 2 == 0 ? "stat-row stat-row-alt" : "stat-row");
                UiKit.Text(row, Rows[i, 0], "stat-name");
                Fixed(UiKit.Text(row, Rows[i, 1], "bold"), 420f);
                Fixed(UiKit.Text(row, Rows[i, 2], "bold"), 260f);
            }
        }

        private static void Fixed(Label label, float width)
        {
            label.style.width = width;
        }
    }

    /// <summary>Daftar misi yang berjalan dan yang sudah selesai.</summary>
    public sealed class QuestScreen : UiScreen
    {
        public override void Build(VisualElement parent)
        {
            Root = UiKit.Solid(parent, "screen");
            Header("Misi", false);
            ScrollView scroll = UiKit.Scroll(Root);
            scroll.style.paddingLeft = scroll.style.paddingRight = 220f;
            scroll.style.paddingTop = 26f;
            QuestData current = Game.Quests.Current;
            SaveData save = Game.Save.Data;
            if (current != null)
            {
                VisualElement panel = UiKit.Box(scroll, "panel");
                panel.style.marginBottom = 24f;
                UiKit.Text(panel, current.chapter, "muted small");
                UiKit.Title(panel, current.name, "heading");
                UiKit.Text(panel, current.summary, "wrap-text");
                UiKit.Box(panel, "divider");
                for (int i = 0; i < current.steps.Length && i <= save.questStep; i++)
                {
                    bool done = i < save.questStep;
                    if (string.IsNullOrEmpty(current.steps[i].text)) continue;
                    Label step = UiKit.Text(panel, (done ? "\u2713  " : "\u25C6  ") + current.steps[i].text, done ? "muted wrap-text" : "gold wrap-text");
                    step.style.marginTop = 6f;
                }
                UiKit.Box(panel, "divider");
                UiKit.Text(panel, "Hadiah: " + current.lumen + " Lumen, " + UiKit.Number(current.gold) + " Keping Emas", "small");
            }
            foreach (QuestData quest in Game.Database.Quests)
            {
                if (!save.finishedQuests.Contains(quest.id)) continue;
                VisualElement row = UiKit.Box(scroll, "setting-row");
                VisualElement text = UiKit.Box(row, "grow");
                UiKit.Text(text, quest.chapter + "  \u2022  " + quest.name);
                UiKit.Text(text, quest.summary, "setting-note");
                UiKit.Text(row, "Selesai", "gold");
            }
        }
    }

    /// <summary>Pilihan ketika seluruh tim tumbang.</summary>
    public sealed class DefeatScreen : UiScreen
    {
        public override string Music => "music_night";

        public override void Build(VisualElement parent)
        {
            Root = UiKit.Solid(parent, "screen center");
            UiKit.Title(Root, "Cahaya Meredup", "title-logo").style.fontSize = 76f;
            Label text = UiKit.Text(Root, "Seluruh tim tumbang, tetapi bintang belum padam.", "muted");
            text.style.marginBottom = 40f;
            UiKit.Button(Root, "Bangkit di Titik Teleportasi", Revive);
        }

        private static void Revive()
        {
            Game.Ui.CloseScreen();
            Game.Ui.FadeThrough(() =>
            {
                Waypoint waypoint = Game.Interactions.NearestUnlocked(Game.Player.transform.position);
                Vector3 position = waypoint != null ? waypoint.ArrivalPoint : Game.World.Ground(18f, -818f, 8f) + Vector3.up * 0.1f;
                Game.Player.Respawn(position);
            }, 0.4f);
        }
    }

    /// <summary>Penukaran bahan: Kilau Bintang, Debu Bintang, Lumen, dan emas.</summary>
    public sealed class ShopScreen : UiScreen
    {
        private struct Offer
        {
            public string Name;
            public string Icon;
            public string Note;
            public string CostIcon;
            public int Cost;
            public string Currency;
            public System.Action<SaveData> Grant;
        }

        private static readonly Offer[] Offers =
        {
            new Offer { Name = "Benang Takdir", Icon = "icon_ticket", Note = "Untuk banner karakter dan senjata terbatas", CostIcon = "icon_glitter", Cost = 5, Currency = "starglitter", Grant = save => save.limitedTickets++ },
            new Offer { Name = "Benang Awal", Icon = "icon_ticket2", Note = "Untuk banner standar", CostIcon = "icon_glitter", Cost = 5, Currency = "starglitter", Grant = save => save.standardTickets++ },
            new Offer { Name = "Benang Takdir", Icon = "icon_ticket", Note = "Ditukar dengan Debu Bintang", CostIcon = "icon_dust", Cost = 75, Currency = "stardust", Grant = save => save.limitedTickets++ },
            new Offer { Name = "Benang Takdir", Icon = "icon_ticket", Note = "Ditukar dengan Lumen", CostIcon = "icon_lumen", Cost = GachaSystem.CostPerWish, Currency = "lumen", Grant = save => save.limitedTickets++ },
            new Offer { Name = "Benang Awal", Icon = "icon_ticket2", Note = "Ditukar dengan Lumen", CostIcon = "icon_lumen", Cost = GachaSystem.CostPerWish, Currency = "lumen", Grant = save => save.standardTickets++ },
            new Offer { Name = "Jurnal Pengembara", Icon = "icon_journal", Note = "Menambah pengalaman karakter", CostIcon = "icon_gold", Cost = 600, Currency = "gold", Grant = save => save.journals++ },
            new Offer { Name = "Kristal Tempa", Icon = "icon_ore", Note = "Menaikkan level senjata", CostIcon = "icon_gold", Cost = 500, Currency = "gold", Grant = save => save.ores++ }
        };

        public override void Build(VisualElement parent)
        {
            Root = UiKit.Solid(parent, "screen");
            Refresh();
        }

        private void Refresh()
        {
            Root.Clear();
            VisualElement header = Header("Penukaran", true);
            SaveData save = Game.Save.Data;
            Currency(header, "icon_glitter", save.starglitter);
            Currency(header, "icon_dust", save.stardust);
            header.Q<Button>().BringToFront();
            ScrollView scroll = UiKit.Scroll(Root);
            scroll.style.paddingLeft = scroll.style.paddingRight = 220f;
            scroll.style.paddingTop = 26f;
            foreach (Offer offer in Offers)
            {
                VisualElement row = UiKit.Box(scroll, "setting-row");
                UiKit.Image(row, offer.Icon, "currency-icon").style.width = 44f;
                VisualElement text = UiKit.Box(row, "grow");
                UiKit.Text(text, offer.Name);
                UiKit.Text(text, offer.Note, "setting-note");
                UiKit.Image(row, offer.CostIcon, "currency-icon");
                Label cost = UiKit.Text(row, UiKit.Number(offer.Cost), "bold");
                cost.style.width = 90f;
                Offer captured = offer;
                Button buy = UiKit.Button(row, "Tukar", () => Buy(captured));
                buy.SetEnabled(Balance(save, offer.Currency) >= offer.Cost);
            }
        }

        private static int Balance(SaveData save, string currency)
        {
            switch (currency)
            {
                case "starglitter": return save.starglitter;
                case "stardust": return save.stardust;
                case "gold": return save.gold;
                default: return save.lumen;
            }
        }

        private void Buy(Offer offer)
        {
            SaveData save = Game.Save.Data;
            if (Balance(save, offer.Currency) < offer.Cost) return;
            switch (offer.Currency)
            {
                case "starglitter": save.starglitter -= offer.Cost; break;
                case "stardust": save.stardust -= offer.Cost; break;
                case "gold": save.gold -= offer.Cost; break;
                default: save.lumen -= offer.Cost; break;
            }
            offer.Grant(save);
            Game.Audio.PlayInterface("pickup", 0.7f);
            GameEvents.RaiseInventoryChanged();
            Refresh();
        }
    }

    /// <summary>Isi tas: bahan dan semua senjata yang dimiliki.</summary>
    public sealed class InventoryScreen : UiScreen
    {
        public override void Build(VisualElement parent)
        {
            Root = UiKit.Solid(parent, "screen");
            Header("Tas", true);
            SaveData save = Game.Save.Data;
            ScrollView scroll = UiKit.Scroll(Root);
            scroll.style.paddingLeft = scroll.style.paddingRight = 90f;
            scroll.style.paddingTop = 20f;
            UiKit.Title(scroll, "Bahan", "heading");
            VisualElement materials = UiKit.Box(scroll, "wrap");
            Material(materials, "icon_journal", "Jurnal Pengembara", save.journals);
            Material(materials, "icon_ore", "Kristal Tempa", save.ores);
            Material(materials, "icon_glitter", "Kilau Bintang", save.starglitter);
            Material(materials, "icon_dust", "Debu Bintang", save.stardust);
            UiKit.Title(scroll, "Senjata (" + save.weapons.Count + ")", "heading").style.marginTop = 22f;
            VisualElement weapons = UiKit.Box(scroll, "wrap");
            List<WeaponSave> sorted = new List<WeaponSave>(save.weapons);
            sorted.Sort((a, b) =>
            {
                int rarity = Game.Database.Rarity(b.id).CompareTo(Game.Database.Rarity(a.id));
                return rarity != 0 ? rarity : b.level.CompareTo(a.level);
            });
            foreach (WeaponSave weapon in sorted)
            {
                CharacterSave wielder = Game.Inventory.Wielder(weapon.uid);
                string badge = "Lv. " + weapon.level + (wielder != null ? "  \u2022  " + Game.Database.Character(wielder.id).shortName : string.Empty);
                WeaponData data = Game.Database.Weapon(weapon.id);
                UiKit.Card(weapons, weapon.id, badge, false, null).tooltip = data != null ? data.passiveDescription : string.Empty;
            }
        }

        private static void Material(VisualElement parent, string icon, string label, int amount)
        {
            VisualElement card = UiKit.Box(parent, "card rarity-3");
            VisualElement image = UiKit.Image(card, icon, "card-image");
            image.style.left = image.style.right = 26f;
            image.style.top = 14f;
            UiKit.Text(card, label, "card-label").style.fontSize = 14f;
            UiKit.Text(card, "x" + UiKit.Number(amount), "card-badge");
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumenfall
{
    /// <summary>Dasar setiap layar menu.</summary>
    public abstract class UiScreen
    {
        protected static Game Game => Game.Instance;

        public VisualElement Root { get; protected set; }

        /// <summary>Menghentikan waktu dunia selama layar terbuka.</summary>
        public virtual bool PausesWorld => true;
        public virtual bool ShowsHud => false;
        public virtual string Music => null;

        public abstract void Build(VisualElement parent);

        public virtual void Tick(float deltaTime)
        {
        }

        public virtual void Closed()
        {
        }

        /// <summary>Mengembalikan true bila tombol kembali sudah ditangani di dalam layar.</summary>
        public virtual bool Back()
        {
            return false;
        }

        protected VisualElement Header(string title, bool currencies)
        {
            VisualElement header = UiKit.Box(Root, "screen-header");
            UiKit.Title(header, title, "screen-title");
            if (currencies)
            {
                SaveData save = Game.Save.Data;
                Currency(header, "icon_lumen", save.lumen);
                Currency(header, "icon_ticket", save.limitedTickets);
                Currency(header, "icon_ticket2", save.standardTickets);
                Currency(header, "icon_gold", save.gold);
            }
            Button close = UiKit.Button(header, "\u2715", () => Game.Ui.CloseScreen(), "btn-round");
            close.style.marginLeft = 22f;
            return header;
        }

        protected static Label Currency(VisualElement parent, string icon, int amount)
        {
            VisualElement box = UiKit.Box(parent, "currency");
            UiKit.Image(box, icon, "currency-icon");
            return UiKit.Text(box, UiKit.Number(amount), "bold");
        }
    }

    /// <summary>Pengatur seluruh antarmuka: lapisan, layar aktif, kursor, dan transisi.</summary>
    public sealed class UiRoot : MonoBehaviour
    {
        private UIDocument document;
        private VisualElement root;
        private VisualElement screenLayer;
        private VisualElement overlay;
        private VisualElement fade;
        private VisualElement bannerBox;
        private Label bannerTitle;
        private Label bannerSubtitle;
        private HudView hud;
        private DialogueView dialogue;
        private UiScreen screen;
        private bool pausedByScreen;
        private float bannerTimer;
        private float fadeValue;
        private float fadeTarget;
        private float fadeSpeed = 3f;
        private Action fadeAction;
        private Vector2? focusPoint;
        private readonly Queue<KeyValuePair<string, string>> banners = new Queue<KeyValuePair<string, string>>();

        public string MusicOverride => screen != null ? screen.Music : null;
        public bool HasScreen => screen != null;
        public LoadingView Loading { get; private set; }

        private static Game Game => Game.Instance;

        public void Build()
        {
            document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = Game.Catalog.panelSettings;
            root = document.rootVisualElement;
            root.Clear();
            if (Game.Catalog.styleSheet != null) root.styleSheets.Add(Game.Catalog.styleSheet);
            root.AddToClassList("root");
            root.style.flexGrow = 1f;
            if (Game.Catalog.bodyFont != null) root.style.unityFontDefinition = FontDefinition.FromFont(Game.Catalog.bodyFont);
            root.pickingMode = PickingMode.Ignore;

            VisualElement hudLayer = UiKit.Box(root, "layer");
            hud = new HudView(hudLayer, OpenByName);
            bannerBox = UiKit.Box(root, "banner");
            bannerBox.generateVisualContent += context =>
            {
                // Bayangan lembut di belakang tulisan supaya terbaca di depan langit atau rumput yang terang.
                Rect rect = context.visualElement.contentRect;
                SoftShapes.Glow(context, rect.center, new Vector2(900f, rect.height * 1.6f), new Color(0.02f, 0.03f, 0.10f, 0.86f), 48);
            };
            bannerTitle = UiKit.Title(bannerBox, string.Empty, "banner-title shadow-text");
            UiKit.Box(bannerBox, "banner-line");
            bannerSubtitle = UiKit.Text(bannerBox, string.Empty, "banner-subtitle shadow-text");
            bannerBox.style.opacity = 0f;
            screenLayer = UiKit.Box(root, "layer");
            dialogue = new DialogueView(root);
            overlay = UiKit.Box(root, "layer");
            fade = UiKit.Box(root, "fade");
            fade.style.opacity = 0f;

            GameEvents.Banner += QueueBanner;
            GameEvents.RegionEntered += QueueBanner;
        }

        // ------------------------------------------------------------------ alur utama

        public void ShowTitle()
        {
            Open(new TitleScreen());
        }

        /// <summary>Layar pemuatan menutupi semuanya, dan tombol di bawahnya dimatikan sampai selesai.</summary>
        public void ShowLoading()
        {
            Loading = new LoadingView(root);
            screenLayer.SetEnabled(false);
        }

        public void HideLoading()
        {
            screenLayer.SetEnabled(true);
            Loading?.Finish();
            Loading = null;
        }

        public void EnterGame(bool newGame)
        {
            ForceClose();
            hud.RefreshParty();
            hud.RefreshQuest();
            if (newGame) hud.ShowHint("WASD bergerak   \u2022   Spasi melompat   \u2022   Shift mengelak dan berlari", 9f);
        }

        public void Hint(string text, float seconds)
        {
            hud.ShowHint(text, seconds);
        }

        private void OpenByName(string id)
        {
            if (Game.Mode != GameMode.Playing || screen != null) return;
            if (Game.Enemies.InCombat && id != "menu" && id != "map" && id != "quest")
            {
                GameEvents.ShowToast("Tidak bisa dibuka saat bertarung");
                Game.Audio.PlayInterface("ui_error", 0.5f);
                return;
            }
            switch (id)
            {
                case "menu": Open(new MenuScreen()); break;
                case "map": Open(new MapScreen()); break;
                case "gacha": Open(new GachaScreen()); break;
                case "character": OpenCharacters("stats"); break;
                case "inventory": Open(new InventoryScreen()); break;
                case "quest": Open(new QuestScreen()); break;
                case "settings": Open(new SettingsScreen()); break;
            }
        }

        public void OpenCharacters(string tab)
        {
            if (!Game.Player.Grounded || Game.Player.Exploring)
            {
                GameEvents.ShowToast("Berdirilah di tempat yang datar terlebih dahulu");
                return;
            }
            Open(new CharacterScreen(tab));
        }

        public void OpenShop()
        {
            Open(new ShopScreen());
        }

        public void ShowDefeat()
        {
            Open(new DefeatScreen());
        }

        public void Open(UiScreen next)
        {
            ForceClose();
            screen = next;
            focusPoint = null;
            next.Build(screenLayer);
            next.Root.style.opacity = 0f;
            next.Root.schedule.Execute(() => next.Root.style.opacity = 1f).StartingIn(16);
            if (Game.Started) Game.SetMode(GameMode.Menu);
            pausedByScreen = next.PausesWorld;
            if (pausedByScreen) Game.Clock.Pause();
            Game.Audio.PlayInterface("ui_open", 0.5f);
        }

        /// <summary>Mengganti layar tanpa kembali ke permainan lebih dulu.</summary>
        public void Replace(UiScreen next)
        {
            Open(next);
        }

        public void CloseScreen()
        {
            if (screen == null) return;
            ForceClose();
            Game.Audio.PlayInterface("ui_back", 0.5f);
            if (Game.Started) Game.SetMode(GameMode.Playing);
            else ShowTitle();
        }

        private void ForceClose()
        {
            if (screen == null) return;
            UiScreen closing = screen;
            screen = null;
            closing.Closed();
            closing.Root.RemoveFromHierarchy();
            if (pausedByScreen) Game.Clock.Resume();
            pausedByScreen = false;
        }

        // ------------------------------------------------------------------ dialog dan efek

        public void PlayDialogue(DialogueData data, Npc npc, Action finished)
        {
            dialogue.Play(data, npc, finished);
        }

        /// <summary>Menutup percakapan yang sedang berjalan seolah pemain menekan tombol lewati.</summary>
        public void SkipDialogue()
        {
            dialogue.Skip();
        }

        /// <summary>Potongan gambar karakter ketika ultimate dilepaskan.</summary>
        public void ShowCutIn(CharacterData data)
        {
            VisualElement cut = UiKit.Box(overlay, "cutin");
            CutInBand band = new CutInBand(ElementPalette.Of(data.Element));
            cut.Add(band);
            VisualElement image = UiKit.Image(cut, "cutin_" + data.id, "cutin-image");
            UiKit.Title(cut, data.ultimateName, "cutin-name");
            UiKit.Text(cut, data.name, "cutin-sub");
            float age = 0f;
            cut.schedule.Execute(state =>
            {
                age += state.deltaTime / 1000f;
                float enter = MathUtil.EaseOut(age / 0.18f);
                float leave = Mathf.Clamp01((age - 0.72f) / 0.2f);
                cut.style.scale = new Scale(new Vector3(1f, Mathf.Clamp01(enter - leave), 1f));
                cut.style.opacity = 1f - leave;
                band.Age = age;
                image.style.translate = new Translate(Mathf.Lerp(300f, -30f, MathUtil.EaseOut(age / 0.9f)), 0f);
                if (age > 0.95f) cut.RemoveFromHierarchy();
            }).Every(16).Until(() => age > 1f);
        }

        /// <summary>Menggelapkan layar, menjalankan aksi, lalu menerangkannya kembali.</summary>
        public void FadeThrough(Action action, float seconds = 0.35f)
        {
            fadeAction = action;
            fadeTarget = 1f;
            fadeSpeed = 1f / Mathf.Max(seconds, 0.05f);
        }

        private void QueueBanner(string title, string subtitle)
        {
            banners.Enqueue(new KeyValuePair<string, string>(title, subtitle));
        }

        // ------------------------------------------------------------------ setiap frame

        private void Update()
        {
            if (root == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            UpdateFade(dt);
            UpdateBanner(dt);
            screen?.Tick(dt);
            dialogue.Tick(dt);
            HandleKeys();
            UpdateCursor();
            KeepFocus();
        }

        /// <summary>Dengan gamepad selalu ada pilihan yang tersorot, juga setelah isi layar disusun ulang.</summary>
        private void KeepFocus()
        {
            bool pad = Game.Controls.UsingGamepad;
            root.EnableInClassList("using-pad", pad);
            if (!pad || screen == null) return;
            if (root.focusController.focusedElement is VisualElement focused && focused.worldBound.width > 1f)
            {
                focusPoint = focused.worldBound.center;
                return;
            }
            Button best = null;
            float nearest = float.MaxValue;
            foreach (Button button in screenLayer.Query<Button>().ToList())
            {
                Rect area = button.worldBound;
                if (!button.enabledInHierarchy || !(area.width > 1f)) continue;
                // Layar baru dimulai dari tombol paling atas; tombol silang hanya dipilih bila tidak ada yang lain.
                float score = focusPoint.HasValue ? (area.center - focusPoint.Value).sqrMagnitude
                    : area.y * 4f + area.x + (button.ClassListContains("btn-round") ? 100000f : 0f);
                if (score >= nearest) continue;
                nearest = score;
                best = button;
            }
            best?.Focus();
        }

        private void LateUpdate()
        {
            if (hud == null) return;
            bool visible = Game.Mode == GameMode.Playing && Game.Player != null && !Game.View.Cinematic;
            hud.Update(visible);
        }

        private void HandleKeys()
        {
            InputService controls = Game.Controls;
            if (Game.Mode == GameMode.Playing && screen == null)
            {
                if (controls.MenuPressed) OpenByName("menu");
                else if (controls.MapPressed) OpenByName("map");
                else if (controls.GachaPressed) OpenByName("gacha");
                else if (controls.CharacterPressed) OpenByName("character");
                else if (controls.InventoryPressed) OpenByName("inventory");
                else if (controls.QuestPressed) OpenByName("quest");
                return;
            }
            if (screen == null || screen is TitleScreen || screen is DefeatScreen) return;
            bool sameKey = (screen is MapScreen && controls.MapPressed) || (screen is QuestScreen && controls.QuestPressed)
                || (screen is InventoryScreen && controls.InventoryPressed) || (screen is CharacterScreen && controls.CharacterPressed)
                || (screen is GachaScreen && controls.GachaPressed);
            if (!controls.MenuPressed && !controls.BackPressed && !sameKey) return;
            if (!screen.Back()) CloseScreen();
        }

        private void UpdateCursor()
        {
            bool free = Game.Mode != GameMode.Playing || Game.Controls.CursorHeld || !Application.isFocused;
            // Gamepad tidak membutuhkan kursor terkunci, cukup disembunyikan.
            bool pad = Game.Controls.UsingGamepad;
            CursorLockMode mode = free || pad ? CursorLockMode.None : CursorLockMode.Locked;
            if (UnityEngine.Cursor.lockState != mode) UnityEngine.Cursor.lockState = mode;
            if (UnityEngine.Cursor.visible != free) UnityEngine.Cursor.visible = free;
        }

        private void UpdateFade(float dt)
        {
            fadeValue = Mathf.MoveTowards(fadeValue, fadeTarget, dt * fadeSpeed);
            fade.style.opacity = fadeValue;
            UiKit.Show(fade, fadeValue > 0.001f);
            if (fadeTarget < 1f || fadeValue < 1f) return;
            Action action = fadeAction;
            fadeAction = null;
            action?.Invoke();
            fadeTarget = 0f;
        }

        private void UpdateBanner(float dt)
        {
            if (Game.Mode != GameMode.Playing)
            {
                bannerBox.style.opacity = 0f;
                return;
            }
            bannerTimer -= dt;
            if (bannerTimer < 0.5f)
            {
                bannerBox.style.opacity = 0f;
                bannerBox.style.translate = new Translate(0f, -18f);
            }
            if (bannerTimer > 0f || banners.Count == 0) return;
            KeyValuePair<string, string> next = banners.Dequeue();
            bannerTitle.text = next.Key;
            bannerSubtitle.text = next.Value;
            bannerTimer = 3.6f;
            bannerBox.style.opacity = 1f;
            bannerBox.style.translate = new Translate(0f, 0f);
            Game.Audio.PlayInterface("banner", 0.5f);
        }
    }

    /// <summary>Kotak percakapan dengan teks yang muncul bertahap.</summary>
    public sealed class DialogueView
    {
        private readonly VisualElement root;
        private readonly VisualElement top;
        private readonly Label speaker;
        private readonly Label role;
        private readonly Label text;
        private readonly Label next;
        private readonly SceneCast cast = new SceneCast();
        private DialogueData data;
        private Npc npc;
        private Action finished;
        private int index;
        private float typed;
        private float age;

        private static Game Game => Game.Instance;

        public DialogueView(VisualElement parent)
        {
            top = UiKit.Box(parent, "letterbox");
            top.style.top = 0f;
            UiKit.Shade(top, false);
            root = UiKit.Box(parent, "dialogue");
            UiKit.Shade(root, true);
            speaker = UiKit.Title(root, string.Empty, "dialogue-name shadow-text");
            role = UiKit.Text(root, string.Empty, "dialogue-role shadow-text");
            UiKit.Box(root, "dialogue-line");
            text = UiKit.Text(root, string.Empty, "dialogue-text");
            next = UiKit.Text(root, "F / klik untuk lanjut   \u2022   Ctrl untuk lewati", "dialogue-next");
            UiKit.Show(root, false);
        }

        public void Play(DialogueData dialogue, Npc speakerNpc, Action onFinished)
        {
            data = dialogue;
            npc = speakerNpc;
            finished = onFinished;
            index = -1;
            Game.SetMode(GameMode.Dialogue);
            cast.Gather(data, npc);
            SceneActor partner = null;
            foreach (DialogueLineData line in data.lines) partner = partner != null ? partner : cast.Find(line.speaker);
            if (npc != null) Game.Player.StepBackFrom(npc.transform.position, 1.8f);
            Vector3 look = npc != null ? npc.transform.position : partner != null ? partner.transform.position : Game.Player.transform.position + Game.Player.transform.forward;
            Game.Player.EnterScripted("Idle", look);
            UiKit.Show(root, true);
            top.style.height = 130f;
            Advance();
        }

        private void Advance()
        {
            index++;
            if (index >= data.lines.Length)
            {
                Finish();
                return;
            }
            cast.Release(data, index);
            DialogueLineData line = data.lines[index];
            typed = 0f;
            age = 0f;
            text.text = string.Empty;
            CharacterData character = Game.Database.Character(line.speaker);
            NpcData npcData = Game.Database.Npc(line.speaker);
            EnemyData enemy = character == null && npcData == null ? Game.Database.Enemy(line.speaker) : null;
            // Nama musuh besar ditulis "nama, gelar".
            string[] title = enemy != null ? enemy.name.Split(new[] { ", " }, 2, StringSplitOptions.None) : null;
            speaker.text = character != null ? character.shortName : npcData != null ? npcData.name : title != null ? title[0] : line.speaker;
            role.text = character != null ? character.title : npcData != null ? npcData.role : title != null && title.Length > 1 ? title[1] : string.Empty;
            float seconds = Mathf.Clamp(line.text.Length * 0.045f, 1.2f, 6f);
            Npc body = npcData != null ? Game.Interactions.FindNpc(line.speaker) : null;
            SceneActor actor = cast.Find(line.speaker);
            if (body != null)
            {
                body.SpeakAnimation(seconds, line.mood);
                Frame(body.transform, 1f);
                return;
            }
            if (actor != null)
            {
                actor.Speak(seconds, line.mood);
                Frame(actor.transform, actor.Size);
                return;
            }
            if (Game.Player.Member != null && Game.Player.Member.Data.id == line.speaker)
            {
                FaceController face = Game.Player.Visual.face;
                if (face != null)
                {
                    face.SetMood(line.mood, seconds + 1f);
                    face.Talk(seconds);
                }
                Game.Player.Visual.animationPlayer?.Play("Talk", 0.3f, 1f, false);
            }
            Frame(Game.Player.transform, 1f);
        }

        /// <summary>Kamera berpindah sudut mengikuti siapa yang sedang bicara.</summary>
        private void Frame(Transform subject, float size)
        {
            float side = index % 2 == 0 ? 1f : -1f;
            Game.View.Play(new CameraShot
            {
                Subject = subject,
                From = new Vector3(0.75f * side, 1.42f, 1.75f) * size,
                To = new Vector3(0.62f * side, 1.40f, 1.55f) * size,
                LookFrom = new Vector3(-0.12f * side, 1.24f, 0f) * size,
                LookTo = new Vector3(-0.12f * side, 1.25f, 0f) * size,
                FovFrom = 38f,
                FovTo = 36f,
                Duration = 600f
            });
        }

        public void Tick(float dt)
        {
            if (data == null) return;
            age += dt;
            string line = data.lines[index].text;
            int previous = (int)typed;
            typed = Mathf.Min(line.Length, typed + dt * 46f);
            if ((int)typed != previous)
            {
                // Sisa kalimat tetap ada tetapi transparan supaya barisnya tidak bergeser selama mengetik.
                text.text = line.Substring(0, (int)typed) + "<alpha=#00>" + line.Substring((int)typed);
                if ((int)typed % 3 == 0) Game.Audio.PlayInterface("type", 0.16f, UnityEngine.Random.Range(0.94f, 1.06f));
            }
            bool complete = typed >= line.Length;
            next.style.opacity = complete ? 0.7f + Mathf.Sin(Time.unscaledTime * 5f) * 0.3f : 0.25f;
            if (Game.Controls.SkipPressed)
            {
                Skip();
                return;
            }
            if (age < 0.18f || !Game.Controls.SubmitPressed) return;
            if (complete) Advance();
            else typed = line.Length - 0.01f;
        }

        public void Skip()
        {
            if (data != null) Finish();
        }

        private void Finish()
        {
            cast.Release(data, data.lines.Length);
            data = null;
            UiKit.Show(root, false);
            top.style.height = 0f;
            Game.View.StopShot();
            Game.Player.ExitScripted();
            Game.Controls.ClearBuffers();
            Game.SetMode(GameMode.Playing);
            Action callback = finished;
            finished = null;
            callback?.Invoke();
        }
    }
}

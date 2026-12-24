using System;
using UnityEngine;

namespace Lumenfall
{
    /// <summary>
    /// Titik temu seluruh sistem. Komponen dibuat sekali saat permainan dimulai dan
    /// diakses lewat Game.Instance.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public sealed class Game : MonoBehaviour
    {
        public static Game Instance { get; private set; }

        public GameCatalog Catalog { get; private set; }
        public GameDatabase Database { get; private set; }
        public SaveSystem Save { get; private set; }
        public Inventory Inventory { get; private set; }
        public GachaSystem Gacha { get; private set; }

        public InputService Controls { get; private set; }
        public GameClock Clock { get; private set; }
        public AudioService Audio { get; private set; }
        public VfxSystem Vfx { get; private set; }
        public WorldService World { get; private set; }
        public LightingDirector Lighting { get; private set; }
        public GraphicsService Graphics { get; private set; }
        public PlayerCamera View { get; private set; }
        public PlayerController Player { get; private set; }
        public PartyController Party { get; private set; }
        public EnemyDirector Enemies { get; private set; }
        public QuestSystem Quests { get; private set; }
        public InteractionSystem Interactions { get; private set; }
        public StyleMeter Style { get; private set; }
        public UiRoot Ui { get; private set; }

        /// <summary>Benar setelah layar pemuatan selesai dan permainan boleh dimulai.</summary>
        public bool Ready { get; private set; }

        /// <summary>Benar sejak permainan dimulai atau dilanjutkan sampai pemain kembali ke layar judul.</summary>
        public bool Started { get; private set; }

        public GameMode Mode { get; private set; } = GameMode.Title;
        public Vector3 ViewPosition => View != null ? View.transform.position : Vector3.zero;

        public event Action<GameMode> ModeChanged;

        private float autosave = 60f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Application.targetFrameRate = -1;
            Catalog = GameCatalog.Instance;
            if (Catalog == null)
            {
                Debug.LogError("[Lumenfall] Katalog aset tidak ditemukan. Buka menu Tools > Lumenfall > Bangun Ulang Semua, lalu jalankan lagi.");
                enabled = false;
                return;
            }

            Database = Catalog.CreateDatabase();
            Save = new SaveSystem();
            Inventory = new Inventory(Database, () => Save.Data);
            Gacha = new GachaSystem(Database, () => Save.Data, Inventory, UnityEngine.Random.Range(1, int.MaxValue));

            Physics.IgnoreLayerCollision(WorldMask.CharacterLayer, WorldMask.CharacterLayer, true);

            Clock = Add<GameClock>("Waktu");
            Controls = Add<InputService>("Input");
            Audio = Add<AudioService>("Audio");
            Vfx = Add<VfxSystem>("Efek");
            Vfx.Initialize();
            World = Add<WorldService>("Dunia");
            World.Initialize(Database);
            Lighting = FindFirstObjectByType<LightingDirector>();
            if (Lighting == null) Lighting = Add<LightingDirector>("Pencahayaan");
            View = FindFirstObjectByType<PlayerCamera>();
            if (View == null) View = CreateCamera();
            Graphics = Add<GraphicsService>("Grafis");
            Graphics.Initialize(View);
            Style = Add<StyleMeter>("Gaya");
            Party = Add<PartyController>("Tim");
            Player = CreatePlayer();
            View.Follow(Player);
            Enemies = Add<EnemyDirector>("Musuh");
            Quests = Add<QuestSystem>("Misi");
            Interactions = Add<InteractionSystem>("Interaksi");
            Add<NatureScatter>("Vegetasi");
            Add<GrassField>("Rumput");
            Add<AmbientLife>("Suasana");
            Add<MusicDirector>("Musik");
            Ui = Add<UiRoot>("Antarmuka");
        }

        private void Start()
        {
            if (Instance != this || Catalog == null) return;
            Interactions.Build();
            Quests.Initialize();
            Ui.Build();
            SetMode(GameMode.Title);
            Ui.ShowTitle();
            if (!Warmup.Needed)
            {
                Ready = true;
                return;
            }
            Ui.ShowLoading();
            Add<Warmup>("Persiapan").Begin(Ui.Loading, () =>
            {
                Ready = true;
                Ui.HideLoading();
            });
        }

        private T Add<T>(string label) where T : Component
        {
            GameObject child = new GameObject(label);
            child.transform.SetParent(transform, false);
            return child.AddComponent<T>();
        }

        private static PlayerCamera CreateCamera()
        {
            GameObject item = new GameObject("Kamera Utama", typeof(Camera), typeof(AudioListener));
            item.tag = "MainCamera";
            return item.AddComponent<PlayerCamera>();
        }

        private PlayerController CreatePlayer()
        {
            GameObject item = new GameObject("Pemain") { layer = WorldMask.CharacterLayer };
            CharacterController body = item.AddComponent<CharacterController>();
            body.height = 1.62f;
            body.radius = 0.28f;
            body.center = new Vector3(0f, 0.83f, 0f);
            body.stepOffset = 0.38f;
            body.slopeLimit = 52f;
            body.skinWidth = 0.03f;
            body.minMoveDistance = 0f;
            return item.AddComponent<PlayerController>();
        }

        public void SetMode(GameMode mode)
        {
            Mode = mode;
            if (mode == GameMode.Title) Started = false;
            Controls.GameplayEnabled = mode == GameMode.Playing;
            ModeChanged?.Invoke(mode);
        }

        /// <summary>Memulai permainan baru atau melanjutkan simpanan terakhir.</summary>
        public void Begin(bool continueSave)
        {
            bool loaded = continueSave && Save.Load();
            if (!loaded)
            {
                Save.StartNew();
                Inventory.GrantCharacter("lyra");
            }
            Party.Rebuild();
            PlaceAtStart();
            Lighting.SetTime(Save.Data.timeOfDay);
            Enemies.Populate();
            Quests.Resume();
            Interactions.RefreshState();
            Started = true;
            SetMode(GameMode.Playing);
            Ui.EnterGame(!loaded);
            GameEvents.RaisePartyChanged();
            GameEvents.RaiseInventoryChanged();
        }

        private void PlaceAtStart()
        {
            SaveData data = Save.Data;
            if (data.hasPosition)
            {
                Vector3 position = new Vector3(data.positionX, data.positionY, data.positionZ);
                float ground = World.Height(position.x, position.z);
                if (position.y < ground - 1f) position.y = ground + 0.2f;
                Player.Teleport(position, data.yaw);
            }
            else
            {
                Player.Teleport(World.Ground(18f, -818f, 8f) + Vector3.up * 0.1f, 0f);
            }
        }

        public void SaveNow()
        {
            if (!Started || Player == null) return;
            SaveData data = Save.Data;
            Vector3 position = Player.SafePosition;
            data.positionX = position.x;
            data.positionY = position.y;
            data.positionZ = position.z;
            data.yaw = Player.transform.eulerAngles.y;
            data.hasPosition = true;
            data.timeOfDay = Lighting.TimeOfDay;
            Party.StoreState();
            Save.Write();
        }

        private void Update()
        {
            if (Mode == GameMode.Title) return;
            Save.Data.playSeconds += Time.unscaledDeltaTime;
            autosave -= Time.unscaledDeltaTime;
            if (autosave <= 0f && Mode == GameMode.Playing && !Enemies.InCombat)
            {
                autosave = 60f;
                SaveNow();
            }
        }

        private void OnApplicationQuit()
        {
            if (Instance == this) SaveNow();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}

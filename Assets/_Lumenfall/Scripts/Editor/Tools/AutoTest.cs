using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Lumenfall.EditorTools
{
    /// <summary>
    /// Uji otomatis: menjalankan permainan, mengunjungi tiap wilayah, bertarung dengan gamepad virtual,
    /// membuka semua layar, lalu menyimpan tangkapan layar dan daftar kesalahan di Logs/Lumenfall/Uji.
    /// Kemajuan pemain tidak berubah karena simpanan dialihkan ke folder sementara.
    /// Untuk menguji sebagian saja, tulis nama bagiannya (cerita, wilayah, tempur, boss, karakter, layar, ukuran)
    /// di Logs/Lumenfall/uji.txt. Bagian "gerak" membandingkan DLSS, DLAA, dan gambar asli saat berlari.
    /// Bagian "alur" (AutoTest.Story.cs) memainkan ceritanya sampai tamat, dan "lancar" (AutoTest.Smoothness.cs)
    /// mencari penyebab frame yang tersendat.
    /// </summary>
    internal static partial class AutoTest
    {
        private const string ActiveKey = "Lumenfall.Uji";
        private const string SectionKey = "Lumenfall.Uji.Bagian";
        private const string Folder = SetupReport.Folder + "/Uji";
        private const string FilterFile = SetupReport.Folder + "/uji.txt";

        private static readonly List<InputDevice> Muted = new List<InputDevice>();
        private static readonly FrameTiming[] Timings = new FrameTiming[30];
        private static readonly List<float> FrameTimes = new List<float>();
        private static readonly List<float> GpuTimes = new List<float>();

        private static IEnumerator<float> script;
        private static double resumeAt;
        private static double clock;
        private static double shotSettled;
        private static int lastFrame;
        private static int shotIndex;
        private static bool asyncShaders;
        private static string filter = string.Empty;
        private static Gamepad pad;
        private static readonly StringBuilder Notes = new StringBuilder();
        private static readonly Dictionary<string, int> Problems = new Dictionary<string, int>();

        private static Game Game => Game.Instance;

        [MenuItem("Tools/Lumenfall/Uji Otomatis", priority = 21)]
        private static void Run()
        {
            Launch(string.Empty);
        }

        private static void Launch(string sections)
        {
            if (EditorApplication.isPlaying) return;
            if (!LumenfallSetup.IsReady())
            {
                EditorUtility.DisplayDialog("Lumenfall", "Jalankan Bangun Ulang Semua terlebih dahulu.", "Baik");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ProjectPaths.Scene);
            PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Lumenfall 1080p");
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetString(SectionKey, sections);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void Hook()
        {
            EditorApplication.playModeStateChanged += OnStateChanged;
        }

        private static void OnStateChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(ActiveKey, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
                Directory.CreateDirectory(Folder);
                filter = SessionState.GetString(SectionKey, string.Empty);
                if (filter.Length == 0 && File.Exists(FilterFile)) filter = File.ReadAllText(FilterFile);
                Notes.Clear();
                RestartTimes();
                Problems.Clear();
                shotIndex = 0;
                Application.logMessageReceived += OnLog;
                script = Script();
                resumeAt = 0;
                clock = 0;
                shotSettled = 0;
                lastFrame = 0;
                // Shader yang belum siap ditunggu, supaya gambar tidak berisi warna pengganti.
                asyncShaders = ShaderUtil.allowAsyncCompilation;
                ShaderUtil.allowAsyncCompilation = false;
                EditorApplication.update += Tick;
            }
            else if (state == PlayModeStateChange.ExitingPlayMode)
            {
                Finish();
            }
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Log) return;
            string first = message.Split('\n')[0];
            string origin = type == LogType.Exception || type == LogType.Error ? "\n      " + stack.Trim().Split('\n')[0] : string.Empty;
            string key = type + ": " + first + origin;
            Problems.TryGetValue(key, out int count);
            Problems[key] = count + 1;
        }

        private static void Tick()
        {
            if (script == null || !EditorApplication.isPlaying || EditorApplication.isPaused || Time.frameCount == lastFrame) return;
            // Jam uji dihitung per frame agar jeda kompilasi shader tidak memotong waktu tunggu.
            lastFrame = Time.frameCount;
            clock += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            // Frame di sekitar tangkapan layar tidak dihitung karena menulis berkas gambar ikut memperlambatnya.
            if (clock > shotSettled)
            {
                FrameTimes.Add(Time.unscaledDeltaTime);
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, Timings) > 0 && Timings[0].gpuFrameTime > 0.0) GpuTimes.Add((float)Timings[0].gpuFrameTime);
            }
            MeasureFrame(Time.unscaledDeltaTime);
            if (clock < resumeAt) return;
            try
            {
                if (script.MoveNext())
                {
                    resumeAt = clock + script.Current;
                    return;
                }
            }
            catch (Exception exception)
            {
                Notes.AppendLine("Uji berhenti: " + exception);
                Debug.LogException(exception);
            }
            script = null;
            EditorApplication.ExitPlaymode();
        }

        private static void Finish()
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            SessionState.SetBool(ActiveKey, false);
            script = null;
            ShaderUtil.allowAsyncCompilation = asyncShaders;
            foreach (InputDevice device in Muted)
            {
                if (device.added) InputSystem.EnableDevice(device);
            }
            Muted.Clear();
            if (pad != null && pad.added) InputSystem.RemoveDevice(pad);
            pad = null;
            StringBuilder report = new StringBuilder();
            report.AppendLine("Uji otomatis Lumenfall " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            report.AppendLine(SystemInfo.graphicsDeviceName + ", " + SystemInfo.graphicsMemorySize + " MB, ray tracing " + SystemInfo.supportsRayTracing);
            report.Append(Notes);
            report.AppendLine(Problems.Count == 0 ? "Tidak ada peringatan atau kesalahan." : "Peringatan dan kesalahan:");
            foreach (KeyValuePair<string, int> pair in Problems) report.AppendLine("  " + pair.Value + "x " + pair.Key);
            File.WriteAllText(Folder + "/laporan.txt", report.ToString());
            Debug.Log("[Lumenfall] Uji otomatis selesai. Hasilnya ada di " + Folder);
        }

        // ------------------------------------------------------------------ naskah uji

        private static IEnumerator<float> Script()
        {
            SaveSystem.Folder = Path.GetFullPath("Temp/LumenfallUji");
            Directory.CreateDirectory(SaveSystem.Folder);
            while (Game == null || Game.Ui == null || !Game.Ui.HasScreen || !Game.Ready) yield return 0.25f;
            foreach (InputDevice device in InputSystem.devices)
            {
                if ((device is Pointer || device is Keyboard) && device.enabled) Muted.Add(device);
            }
            foreach (InputDevice device in Muted) InputSystem.DisableDevice(device);
            pad = InputSystem.AddDevice<Gamepad>("Gamepad Uji");
            Press(new GamepadState { leftStick = new Vector2(0f, 1f) });
            yield return 0.2f;
            Press(new GamepadState());
            GraphicsService graphics = Game.Graphics;
            Notes.AppendLine("Preset " + (QualityPreset)graphics.Settings.preset + ", DLSS " + graphics.DlssAvailable + " mode " + (UpscaleMode)graphics.Settings.upscale + ", ray tracing " + graphics.RayTracingAvailable);
            bool story = Wanted("cerita");
            yield return story ? 9f : 2f;
            if (story) Shot("judul");
            yield return 0.6f;

            Game.Begin(false);
            if (filter.Contains("alur"))
            {
                yield return 2f;
                RestartTimes();
                foreach (float step in Story()) yield return step;
                Notes.AppendLine("  " + Smoothness());
                if (filter.Trim() == "alur") yield break;
            }
            if (filter.Contains("lancar"))
            {
                foreach (float step in Smoothly()) yield return step;
                if (filter.Trim() == "lancar") yield break;
            }
            yield return 3f;
            if (story) Shot("awal cerita");
            yield return 0.6f;
            for (int i = 0; i < 6; i++)
            {
                Game.Ui.SkipDialogue();
                yield return 0.5f;
            }

            if (story)
            {
                Look(18f, -818f, 0f, 9f);
                yield return 4f;
                Shot("pantai");
                yield return 0.6f;
                foreach (float step in Walk()) yield return step;
            }

            foreach (CharacterData data in Game.Database.Characters) Game.Inventory.GrantCharacter(data.id);
            SaveData save = Game.Save.Data;
            save.party.Clear();
            save.party.AddRange(new[] { "lyra", "kaelis", "seraphine", "mirelle" });
            Game.Party.Rebuild();
            yield return 1f;

            if (Wanted("wilayah"))
            {
                foreach (float step in Tour()) yield return step;
            }
            if (Wanted("tempur"))
            {
                foreach (float step in Fight()) yield return step;
            }
            if (Wanted("boss"))
            {
                foreach (float step in Boss()) yield return step;
            }
            if (Wanted("karakter"))
            {
                foreach (float step in Characters()) yield return step;
            }
            if (Wanted("layar"))
            {
                foreach (float step in Screens()) yield return step;
            }
            if (Wanted("ukuran"))
            {
                foreach (float step in Sizes()) yield return step;
            }
            if (filter.Contains("gerak"))
            {
                foreach (float step in Motion()) yield return step;
            }
        }

        private static bool Wanted(string section)
        {
            return filter.Trim().Length == 0 || filter.Contains(section);
        }

        private static IEnumerable<float> Tour()
        {
            foreach ((string label, float x, float z, float yaw, float hour) in Views())
            {
                Look(x, z, yaw, hour);
                yield return 3.5f;
                int frames = Time.frameCount;
                float begin = Time.realtimeSinceStartup;
                yield return 1.5f;
                float fps = (Time.frameCount - frames) / Mathf.Max(Time.realtimeSinceStartup - begin, 0.001f);
                Notes.AppendLine("  " + label + ": " + fps.ToString("0") + " FPS" + FrameCost());
                Shot(label);
                yield return 0.6f;
            }
        }

        private static IEnumerable<(string, float, float, float, float)> Views()
        {
            yield return ("desa pagi", -70f, -508f, 0f, 9f);
            yield return ("desa malam", -92f, -492f, 40f, 21.5f);
            yield return ("kincir senja", 176f, -424f, 320f, 17.4f);
            yield return ("padang", 240f, -330f, 20f, 10f);
            yield return ("danau", 262f, 40f, 70f, 11f);
            yield return ("hutan", -608f, -156f, 200f, 13f);
            yield return ("kuil", -234f, 186f, 0f, 15f);
            yield return ("puncak salju", 304f, 634f, 205f, 12f);
            yield return ("abu", -560f, 520f, 325f, 16f);
            yield return ("senja di pantai", 24f, -836f, 292f, 17.9f);
            yield return ("sesudah terbenam", 24f, -836f, 292f, 18.35f);
            yield return ("takhta malam", -594f, 572f, 330f, 19.5f);
        }

        private static IEnumerable<float> Walk()
        {
            Press(new GamepadState { leftStick = new Vector2(0f, 1f) });
            yield return 1.6f;
            Shot("berlari");
            yield return 0.3f;
            Press(new GamepadState { leftStick = new Vector2(0f, 1f) }.WithButton(GamepadButton.South));
            yield return 0.28f;
            Shot("melompat");
            yield return 0.2f;
            Press(new GamepadState());
            yield return 1f;
        }

        private static IEnumerable<float> Fight()
        {
            Look(-46f, 40f, 0f, 10.5f);
            yield return 2.5f;
            Vector3 center = Game.Player.transform.position + Game.Player.transform.forward * 7f;
            Game.Enemies.SpawnGroup("uji", new[] { "husk", "husk", "slime", "eye" }, center, 3, true);
            for (int member = 0; member < Game.Party.Members.Count; member++)
            {
                Game.Party.Switch(member, true);
                Game.Party.RestoreAll();
                string id = Game.Party.Active.Data.id;
                yield return 0.4f;
                for (int i = 0; i < 14; i++)
                {
                    bool guard = Game.Enemies.ThreatTo(Game.Player, 0.18f) != null;
                    Press(new GamepadState().WithButton(guard ? GamepadButton.LeftShoulder : GamepadButton.West));
                    yield return 0.09f;
                    Press(new GamepadState());
                    yield return 0.12f;
                    if (i == 5 || i == 11) Shot("serangan " + id);
                }
                Press(new GamepadState().WithButton(GamepadButton.RightShoulder));
                yield return 0.1f;
                Press(new GamepadState());
                yield return 0.45f;
                Shot("skill " + id);
                yield return 0.8f;
                Game.Party.Active.GainEnergy(999f);
                Press(new GamepadState { rightTrigger = 1f });
                yield return 0.1f;
                Press(new GamepadState());
                yield return 0.7f;
                Shot("ultimate " + id);
                yield return 1.1f;
                Shot("ultimate " + id + " lanjutan");
                yield return 1.6f;
                if (Game.Enemies.GroupDefeated("uji"))
                {
                    Game.Enemies.ForgetGroup("uji");
                    Game.Enemies.SpawnGroup("uji", new[] { "golem", "husk_elite", "slime" }, center, 5, true);
                    yield return 1f;
                }
            }

            Game.Enemies.Clear();
            yield return 1f;
        }

        private static IEnumerable<float> Boss()
        {
            Look(-610f, 588f, 0f, 16.8f);
            yield return 3f;
            Game.Party.RestoreAll();
            Game.Enemies.SpawnGroup("boss", new[] { "vharos" }, new Vector3(-610f, 0f, 601f), 6, true);
            for (int i = 0; i < 9; i++)
            {
                yield return 1.1f;
                if (i % 2 == 0) Shot("boss");
                Game.Party.RestoreAll();
                bool guard = Game.Enemies.ThreatTo(Game.Player, 0.25f) != null;
                Press(new GamepadState().WithButton(guard ? GamepadButton.LeftShoulder : GamepadButton.West));
                yield return 0.12f;
                Press(new GamepadState());
            }
            Game.Enemies.Clear();
            yield return 3f;
        }

        /// <summary>Setiap karakter dipotret di layar karakter, lalu dari dekat di dunia permainan.</summary>
        private static IEnumerable<float> Characters()
        {
            Look(-70f, -500f, 0f, 9.5f);
            yield return 3f;
            Game.Ui.SkipDialogue();
            CharacterScreen screen = new CharacterScreen("stats");
            Game.Ui.Open(screen);
            foreach (CharacterData data in Game.Database.Characters)
            {
                screen.Select(data.id);
                yield return 2.6f;
                Shot("pose " + data.id);
                yield return 0.4f;
            }
            Game.Ui.CloseScreen();
            yield return 0.6f;
            for (int member = 0; member < Game.Party.Members.Count; member++)
            {
                Look(-70f, -500f, 0f, 9.5f);
                Game.Party.Switch(member, true);
                yield return 1.2f;
                Transform subject = Game.Player.transform;
                Game.View.Play(new CameraShot
                {
                    Subject = subject, Duration = 3f, FovFrom = 26f, FovTo = 26f,
                    From = new Vector3(0.35f, 1.44f, 1.35f), To = new Vector3(0.35f, 1.44f, 1.35f),
                    LookFrom = new Vector3(0f, 1.38f, 0f), LookTo = new Vector3(0f, 1.38f, 0f)
                });
                yield return 0.8f;
                Shot("wajah " + Game.Party.Active.Data.id);
                yield return 2.6f;
                Press(new GamepadState { leftStick = new Vector2(0.75f, 0.65f) });
                yield return 1.4f;
                Shot("lari " + Game.Party.Active.Data.id);
                yield return 0.3f;
                Press(new GamepadState());
                yield return 0.5f;
            }
        }

        /// <summary>Berlari di jalur yang sama dengan beberapa cara penskalaan gambar, lalu memperlihatkan peta geraknya.</summary>
        private static IEnumerable<float> Motion()
        {
            UserSettings settings = Game.Graphics.Settings;
            int original = settings.upscale;
            foreach (UpscaleMode mode in new[] { UpscaleMode.Quality, UpscaleMode.Performance, UpscaleMode.Dlaa, UpscaleMode.Off })
            {
                settings.upscale = (int)mode;
                Game.Graphics.Apply();
                foreach (float step in Dash("gerak " + mode)) yield return step;
            }
            settings.upscale = original;
            Game.Graphics.Apply();
            if (!(RenderPipelineManager.currentPipeline is HDRenderPipeline pipeline)) yield break;
            ShaderUtil.allowAsyncCompilation = true;
            pipeline.debugDisplaySettings.SetFullScreenDebugMode(FullScreenDebugMode.MotionVectors);
            yield return 6f;
            foreach (float step in Dash("peta gerak")) yield return step;
            pipeline.debugDisplaySettings.SetFullScreenDebugMode(FullScreenDebugMode.None);
            ShaderUtil.allowAsyncCompilation = false;
        }

        private static IEnumerable<float> Dash(string label)
        {
            Look(-70f, -560f, 0f, 9.5f);
            yield return 2.2f;
            Press(new GamepadState { leftStick = new Vector2(0.55f, 0.83f) });
            yield return 1.3f;
            Shot(label);
            yield return 0.4f;
            Press(new GamepadState());
            yield return 0.4f;
        }

        private static IEnumerable<float> Screens()
        {
            Look(-70f, -500f, 0f, 9.5f);
            yield return 3f;
            Game.Ui.SkipDialogue();
            Shot("layar utama");
            yield return 0.5f;
            foreach (string tab in new[] { "stats", "weapon", "constellation", "story" })
            {
                Game.Ui.OpenCharacters(tab);
                yield return 2f;
                Shot("karakter " + tab);
                yield return 0.5f;
                Game.Ui.CloseScreen();
                yield return 0.3f;
            }
            Func<UiScreen>[] screens =
            {
                () => new GachaScreen(), () => new MapScreen(), () => new InventoryScreen(), () => new QuestScreen(), () => new ShopScreen(),
                () => new MenuScreen(), () => new ControlsScreen(), () => new SettingsScreen()
            };
            foreach (Func<UiScreen> create in screens)
            {
                UiScreen screen = create();
                Game.Ui.Open(screen);
                yield return 1.4f;
                Shot(screen.GetType().Name);
                yield return 0.5f;
                Game.Ui.CloseScreen();
                yield return 0.3f;
            }
        }

        // ------------------------------------------------------------------ alat bantu

        /// <summary>Rata-rata waktu CPU dan GPU per frame, untuk mengetahui bagian mana yang membatasi FPS.</summary>
        private static string FrameCost()
        {
            FrameTimingManager.CaptureFrameTimings();
            uint count = FrameTimingManager.GetLatestTimings((uint)Timings.Length, Timings);
            if (count == 0) return string.Empty;
            double main = 0.0;
            double render = 0.0;
            double gpu = 0.0;
            for (int i = 0; i < count; i++)
            {
                main += Timings[i].cpuMainThreadFrameTime;
                render += Timings[i].cpuRenderThreadFrameTime;
                gpu += Timings[i].gpuFrameTime;
            }
            return " (utama " + (main / count).ToString("0.0") + " ms, render " + (render / count).ToString("0.0") + " ms, GPU " + (gpu / count).ToString("0.0") + " ms)";
        }

        private static void RestartTimes()
        {
            FrameTimes.Clear();
            GpuTimes.Clear();
        }

        /// <summary>FPS rata-rata serta FPS pada satu persen frame terlambat, sejak pencatatan dimulai.</summary>
        private static string Smoothness()
        {
            if (FrameTimes.Count < 100) return "Terlalu sedikit frame untuk dihitung.";
            List<float> sorted = new List<float>(FrameTimes);
            sorted.Sort();
            double total = 0.0;
            foreach (float time in sorted) total += time;
            int slow = Mathf.Max(1, sorted.Count / 100);
            double worst = 0.0;
            for (int i = sorted.Count - slow; i < sorted.Count; i++) worst += sorted[i];
            float usual = sorted[sorted.Count / 2];
            int uneven = sorted.FindAll(time => time > usual * 1.6f).Count;
            GpuTimes.Sort();
            string gpu = GpuTimes.Count < 100 ? string.Empty : " GPU: tengah " + GpuTimes[GpuTimes.Count / 2].ToString("0.0") + " ms, satu persen terberat di atas "
                + GpuTimes[GpuTimes.Count - 1 - GpuTimes.Count / 100].ToString("0.0") + " ms.";
            GpuTimes.Clear();
            return "Rata-rata " + (sorted.Count / total).ToString("0") + " FPS, frame tengah " + (usual * 1000f).ToString("0.0") + " ms, " + (uneven * 60.0 / total).ToString("0") + " sentakan per menit, satu persen terlambat " + (slow / worst).ToString("0") + " FPS, frame terlama "
                + (sorted[sorted.Count - 1] * 1000f).ToString("0") + " ms dari " + sorted.Count + " frame. Memori GPU terpakai "
                + (Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576L) + " MB." + gpu;
        }

        private static void Look(float x, float z, float yaw, float hour)
        {
            Game.Lighting.SetTime(hour);
            Game.Player.Teleport(Game.World.Ground(x, z, 8f) + Vector3.up * 0.1f, yaw);
            Game.View.SnapBehind(yaw);
        }

        private static void Press(GamepadState state)
        {
            InputSystem.QueueStateEvent(pad, state);
        }

        private static void Shot(string label)
        {
            shotIndex++;
            shotSettled = clock + 0.7;
            ScreenCapture.CaptureScreenshot(Folder + "/" + shotIndex.ToString("00") + "_" + label.Replace(' ', '_') + ".png");
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumenfall
{
    /// <summary>Pengaturan grafis, suara, dan kendali. Perubahan langsung diterapkan.</summary>
    public sealed class SettingsScreen : UiScreen
    {
        private readonly bool fromTitle;
        private ScrollView body;
        private string tab = "graphics";

        public override bool PausesWorld => !fromTitle;

        public SettingsScreen(bool openedFromTitle = false)
        {
            fromTitle = openedFromTitle;
        }

        private static UserSettings Settings => Game.Graphics.Settings;

        public override void Build(VisualElement parent)
        {
            Root = UiKit.Solid(parent, "screen");
            Refresh();
        }

        private void Refresh()
        {
            Root.Clear();
            Header("Pengaturan", false);
            VisualElement tabs = UiKit.Box(Root, "row");
            tabs.style.marginLeft = 200f;
            tabs.style.marginTop = 16f;
            Tab(tabs, "graphics", "Grafis");
            Tab(tabs, "audio", "Suara");
            Tab(tabs, "controls", "Kendali dan Tampilan");
            body = UiKit.Scroll(Root);
            body.style.paddingLeft = body.style.paddingRight = 200f;
            body.style.paddingTop = 18f;
            switch (tab)
            {
                case "audio": BuildAudio(); break;
                case "controls": BuildControls(); break;
                default: BuildGraphics(); break;
            }
        }

        private void Tab(VisualElement parent, string id, string label)
        {
            UiKit.Button(parent, label, () =>
            {
                tab = id;
                Refresh();
            }, id == tab ? "tab tab-active" : "tab");
        }

        private static void Apply()
        {
            Game.Graphics.Apply();
            Game.Graphics.SaveSettings();
        }

        // ------------------------------------------------------------------ isi

        private void BuildGraphics()
        {
            GraphicsService graphics = Game.Graphics;
            Label device = UiKit.Text(body, SystemInfo.graphicsDeviceName + "   \u2022   " + SystemInfo.graphicsMemorySize / 1024 + " GB   \u2022   "
                + (graphics.RayTracingAvailable ? "Ray tracing tersedia" : "Ray tracing tidak tersedia") + "   \u2022   " + (graphics.DlssAvailable ? "DLSS tersedia" : "DLSS tidak tersedia"), "small muted");
            device.style.marginBottom = 12f;

            Choice("Preset Kualitas", "Mengubah beberapa pengaturan sekaligus", new[] { "Sedang", "Tinggi", "Ultra", "Ray Tracing" }, Settings.preset, value =>
            {
                graphics.SetPreset((QualityPreset)value);
                Apply();
                Refresh();
            });
            Choice("NVIDIA DLSS", graphics.DlssAvailable ? "Gambar tajam dengan frame rate lebih tinggi" : "Membutuhkan kartu grafis GeForce RTX", new[] { "Mati", "Kualitas", "Seimbang", "Performa", "Ultra Performa", "DLAA" }, Settings.upscale, value =>
            {
                Settings.upscale = value;
                Apply();
            }, graphics.DlssAvailable);
            Switch("Pantulan Ray Tracing", "Pantulan akurat pada marmer, logam, dan es", Settings.rayReflections, value => Settings.rayReflections = value, graphics.RayTracingAvailable);
            Switch("Global Illumination Ray Tracing", "Cahaya memantul alami antar permukaan", Settings.rayGlobalIllumination, value => Settings.rayGlobalIllumination = value, graphics.RayTracingAvailable);
            Switch("Ambient Occlusion Ray Tracing", "Bayangan lembut di celah dan sudut", Settings.rayAmbientOcclusion, value => Settings.rayAmbientOcclusion = value, graphics.RayTracingAvailable);
            Switch("Bayangan Matahari Ray Tracing", "Paling berat; bayangan melembut sesuai jarak", Settings.rayShadows, value => Settings.rayShadows = value, graphics.RayTracingAvailable);
            Slider("Kelebatan Rumput", 0.2f, 1.3f, Settings.grassDensity, value => Settings.grassDensity = value);
            Slider("Jarak Rumput", 35f, 105f, Settings.grassDistance, value => Settings.grassDistance = value, "0 m");
            Slider("Motion Blur", 0f, 1f, Settings.motionBlur, value => Settings.motionBlur = value);
            Switch("VSync", "Mencegah gambar robek", Settings.vsync, value => Settings.vsync = value);
            Choice("Batas FPS", "Berlaku ketika VSync mati", new[] { "Tanpa batas", "60", "90", "120", "144", "165" }, LimitIndex(Settings.frameLimit), value =>
            {
                Settings.frameLimit = Limits[value];
                Apply();
            });
            Switch("Layar Penuh", "Berlaku pada versi yang sudah di-build", Settings.fullscreen, value => Settings.fullscreen = value);
            Switch("Tampilkan FPS", string.Empty, Settings.showFps, value => Settings.showFps = value);
        }

        private static readonly int[] Limits = { 0, 60, 90, 120, 144, 165 };

        private static int LimitIndex(int limit)
        {
            int index = Array.IndexOf(Limits, limit);
            return index < 0 ? 0 : index;
        }

        private void BuildAudio()
        {
            Slider("Volume Utama", 0f, 1f, Settings.master, value => Settings.master = value);
            Slider("Musik", 0f, 1f, Settings.music, value => Settings.music = value);
            Slider("Efek Suara", 0f, 1f, Settings.effects, value => Settings.effects = value);
        }

        private void BuildControls()
        {
            Slider("Sensitivitas Kamera", 0.2f, 3f, Settings.sensitivity, value => Settings.sensitivity = value);
            Switch("Balik Sumbu Vertikal", string.Empty, Settings.invertY, value => Settings.invertY = value);
            Slider("Guncangan Kamera", 0f, 1.5f, Settings.cameraShake, value => Settings.cameraShake = value);
            Switch("Angka Kerusakan", string.Empty, Settings.damageNumbers, value => Settings.damageNumbers = value);
            VisualElement row = UiKit.Box(body, "row");
            row.style.marginTop = 18f;
            if (!fromTitle) UiKit.Button(row, "Lihat Daftar Tombol", () => Game.Ui.Replace(new ControlsScreen()), "btn btn-dark");
        }

        // ------------------------------------------------------------------ kontrol

        private VisualElement Row(string label, string note)
        {
            VisualElement row = UiKit.Box(body, "setting-row");
            VisualElement text = UiKit.Box(row, "grow");
            UiKit.Text(text, label);
            if (!string.IsNullOrEmpty(note)) UiKit.Text(text, note, "setting-note");
            return row;
        }

        private void Choice(string label, string note, string[] options, int current, Action<int> changed, bool enabled = true)
        {
            VisualElement row = Row(label, note);
            VisualElement choice = UiKit.Box(row, "choice");
            int index = Mathf.Clamp(current, 0, options.Length - 1);
            Label value = null;
            Button previous = UiKit.Button(choice, "\u2039", () =>
            {
                index = (index + options.Length - 1) % options.Length;
                value.text = options[index];
                changed(index);
            }, "btn-round");
            value = UiKit.Text(choice, options[index], "choice-value");
            Button next = UiKit.Button(choice, "\u203A", () =>
            {
                index = (index + 1) % options.Length;
                value.text = options[index];
                changed(index);
            }, "btn-round");
            previous.SetEnabled(enabled);
            next.SetEnabled(enabled);
            if (!enabled) row.style.opacity = 0.5f;
        }

        private void Switch(string label, string note, bool current, Action<bool> changed, bool enabled = true)
        {
            Choice(label, note, new[] { "Mati", "Nyala" }, current ? 1 : 0, value =>
            {
                changed(value == 1);
                Apply();
            }, enabled);
        }

        private void Slider(string label, float low, float high, float current, Action<float> changed, string format = null)
        {
            VisualElement row = Row(label, string.Empty);
            Label value = UiKit.Text(row, Format(current, format), "choice-value");
            value.style.flexGrow = 0f;
            value.style.width = 90f;
            Slider slider = new Slider(low, high) { value = current };
            slider.AddToClassList("setting-control");
            slider.RegisterValueChangedCallback(evt =>
            {
                value.text = Format(evt.newValue, format);
                changed(evt.newValue);
                Game.Graphics.Apply();
            });
            slider.RegisterCallback<PointerCaptureOutEvent>(_ => Game.Graphics.SaveSettings());
            row.Add(slider);
        }

        private static string Format(float value, string format)
        {
            return format == null ? Mathf.RoundToInt(value * 100f) + "%" : value.ToString(format);
        }

        public override void Closed()
        {
            Game.Graphics.SaveSettings();
        }
    }
}

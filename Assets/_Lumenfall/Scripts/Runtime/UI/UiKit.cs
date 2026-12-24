using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumenfall
{
    /// <summary>Fungsi singkat untuk menyusun antarmuka dari kode.</summary>
    public static class UiKit
    {
        private static Game Game => Game.Instance;

        public static VisualElement Box(VisualElement parent, string classes)
        {
            VisualElement element = new VisualElement();
            AddClasses(element, classes);
            element.pickingMode = PickingMode.Ignore;
            parent?.Add(element);
            return element;
        }

        public static VisualElement Solid(VisualElement parent, string classes)
        {
            VisualElement element = Box(parent, classes);
            element.pickingMode = PickingMode.Position;
            return element;
        }

        public static Label Text(VisualElement parent, string text, string classes = "")
        {
            Label label = new Label(text) { pickingMode = PickingMode.Ignore };
            AddClasses(label, classes);
            parent?.Add(label);
            return label;
        }

        public static Label Title(VisualElement parent, string text, string classes)
        {
            Label label = Text(parent, text, classes);
            UseTitleFont(label);
            return label;
        }

        public static void UseTitleFont(VisualElement element)
        {
            Font font = GameCatalog.Instance.titleFont;
            if (font != null) element.style.unityFontDefinition = FontDefinition.FromFont(font);
        }

        public static Button Button(VisualElement parent, string text, Action clicked, string classes = "btn")
        {
            Button button = new Button { text = text };
            button.ClearClassList();
            AddClasses(button, classes);
            button.clicked += () =>
            {
                Game.Audio.PlayInterface("ui_click", 0.6f);
                clicked?.Invoke();
            };
            button.RegisterCallback<PointerEnterEvent>(_ => Game.Audio.PlayInterface("ui_hover", 0.25f));
            parent?.Add(button);
            return button;
        }

        public static VisualElement Image(VisualElement parent, string texture, string classes)
        {
            VisualElement element = Box(parent, classes);
            SetImage(element, texture);
            return element;
        }

        public static void SetImage(VisualElement element, string texture)
        {
            Texture2D image = GameCatalog.Instance.Texture(texture);
            element.style.backgroundImage = image != null ? new StyleBackground(image) : new StyleBackground(StyleKeyword.None);
        }

        public static ScrollView Scroll(VisualElement parent, string classes = "grow")
        {
            ScrollView scroll = new ScrollView(ScrollViewMode.Vertical)
            {
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                verticalScrollerVisibility = ScrollerVisibility.Auto,
                mouseWheelScrollSize = 220f
            };
            AddClasses(scroll, classes);
            parent?.Add(scroll);
            return scroll;
        }

        private static Texture2D shadeDown;
        private static Texture2D shadeUp;

        /// <summary>Latar yang menggelap halus ke bawah (atau ke atas) supaya teks terbaca tanpa kotak bertepi tegas.</summary>
        public static void Shade(VisualElement element, bool downward)
        {
            Texture2D shade = downward ? shadeDown : shadeUp;
            if (shade == null)
            {
                const int Steps = 64;
                shade = new Texture2D(1, Steps, TextureFormat.RGBA32, false) { name = "Gradasi", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                for (int y = 0; y < Steps; y++)
                {
                    float t = y / (Steps - 1f);
                    float dark = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((downward ? 1f - t : t) * (downward ? 1.3f : 1f)));
                    // Antarmuka dicampur dalam ruang warna linear, jadi kepekatannya dihitung dari gelap yang ingin terlihat.
                    shade.SetPixel(0, y, new Color(0.024f, 0.031f, 0.086f, 1f - Mathf.Pow(1f - 0.82f * dark, 2.2f)));
                }
                shade.Apply(false, true);
                if (downward) shadeDown = shade;
                else shadeUp = shade;
            }
            element.style.backgroundImage = new StyleBackground(shade);
        }

        private static readonly System.Collections.Generic.Dictionary<Vector4, Texture2D> gradients = new System.Collections.Generic.Dictionary<Vector4, Texture2D>();

        /// <summary>Latar bergradasi dari atas ke bawah.</summary>
        public static void Tint(VisualElement element, Color top, Color bottom)
        {
            Vector4 key = new Vector4(top.r + top.g * 7f + top.b * 31f, bottom.r + bottom.g * 7f + bottom.b * 31f, top.a, bottom.a);
            if (!gradients.TryGetValue(key, out Texture2D gradient) || gradient == null)
            {
                const int Steps = 64;
                gradient = new Texture2D(1, Steps, TextureFormat.RGBA32, false) { name = "Gradasi", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                for (int y = 0; y < Steps; y++) gradient.SetPixel(0, y, Color.Lerp(bottom, top, Mathf.SmoothStep(0f, 1f, y / (Steps - 1f))));
                gradient.Apply(false, true);
                gradients[key] = gradient;
            }
            element.style.backgroundColor = Color.clear;
            element.style.backgroundImage = new StyleBackground(gradient);
        }

        public static void AddClasses(VisualElement element, string classes)
        {
            if (string.IsNullOrEmpty(classes)) return;
            foreach (string item in classes.Split(' '))
            {
                if (item.Length > 0) element.AddToClassList(item);
            }
        }

        public static void Show(VisualElement element, bool visible)
        {
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public static string Stars(int count)
        {
            return new string('\u2605', Mathf.Clamp(count, 0, 6));
        }

        public static string Number(float value)
        {
            return Mathf.RoundToInt(value).ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("id-ID"));
        }

        public static string Percent(float value)
        {
            return (value * 100f).ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("id-ID")) + "%";
        }

        public static Color RarityColor(int rarity)
        {
            return rarity >= 5 ? new Color(1f, 0.80f, 0.42f) : rarity == 4 ? new Color(0.76f, 0.58f, 1f) : new Color(0.48f, 0.76f, 1f);
        }

        /// <summary>Kartu karakter atau senjata yang dipakai di banyak layar.</summary>
        public static Button Card(VisualElement parent, string item, string badge, bool selected, Action clicked)
        {
            GameDatabase database = Game.Database;
            CharacterData character = database.Character(item);
            WeaponData weapon = database.Weapon(item);
            int rarity = database.Rarity(item);
            Button card = Button(parent, string.Empty, clicked, "card rarity-" + rarity);
            if (selected) card.AddToClassList("card-selected");
            Image(card, character != null ? "portrait_" + item : "weapon_" + (weapon != null ? weapon.model : item), "card-image");
            Text(card, Stars(rarity), "card-stars");
            Text(card, character != null ? character.shortName : weapon != null ? weapon.name : item, "card-label");
            if (!string.IsNullOrEmpty(badge)) Text(card, badge, "card-badge");
            return card;
        }

        public static VisualElement StatRow(VisualElement parent, string label, string value, bool alternate)
        {
            VisualElement row = Box(parent, alternate ? "stat-row stat-row-alt" : "stat-row");
            Text(row, label, "stat-name");
            Text(row, value, "stat-value");
            return row;
        }
    }

    /// <summary>Lingkaran progres untuk jeda kemampuan, energi, dan tenaga.</summary>
    public sealed class RadialElement : VisualElement
    {
        private float value = 1f;
        private Color color = Color.white;
        private Color track = new Color(0f, 0f, 0f, 0.35f);
        private float thickness = 6f;
        private bool filled;

        public RadialElement()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("radial");
            generateVisualContent += Draw;
        }

        public RadialElement Configure(Color main, Color background, float width, bool pie = false)
        {
            color = main;
            track = background;
            thickness = width;
            filled = pie;
            MarkDirtyRepaint();
            return this;
        }

        public void Set(float next, Color main)
        {
            next = Mathf.Clamp01(next);
            if (Mathf.Abs(next - value) < 0.002f && main == color) return;
            value = next;
            color = main;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            Rect rect = contentRect;
            float radius = Mathf.Min(rect.width, rect.height) * 0.5f;
            if (radius < 2f) return;
            Vector2 center = rect.center;
            Painter2D painter = context.painter2D;
            float start = -90f;
            float end = start + 360f * value;
            if (filled)
            {
                if (value <= 0.001f) return;
                painter.fillColor = color;
                painter.BeginPath();
                painter.MoveTo(center);
                painter.Arc(center, radius, start, end);
                painter.ClosePath();
                painter.Fill();
                return;
            }
            float ring = radius - thickness * 0.5f - 1f;
            painter.lineWidth = thickness;
            painter.lineCap = LineCap.Round;
            if (track.a > 0f)
            {
                painter.strokeColor = track;
                painter.BeginPath();
                painter.Arc(center, ring, 0f, 360f);
                painter.Stroke();
            }
            if (value <= 0.001f) return;
            painter.strokeColor = color;
            painter.BeginPath();
            painter.Arc(center, ring, start, value >= 0.999f ? start + 359.9f : end);
            painter.Stroke();
        }
    }

    /// <summary>Wajik penanda target terkunci.</summary>
    public sealed class LockElement : VisualElement
    {
        public Color Tint { get; set; } = Color.white;

        public LockElement()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("lock");
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            Rect rect = contentRect;
            Vector2 c = rect.center;
            float r = rect.width * 0.42f;
            Painter2D painter = context.painter2D;
            painter.strokeColor = Tint;
            painter.lineWidth = 3f;
            painter.BeginPath();
            painter.MoveTo(c + new Vector2(0f, -r));
            painter.LineTo(c + new Vector2(r, 0f));
            painter.LineTo(c + new Vector2(0f, r));
            painter.LineTo(c + new Vector2(-r, 0f));
            painter.ClosePath();
            painter.Stroke();
            painter.fillColor = Tint;
            painter.BeginPath();
            painter.Arc(c, 3.6f, 0f, 360f);
            painter.Fill();
        }
    }

    /// <summary>Bar nyawa dengan bayangan putih yang menyusul perlahan.</summary>
    public sealed class HealthBar : VisualElement
    {
        private readonly VisualElement ghost;
        private readonly VisualElement fill;
        private float shown = 1f;
        private float trailing = 1f;
        private float hold;

        public HealthBar(string classes, Color color)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("bar");
            UiKit.AddClasses(this, classes);
            ghost = UiKit.Box(this, "bar-ghost");
            fill = UiKit.Box(this, "bar-fill");
            fill.style.backgroundColor = color;
        }

        public void SetColor(Color color)
        {
            fill.style.backgroundColor = color;
        }

        public void Snap(float value)
        {
            shown = trailing = Mathf.Clamp01(value);
            Apply();
        }

        public void Set(float value, float deltaTime)
        {
            value = Mathf.Clamp01(value);
            if (value < shown - 0.0005f) hold = 0.35f;
            shown = value;
            hold -= deltaTime;
            if (trailing < shown) trailing = shown;
            else if (hold <= 0f) trailing = Mathf.MoveTowards(trailing, shown, deltaTime * 0.75f);
            Apply();
        }

        private void Apply()
        {
            fill.style.scale = new Scale(new Vector3(shown, 1f, 1f));
            ghost.style.scale = new Scale(new Vector3(trailing, 1f, 1f));
        }
    }
}

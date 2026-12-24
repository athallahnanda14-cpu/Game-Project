using UnityEngine;
using UnityEngine.UIElements;

namespace Lumenfall
{
    /// <summary>Latar potongan gambar ultimate: gradasi warna elemen, garis kecepatan, dan bingkai terang di tepi atas dan bawah.</summary>
    public sealed class CutInBand : VisualElement
    {
        private const int Lines = 30;

        private readonly Color color;
        private readonly Haze[] hazes = new Haze[2];
        private float age;

        public CutInBand(Color tint)
        {
            color = tint;
            pickingMode = PickingMode.Ignore;
            AddToClassList("layer");
            generateVisualContent += Draw;
        }

        public float Age
        {
            set
            {
                age = value;
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            Rect rect = contentRect;
            if (rect.width < 2f || rect.height < 2f) return;
            Color deep = new Color(color.r * 0.14f, color.g * 0.14f, color.b * 0.22f, 1f);
            hazes[0] = new Haze(new Vector2(0.64f, 0.5f), new Vector2(0.62f, 1.7f), SoftShapes.Fade(color, 0.92f));
            hazes[1] = new Haze(new Vector2(0.04f, 1f), new Vector2(0.55f, 1.4f), SoftShapes.Fade(color, 0.42f));
            SoftShapes.Backdrop(context, rect, Color.Lerp(deep, color, 0.08f), Color.Lerp(deep, color, 0.18f), Color.Lerp(deep, color, 0.30f), hazes);

            Color light = Color.Lerp(color, Color.white, 0.62f);
            float slope = rect.width * 0.045f;
            for (int i = 0; i < Lines; i++)
            {
                float mix = Mathf.Repeat(i * 0.618034f, 1f);
                float length = rect.width * (0.18f + 0.34f * Mathf.Repeat(i * 0.377f, 1f));
                float speed = 1.5f + 1.9f * Mathf.Repeat(i * 0.721f, 1f);
                float head = rect.xMin + Mathf.Repeat(mix * 1.6f - age * speed, 1.6f) * rect.width - length * 0.5f;
                float y = rect.yMin + rect.height * Mathf.Repeat(i * 0.293f + 0.07f, 1f);
                float width = 1.4f + 3.8f * Mathf.Repeat(i * 0.531f, 1f);
                float strength = 0.22f + 0.36f * Mathf.Repeat(i * 0.853f, 1f);
                Vector2 from = new Vector2(head, y + slope * 0.5f * length / rect.width);
                Vector2 to = new Vector2(head + length, y - slope * 0.5f * length / rect.width);
                SoftShapes.Beam(context, from, to, width, width * 0.4f, SoftShapes.Fade(light, strength), SoftShapes.Fade(light, 0f));
            }

            float edge = 5f;
            SoftShapes.Veil(context, new Rect(rect.xMin, rect.yMin, rect.width, edge), light);
            SoftShapes.Veil(context, new Rect(rect.xMin, rect.yMax - edge, rect.width, edge), light);
        }
    }
}

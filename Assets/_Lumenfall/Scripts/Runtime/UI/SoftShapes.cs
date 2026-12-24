using UnityEngine;
using UnityEngine.UIElements;

namespace Lumenfall
{
    /// <summary>Cahaya lebar di dalam latar; letak dan jari-jarinya dihitung terhadap lebar dan tinggi bidang.</summary>
    public readonly struct Haze
    {
        /// <summary>Warna dalam ruang linear.</summary>
        public readonly Color Tone;

        private readonly Vector2 center;
        private readonly Vector2 radius;

        public Haze(Vector2 center, Vector2 radius, Color color)
        {
            Tone = color.linear;
            this.center = center;
            this.radius = Vector2.Max(radius, Vector2.one * 0.001f);
        }

        /// <summary>Kekuatannya di suatu titik: puncaknya tumpul dan tepinya habis perlahan.</summary>
        public float At(float u, float v)
        {
            float x = (u - center.x) / radius.x;
            float y = (v - center.y) / radius.y;
            return Tone.a * Mathf.Pow(Mathf.Clamp01(1.14f - Mathf.Sqrt(x * x + y * y + 0.02f)), 3.6f);
        }
    }

    /// <summary>Bentuk bergradasi halus (langit, pijar, berkas cahaya) dari segitiga berwarna titik; Painter2D hanya bisa warna rata.</summary>
    public static class SoftShapes
    {
        /// <summary>
        /// Latar gradasi tiga warna dari atas ke bawah beserta cahaya-cahaya lebarnya, dalam satu lapisan padat.
        /// Pencampuran transparan 8 bit meninggalkan garis kontur pada warna gelap, jadi warnanya dicampur di sini.
        /// </summary>
        public static void Backdrop(MeshGenerationContext context, Rect rect, Color top, Color middle, Color bottom, Haze[] hazes)
        {
            const int Columns = 40;
            const int Rows = 24;
            MeshWriteData mesh = context.Allocate((Columns + 1) * (Rows + 1), Columns * Rows * 6);
            for (int row = 0; row <= Rows; row++)
            {
                float v = row / (float)Rows;
                Color sky = v < 0.5f
                    ? Color.Lerp(top, middle, Mathf.SmoothStep(0f, 1f, v * 2f)).linear
                    : Color.Lerp(middle, bottom, Mathf.Pow(v * 2f - 1f, 1.6f)).linear;
                for (int column = 0; column <= Columns; column++)
                {
                    float u = column / (float)Columns;
                    Color tint = sky;
                    foreach (Haze haze in hazes) tint = Color.Lerp(tint, haze.Tone, haze.At(u, v));
                    tint.a = 1f;
                    Point(mesh, new Vector2(rect.xMin + rect.width * u, rect.yMin + rect.height * v), tint.gamma);
                }
            }
            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    int corner = row * (Columns + 1) + column;
                    Quad(mesh, corner, corner + 1, corner + Columns + 2, corner + Columns + 1);
                }
            }
        }

        /// <summary>Selubung satu warna yang menutupi seluruh bidang.</summary>
        public static void Veil(MeshGenerationContext context, Rect rect, Color color)
        {
            MeshWriteData mesh = context.Allocate(4, 6);
            Point(mesh, new Vector2(rect.xMin, rect.yMin), color);
            Point(mesh, new Vector2(rect.xMax, rect.yMin), color);
            Point(mesh, new Vector2(rect.xMax, rect.yMax), color);
            Point(mesh, new Vector2(rect.xMin, rect.yMax), color);
            Quad(mesh, 0, 1, 2, 3);
        }

        /// <summary>
        /// Pijar bundar: paling terang di tengah dan habis di tepi. Antarmuka dicampur dalam ruang warna linear, jadi
        /// redupnya melengkung tajam (pangkat tiga lebih) supaya tepinya tidak tampak seperti cakram. Untuk pijar besar di
        /// atas latar gelap, isi <paramref name="under"/> dengan warna latarnya agar redupnya bebas dari cincin 8 bit.
        /// </summary>
        public static void Glow(MeshGenerationContext context, Vector2 center, Vector2 radius, Color color, int segments = 28, Color? under = null)
        {
            float reach = Mathf.Max(radius.x, radius.y);
            int rings = reach > 100f ? 16 : reach > 30f ? 9 : 5;
            MeshWriteData mesh = context.Allocate(1 + segments * rings, segments * (3 + (rings - 1) * 6));
            Point(mesh, center, color);
            for (int ring = 1; ring <= rings; ring++)
            {
                float size = ring / (float)rings;
                float power = Mathf.Pow(1f - size, 3.2f);
                Color tint = under.HasValue ? Melt(under.Value, color, power) : Fade(color, power);
                for (int i = 0; i < segments; i++)
                {
                    float angle = i * Mathf.PI * 2f / segments;
                    Point(mesh, center + new Vector2(Mathf.Cos(angle) * radius.x, Mathf.Sin(angle) * radius.y) * size, tint);
                }
            }
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                Triangle(mesh, 0, 1 + i, 1 + next);
                for (int ring = 1; ring < rings; ring++)
                {
                    int inner = 1 + (ring - 1) * segments;
                    int outer = inner + segments;
                    Quad(mesh, inner + i, outer + i, outer + next, inner + next);
                }
            }
        }

        /// <summary>Berkas bertepi lembut dari satu titik ke titik lain.</summary>
        public static void Beam(MeshGenerationContext context, Vector2 from, Vector2 to, float widthFrom, float widthTo, Color colorFrom, Color colorTo)
        {
            Vector2 direction = (to - from).normalized;
            Vector2 side = new Vector2(-direction.y, direction.x);
            MeshWriteData mesh = context.Allocate(6, 12);
            Point(mesh, from - side * widthFrom, Fade(colorFrom, 0f));
            Point(mesh, from, colorFrom);
            Point(mesh, from + side * widthFrom, Fade(colorFrom, 0f));
            Point(mesh, to - side * widthTo, Fade(colorTo, 0f));
            Point(mesh, to, colorTo);
            Point(mesh, to + side * widthTo, Fade(colorTo, 0f));
            Quad(mesh, 0, 3, 4, 1);
            Quad(mesh, 1, 4, 5, 2);
        }

        /// <summary>Kilau bintang empat sudut.</summary>
        public static void Spark(MeshGenerationContext context, Vector2 center, float size, Color color)
        {
            MeshWriteData mesh = context.Allocate(9, 24);
            Point(mesh, center, color);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 0.25f;
                bool tip = i % 2 == 0;
                Point(mesh, center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (tip ? size : size * 0.16f), Fade(color, tip ? 0f : 0.55f));
            }
            for (int i = 0; i < 8; i++) Triangle(mesh, 0, 1 + i, 1 + (i + 1) % 8);
        }

        public static Color Fade(Color color, float amount)
        {
            color.a *= amount;
            return color;
        }

        /// <summary>Meredup lewat warna dan ketebalannya sekaligus, sehingga tiap langkah ketebalan nyaris tidak terlihat.</summary>
        private static Color Melt(Color under, Color color, float amount)
        {
            float share = Mathf.Sqrt(amount);
            Color tint = Color.Lerp(under.linear, color.linear, share).gamma;
            tint.a = color.a * share;
            return tint;
        }

        private static void Point(MeshWriteData mesh, Vector2 position, Color color)
        {
            mesh.SetNextVertex(new Vertex { position = new Vector3(position.x, position.y, Vertex.nearZ), tint = color });
        }

        private static void Triangle(MeshWriteData mesh, int a, int b, int c)
        {
            mesh.SetNextIndex((ushort)a);
            mesh.SetNextIndex((ushort)b);
            mesh.SetNextIndex((ushort)c);
        }

        private static void Quad(MeshWriteData mesh, int a, int b, int c, int d)
        {
            Triangle(mesh, a, b, c);
            Triangle(mesh, a, c, d);
        }
    }
}

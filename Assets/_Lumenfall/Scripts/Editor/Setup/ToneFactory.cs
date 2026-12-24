using UnityEngine;
using UnityEngine.Rendering;

namespace Lumenfall.EditorTools
{
    /// <summary>
    /// Tabel nada warna. Kurva film biasa bekerja pada merah, hijau, dan biru secara terpisah, sehingga sorotan jingga
    /// yang terang berubah menjadi kuning. Tabel ini memakai kurva yang sama, tetapi menjaga rona warna hangat
    /// (matahari terbenam, api, emas) dan memudarkannya ke putih hanya di bagian yang paling terang.
    /// </summary>
    internal static class ToneFactory
    {
        /// <summary>Harus sama dengan ukuran tabel di aset HDRP, kalau tidak HDRP mengabaikannya.</summary>
        public const int Size = 48;

        public static Texture3D Build()
        {
            // Kurva yang lurus di nada tengah menjaga warna cerah khas anime; hanya sorotan yang dilunakkan.
            HableCurve curve = new HableCurve();
            curve.Init(0.10f, 0.28f, 0.75f, 0.70f, 0.35f, 1f);
            float[] levels = new float[Size];
            for (int i = 0; i < Size; i++) levels[i] = FromLogC(i / (Size - 1f));

            Color[] pixels = new Color[Size * Size * Size];
            for (int b = 0; b < Size; b++)
            {
                for (int g = 0; g < Size; g++)
                {
                    for (int r = 0; r < Size; r++) pixels[(b * Size + g) * Size + r] = Map(curve, levels[r], levels[g], levels[b]);
                }
            }
            Texture3D table = new Texture3D(Size, Size, Size, TextureFormat.RGBAHalf, false)
            {
                name = "Nada Warna", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 0
            };
            table.SetPixels(pixels);
            table.Apply(false, false);
            return table;
        }

        private static Color Map(HableCurve curve, float r, float g, float b)
        {
            Color plain = new Color(Mathf.Clamp01(curve.Eval(r)), Mathf.Clamp01(curve.Eval(g)), Mathf.Clamp01(curve.Eval(b)), 1f);
            float peak = Mathf.Max(r, Mathf.Max(g, b));
            if (peak <= 0.8f || r <= b) return plain;
            float keep = Mathf.Clamp01((r - b) / peak * 1.3f) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 2.4f, peak));
            float top = Mathf.Clamp01(curve.Eval(peak));
            Color hue = new Color(r / peak * top, g / peak * top, b / peak * top, 1f);
            float wash = 0.8f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 4.6f, Mathf.Log(peak, 2f)));
            // Merah murni yang memudar akan tampak merah muda, jadi lingkaran bahaya dan kristal tetap merah.
            wash *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.45f, g / peak));
            return Color.Lerp(plain, Color.Lerp(hue, new Color(top, top, top, 1f), wash), keep);
        }

        /// <summary>Kebalikan dari kurva LogC yang dipakai HDRP untuk mencari baris tabel.</summary>
        private static float FromLogC(float value)
        {
            return Mathf.Max(0f, (Mathf.Pow(10f, (value - 0.386036f) / 0.244161f) - 0.047996f) / 5.555556f);
        }
    }
}

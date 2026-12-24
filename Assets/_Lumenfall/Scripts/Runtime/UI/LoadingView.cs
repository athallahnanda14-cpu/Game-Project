using UnityEngine;
using UnityEngine.UIElements;

namespace Lumenfall
{
    /// <summary>Layar pemuatan: langit malam, nama permainan, bilah kemajuan, dan satu petunjuk bermain.</summary>
    public sealed class LoadingView
    {
        private static readonly string[] Tips =
        {
            "Tangkis tepat sebelum serangan mengenai. Tangkisan sempurna sangat menguras pertahanan musuh.",
            "Lingkaran merah di tanah tidak bisa ditangkis. Menyingkirlah.",
            "Ganti karakter di tengah combo untuk melepaskan serangan masuk.",
            "Tahan Spasi di udara untuk melayang dengan sayap cahaya.",
            "Peti di alam bebas berisi Lumen untuk Panggilan Bintang.",
            "Serang musuh yang sama dengan dua elemen berbeda untuk memicu reaksi, misalnya Aqua dan Glacies membekukan."
        };

        private readonly VisualElement root;
        private readonly VisualElement fill;

        public LoadingView(VisualElement parent)
        {
            root = UiKit.Solid(parent, "loading");
            root.Add(new MeteorElement(UiKit.RarityColor(5), 0));
            VisualElement logo = UiKit.Box(root, "row loading-logo");
            foreach (char letter in "LUMENFALL") UiKit.Title(logo, letter.ToString(), "loading-letter shadow-text");
            VisualElement bar = UiKit.Box(root, "loading-bar");
            fill = UiKit.Box(bar, "loading-fill");
            UiKit.Text(root, Tips[Random.Range(0, Tips.Length)], "loading-tip shadow-text");
        }

        public float Progress
        {
            set => fill.style.width = Length.Percent(Mathf.Clamp01(value) * 100f);
        }

        /// <summary>Memudar lalu menghapus dirinya sendiri.</summary>
        public void Finish()
        {
            root.pickingMode = PickingMode.Ignore;
            root.style.opacity = 0f;
            root.schedule.Execute(root.RemoveFromHierarchy).StartingIn(800);
        }
    }
}

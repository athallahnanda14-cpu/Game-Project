using System;
using System.Collections;
using UnityEngine;

namespace Lumenfall
{
    /// <summary>
    /// Menampilkan setiap karakter, musuh, senjata, dan efek satu kali di balik layar pemuatan. Kartu grafis baru
    /// menyiapkan tekstur dan shader ketika pertama kali dipakai; tanpa langkah ini jedanya terasa di tengah permainan.
    /// </summary>
    public sealed class Warmup : MonoBehaviour
    {
        private static bool done;

        /// <summary>Cukup sekali selama aplikasi berjalan, jadi kembali ke layar judul tidak memuat ulang.</summary>
        public static bool Needed => !done;

        public void Begin(LoadingView view, Action finished)
        {
            StartCoroutine(Run(view, finished));
        }

        private static IEnumerator Run(LoadingView view, Action finished)
        {
            Game game = Game.Instance;
            // Layar pemuatan harus tergambar dulu sebelum pekerjaan berat dimulai.
            for (int i = 0; i < 3; i++) yield return null;

            PrefabEntry[] entries = game.Catalog.prefabs;
            Element[] elements = { Element.Lux, Element.Ignis, Element.Umbra, Element.Aqua, Element.Ventus, Element.Glacies };
            float total = entries.Length + elements.Length;
            for (int i = 0; i < entries.Length; i++)
            {
                GameObject item = Show(entries[i].prefab, game.View.transform);
                yield return null;
                yield return null;
                if (item != null) Destroy(item);
                view.Progress = (i + 1) / total;
            }
            for (int i = 0; i < elements.Length; i++)
            {
                Rehearse(game, elements[i]);
                yield return null;
                yield return null;
                view.Progress = (entries.Length + i + 1) / total;
            }
            // Efek terakhir dibiarkan padam sebelum layar judul terlihat.
            yield return new WaitForSecondsRealtime(0.7f);
            done = true;
            finished?.Invoke();
        }

        private static GameObject Show(GameObject prefab, Transform eye)
        {
            if (prefab == null) return null;
            GameObject item = Instantiate(prefab, eye.position + eye.forward * 6f - eye.up * 0.9f, Quaternion.LookRotation(-eye.forward, eye.up));
            if (item.TryGetComponent(out CharacterVisual visual)) visual.Prepare();
            return item;
        }

        private static void Rehearse(Game game, Element element)
        {
            Transform eye = game.View.transform;
            Vector3 point = eye.position + eye.forward * 9f;
            Color color = ElementPalette.Of(element);
            VfxSystem vfx = game.Vfx;
            vfx.ElementBurst(element, point, 1f);
            vfx.Impact(point, eye.right, element, HitWeight.Heavy, true);
            vfx.Parry(point, eye.right, true);
            vfx.Pillar(point, color, 4f, 1f, 0.2f);
            vfx.Rune(point, color, 1.5f, 0.2f);
            vfx.GroundRing(point, color, 1.5f, 0.2f);
            vfx.Shockwave(point, color, 1.5f, 0.2f);
            vfx.Dust(point, Color.white, 2, 1f);
            vfx.Petals(point, color, 2, 1f);
        }
    }
}

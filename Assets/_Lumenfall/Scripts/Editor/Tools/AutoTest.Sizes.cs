using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Lumenfall.EditorTools
{
    /// <summary>
    /// Bagian "ukuran": memotret antarmuka pada beberapa ukuran dan perbandingan layar untuk memastikan
    /// tidak ada yang terpotong atau bertumpuk.
    /// </summary>
    internal static partial class AutoTest
    {
        private const string SizeName = "Lumenfall uji ";

        private static IEnumerable<float> Sizes()
        {
            Vector2Int[] sizes = { new Vector2Int(2560, 1600), new Vector2Int(1280, 720), new Vector2Int(3440, 1440), new Vector2Int(1024, 768) };
            foreach (Vector2Int size in sizes)
            {
                string label = size.x + "x" + size.y;
                PlayModeWindow.SetCustomRenderingResolution((uint)size.x, (uint)size.y, SizeName + label);
                Look(-70f, -500f, 0f, 9.5f);
                yield return 2.5f;
                Shot("hud " + label);
                yield return 0.5f;
                Func<UiScreen>[] screens = { () => new CharacterScreen("stats"), () => new GachaScreen(), () => new SettingsScreen() };
                foreach (Func<UiScreen> create in screens)
                {
                    UiScreen screen = create();
                    Game.Ui.Open(screen);
                    yield return 1.8f;
                    Shot(screen.GetType().Name + " " + label);
                    yield return 0.5f;
                    Game.Ui.CloseScreen();
                    yield return 0.4f;
                }
                Npc npc = Game.Interactions.FindNpc("selma");
                if (npc != null) npc.Interact();
                yield return 2.4f;
                Shot("dialog " + label);
                yield return 0.5f;
                Game.Ui.SkipDialogue();
                yield return 0.6f;
            }
            PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Lumenfall 1080p");
            ForgetSizes();
            yield return 1f;
        }

        /// <summary>Menghapus ukuran buatan uji dari daftar Game view. Daftarnya internal di Unity, jadi lewat refleksi.</summary>
        private static void ForgetSizes()
        {
            const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;
            Type type = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameViewSizes");
            object all = type?.GetProperty("instance", Any)?.GetValue(null);
            object group = type?.GetProperty("currentGroup", Any)?.GetValue(all);
            if (group == null) return;
            int builtin = (int)group.GetType().GetMethod("GetBuiltinCount", Any).Invoke(group, null);
            int total = (int)group.GetType().GetMethod("GetTotalCount", Any).Invoke(group, null);
            for (int i = total - 1; i >= builtin; i--)
            {
                object size = group.GetType().GetMethod("GetGameViewSize", Any).Invoke(group, new object[] { i });
                string text = size.GetType().GetProperty("baseText", Any)?.GetValue(size) as string;
                if (text != null && text.StartsWith(SizeName, StringComparison.Ordinal)) group.GetType().GetMethod("RemoveCustomSize", Any).Invoke(group, new object[] { i });
            }
            type.GetMethod("SaveToHDD", Any)?.Invoke(all, null);
        }
    }
}

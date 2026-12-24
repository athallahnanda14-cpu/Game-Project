using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumenfall.EditorTools
{
    /// <summary>Mengisi GameCatalog, satu-satunya berkas yang menghubungkan kode permainan dengan aset.</summary>
    internal static class CatalogFactory
    {
        public static GameCatalog Build(SetupReport report, List<PrefabEntry> prefabs, List<NatureEntry> nature, int version)
        {
            GameCatalog catalog = ScriptableObject.CreateInstance<GameCatalog>();
            catalog.characters = Text(ProjectPaths.Data + "characters.json");
            catalog.weapons = Text(ProjectPaths.Data + "weapons.json");
            catalog.enemies = Text(ProjectPaths.Data + "enemies.json");
            catalog.banners = Text(ProjectPaths.Data + "banners.json");
            catalog.story = Text(ProjectPaths.Data + "story.json");
            catalog.world = Text(ProjectPaths.Data + "world.json");
            catalog.placements = Text(ProjectPaths.World + "Placements.bytes");
            catalog.vegetation = Text(ProjectPaths.World + "Vegetation.bytes");
            catalog.worldInfo = Text(ProjectPaths.World + "WorldInfo.json");
            catalog.worldMap = Load<Texture2D>(ProjectPaths.World + "WorldMap.jpg");

            catalog.prefabs = prefabs.ToArray();
            catalog.nature = nature.ToArray();
            catalog.clips = Clips(report);
            catalog.sounds = Sounds();
            catalog.textures = Textures();

            catalog.vfxShader = Shader.Find("Lumenfall/VFX");
            if (catalog.vfxShader == null) throw new InvalidOperationException("Shader Lumenfall/VFX tidak ditemukan.");
            Material effect = new Material(catalog.vfxShader) { renderQueue = 3000 };
            catalog.vfxMaterial = ProjectPaths.Save(effect, ProjectPaths.Materials + "Efek.mat");

            catalog.styleSheet = Load<StyleSheet>(ProjectPaths.Theme + "Lumenfall.uss");
            catalog.panelSettings = BuildPanel();
            catalog.bodyFont = Load<Font>(ProjectPaths.Fonts + "LumenfallBody.ttf");
            catalog.titleFont = Load<Font>(ProjectPaths.Fonts + "LumenfallTitle.ttf");
            catalog.setupVersion = version;

            report.Line("  " + catalog.prefabs.Length + " prefab, " + catalog.nature.Length + " model dunia, " + catalog.clips.Length + " animasi, " + catalog.sounds.Length + " suara, " + catalog.textures.Length + " gambar");
            GameCatalog saved = ProjectPaths.Save(catalog, ProjectPaths.Catalog);
            AssetDatabase.SaveAssets();
            return saved;
        }

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new FileNotFoundException("Aset belum terimpor: " + path);
            return asset;
        }

        private static TextAsset Text(string path)
        {
            return Load<TextAsset>(path);
        }

        private static PanelSettings BuildPanel()
        {
            PanelSettings panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = Load<ThemeStyleSheet>(ProjectPaths.Theme + "LumenfallTheme.tss");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            // Kanvas tidak pernah lebih kecil dari 1920x1080, jadi susunannya tetap muat di layar 16:10, 4:3, maupun ultrawide.
            panel.screenMatchMode = PanelScreenMatchMode.Expand;
            panel.sortingOrder = 10f;
            return ProjectPaths.Save(panel, ProjectPaths.PanelSettings);
        }

        private static ClipEntry[] Clips(SetupReport report)
        {
            List<ClipEntry> entries = new List<ClipEntry>();
            foreach (KeyValuePair<string, ClipDescription> pair in ClipDescription.ReadAll())
            {
                AnimationClip clip = FindClip(ProjectPaths.Animations + pair.Key + ".fbx");
                if (clip == null)
                {
                    report.Warn("Animasi " + pair.Key + " tidak ditemukan.");
                    continue;
                }
                float length = pair.Value.length > 0f ? Mathf.Min(pair.Value.length, clip.length) : clip.length;
                entries.Add(new ClipEntry { name = pair.Key, clip = clip, length = length, loop = pair.Value.loop, hits = pair.Value.hits });
            }
            return entries.ToArray();
        }

        private static AnimationClip FindClip(string path)
        {
            foreach (UnityEngine.Object item in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (item is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.Ordinal)) return clip;
            }
            return null;
        }

        private static SoundEntry[] Sounds()
        {
            List<SoundEntry> entries = new List<SoundEntry>();
            foreach (string path in Files(ProjectPaths.Audio, "*.wav", "*.ogg"))
            {
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null) entries.Add(new SoundEntry { name = Path.GetFileNameWithoutExtension(path), clip = clip });
            }
            return entries.ToArray();
        }

        private static TextureEntry[] Textures()
        {
            List<TextureEntry> entries = new List<TextureEntry>();
            foreach (string path in Files(ProjectPaths.Interface, "*.png", "*.jpg"))
            {
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture != null) entries.Add(new TextureEntry { name = Path.GetFileNameWithoutExtension(path), texture = texture });
            }
            return entries.ToArray();
        }

        private static List<string> Files(string folder, params string[] patterns)
        {
            List<string> result = new List<string>();
            foreach (string pattern in patterns)
            {
                foreach (string file in Directory.GetFiles(folder, pattern, SearchOption.AllDirectories)) result.Add(file.Replace('\\', '/'));
            }
            result.Sort(StringComparer.Ordinal);
            return result;
        }
    }
}

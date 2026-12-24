using System.IO;
using UnityEditor;

namespace Lumenfall.EditorTools
{
    /// <summary>Semua lokasi berkas proyek dikumpulkan di sini supaya mudah dipindah.</summary>
    internal static class ProjectPaths
    {
        public const string Root = "Assets/_Lumenfall/";
        public const string Art = Root + "Art/";
        public const string Characters = Art + "Characters/";
        public const string Enemies = Art + "Enemies/";
        public const string Weapons = Art + "Weapons/";
        public const string Animations = Art + "Animations/";
        public const string Environment = Art + "Environment/";
        public const string Textures = Art + "Textures/";
        public const string Interface = Art + "UI/";
        public const string Audio = Root + "Audio/";
        public const string Data = Root + "Data/";
        public const string Fonts = Root + "Fonts/";
        public const string World = Root + "World/";
        public const string Settings = Root + "Settings/";
        public const string Theme = Root + "UI/";

        public const string Generated = Root + "Generated/";
        public const string Materials = Generated + "Materials/";
        public const string Prefabs = Generated + "Prefabs/";
        public const string Terrain = Generated + "Terrain/";
        public const string NatureShader = Generated + "Shaders/Nature.shader";
        public const string CrystalShader = Generated + "Shaders/Crystal.shader";
        public const string TerrainShader = Generated + "Shaders/Terrain.shader";

        public const string PipelineAsset = Settings + "LumenfallHDRP.asset";
        public const string VolumeProfile = Generated + "LumenfallVolume.asset";
        public const string StarMap = Generated + "Bintang.asset";
        public const string PanelSettings = Generated + "LumenfallPanel.asset";
        public const string Catalog = Root + "Resources/" + GameCatalog.ResourcePath + ".asset";
        public const string Scene = Root + "Scenes/Aurelis.unity";

        /// <summary>Membuat folder beserta induknya bila belum ada.</summary>
        public static void EnsureFolder(string path)
        {
            string folder = path.TrimEnd('/');
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        /// <summary>Menyimpan aset pada jalur tetap. Aset lama ditimpa isinya agar referensinya tidak putus.</summary>
        public static T Save<T>(T asset, string path) where T : UnityEngine.Object
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(asset, existing);
                existing.name = Path.GetFileNameWithoutExtension(path);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(asset);
                return existing;
            }
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}

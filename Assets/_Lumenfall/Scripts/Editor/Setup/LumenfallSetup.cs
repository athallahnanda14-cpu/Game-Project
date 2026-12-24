using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumenfall.EditorTools
{
    /// <summary>
    /// Menyiapkan proyek saat pertama kali dibuka: membuat shader, material, prefab, katalog,
    /// dan scene dari berkas sumber di folder Art, World, dan Data. Dapat diulang dari menu Tools.
    /// </summary>
    [InitializeOnLoad]
    public static class LumenfallSetup
    {
        /// <summary>Naikkan angka ini bila hasil penyiapan lama harus dibuat ulang.</summary>
        public const int Version = 3;

        private const string RanKey = "Lumenfall.Setup.Ran";

        static LumenfallSetup()
        {
            if (AssetDatabase.IsAssetImportWorkerProcess() || Application.isBatchMode) return;
            EditorApplication.delayCall += AutoRun;
        }

        private static void AutoRun()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += AutoRun;
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(RanKey, false) || IsReady()) return;
            SessionState.SetBool(RanKey, true);
            RunAll();
        }

        public static bool IsReady()
        {
            GameCatalog catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>(ProjectPaths.Catalog);
            return catalog != null && catalog.setupVersion == Version && File.Exists(ProjectPaths.Scene);
        }

        [MenuItem("Tools/Lumenfall/Bangun Ulang Semua", priority = 0)]
        private static void RebuildFromMenu()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Lumenfall", "Hentikan mode Play terlebih dahulu.", "Baik");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!EditorUtility.DisplayDialog("Lumenfall", "Material, prefab, dan scene Aurelis akan dibuat ulang dari berkas sumber. Perubahan manual pada scene itu akan hilang.", "Bangun Ulang", "Batal")) return;
            RunAll();
        }

        [MenuItem("Tools/Lumenfall/Buka Scene Permainan", priority = 1)]
        private static void OpenScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ProjectPaths.Scene);
        }

        /// <summary>
        /// Bila folder Art pernah terimpor tanpa aturan impor Lumenfall (misalnya saat skrip sedang gagal
        /// dikompilasi), kerangka dan nama klip akan salah. Keadaan itu dikenali lalu diimpor ulang.
        /// </summary>
        private static void VerifyImports(SetupReport report)
        {
            if (ImportsLookRight()) return;
            report.Line("  Aturan impor belum diterapkan, folder Art dan Audio diimpor ulang.");
            const ImportAssetOptions options = ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport;
            AssetDatabase.ImportAsset(ProjectPaths.Art.TrimEnd('/'), options);
            AssetDatabase.ImportAsset(ProjectPaths.Audio.TrimEnd('/'), options);
            if (!ImportsLookRight()) report.Warn("Model karakter tidak terimpor dengan susunan yang diharapkan.");
        }

        private static bool ImportsLookRight()
        {
            GameObject body = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectPaths.Characters + "Lyra/Lyra.fbx");
            if (body == null || body.transform.Find("Armature") == null) return false;
            foreach (Object item in AssetDatabase.LoadAllAssetsAtPath(ProjectPaths.Animations + "Walk.fbx"))
            {
                if (item is AnimationClip clip && clip.name == "Walk") return clip.isLooping;
            }
            return false;
        }

        /// <summary>Mengarahkan jendela Scene ke desa, karena sudut pandang bawaannya berada di bawah laut.</summary>
        private static void ShowVillage()
        {
            SceneView view = SceneView.lastActiveSceneView;
            Terrain ground = Terrain.activeTerrain;
            if (view == null || ground == null) return;
            Vector3 center = new Vector3(-70f, 0f, -470f);
            center.y = ground.transform.position.y + ground.SampleHeight(center) + 4f;
            view.LookAtDirect(center, Quaternion.Euler(20f, 20f, 0f), 34f);
        }

        /// <summary>Titik masuk untuk baris perintah: -executeMethod Lumenfall.EditorTools.LumenfallSetup.RunAll</summary>
        public static void RunAll()
        {
            SetupReport report = new SetupReport();
            List<PrefabEntry> prefabs = new List<PrefabEntry>();
            List<NatureEntry> nature = new List<NatureEntry>();
            TerrainData terrain = null;
            Material terrainMaterial = null;
            VolumeProfile profile = null;

            report.Step("Memeriksa hasil impor", 0.01f, () => VerifyImports(report));
            report.Step("Mengatur HDRP, DLSS, dan ray tracing", 0.02f, () => ProjectConfigurator.Apply(report));
            report.Step("Membuat shader vegetasi dan daratan", 0.10f, () => SurfaceShaderBuilder.Build(report));
            report.Step("Merakit karakter, musuh, dan senjata", 0.20f, () => prefabs = CharacterFactory.Build(report));
            report.Step("Merakit pohon, batu, dan bangunan", 0.40f, () => nature = NatureFactory.Build(report));
            report.Step("Membentuk daratan", 0.60f, () =>
            {
                terrain = TerrainFactory.BuildData();
                terrainMaterial = TerrainFactory.BuildMaterial();
            });
            report.Step("Mengatur langit, kabut, dan warna", 0.72f, () => profile = VolumeFactory.Build());
            report.Step("Menyusun scene Aurelis", 0.80f, () => SceneFactory.Build(report, terrain, terrainMaterial, profile, nature));
            report.Step("Mengisi katalog aset", 0.94f, () => CatalogFactory.Build(report, prefabs, nature, report.Succeeded ? Version : 0));
            AssetDatabase.SaveAssets();
            report.Finish();

            if (report.Succeeded)
            {
                ShowVillage();
                Debug.Log("[Lumenfall] Penyiapan selesai. Tekan tombol Play untuk mulai bermain.");
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("Lumenfall siap dimainkan", "Semua aset selesai dibuat dan scene Aurelis sudah terbuka.\n\nTekan tombol Play di bagian atas Editor untuk mulai bermain.", "Mulai");
                return;
            }
            string failed = string.Join("\n- ", report.Failures);
            Debug.LogError("[Lumenfall] Ada langkah penyiapan yang gagal. Rinciannya ada di " + SetupReport.Folder + "/setup.log");
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("Lumenfall", "Beberapa langkah belum berhasil:\n- " + failed + "\n\nRinciannya ada di Console dan " + SetupReport.Folder + "/setup.log. Setelah diperbaiki, jalankan Tools > Lumenfall > Bangun Ulang Semua.", "Baik");
        }
    }
}

using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Lumenfall.EditorTools
{
    /// <summary>Membuat berkas .exe Windows langsung dari menu.</summary>
    internal static class BuildMenu
    {
        private const string Output = "Builds/Lumenfall/Lumenfall.exe";

        [MenuItem("Tools/Lumenfall/Buat Versi Windows (.exe)", priority = 20)]
        private static void BuildWindows()
        {
            if (!LumenfallSetup.IsReady())
            {
                EditorUtility.DisplayDialog("Lumenfall", "Jalankan Bangun Ulang Semua terlebih dahulu.", "Baik");
                return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(Output));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ProjectPaths.Scene },
                locationPathName = Output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log("[Lumenfall] Versi Windows selesai: " + Path.GetFullPath(Output));
                EditorUtility.RevealInFinder(Output);
            }
            else
            {
                Debug.LogError("[Lumenfall] Build gagal dengan " + report.summary.totalErrors + " kesalahan. Lihat Console.");
            }
        }
    }
}

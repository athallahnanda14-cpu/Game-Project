using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Lumenfall.EditorTools
{
    /// <summary>Menjalankan langkah penyiapan satu per satu dan mencatat hasilnya ke Logs/Lumenfall.</summary>
    internal sealed class SetupReport
    {
        public const string Folder = "Logs/Lumenfall";

        private readonly StringBuilder text = new StringBuilder();
        private readonly List<string> failures = new List<string>();
        private readonly double started = EditorApplication.timeSinceStartup;

        public bool Succeeded => failures.Count == 0;
        public IReadOnlyList<string> Failures => failures;

        public SetupReport()
        {
            Line("Lumenfall - catatan penyiapan " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            Line("Unity " + Application.unityVersion + ", " + SystemInfo.graphicsDeviceName + ", " + SystemInfo.graphicsDeviceType + ", ray tracing " + (SystemInfo.supportsRayTracing ? "ada" : "tidak ada"));
        }

        public void Line(string message)
        {
            text.AppendLine(message);
        }

        public void Warn(string message)
        {
            text.AppendLine("  ! " + message);
            Debug.LogWarning("[Lumenfall] " + message);
        }

        /// <summary>Mencatat bagian yang gagal tanpa menghentikan langkah yang sedang berjalan.</summary>
        public void Fail(string message)
        {
            failures.Add(message);
            text.AppendLine("  [GAGAL] " + message);
            Debug.LogError("[Lumenfall] " + message);
        }

        /// <summary>Satu langkah yang gagal tidak menghentikan langkah berikutnya.</summary>
        public void Step(string title, float progress, Action action)
        {
            double begin = EditorApplication.timeSinceStartup;
            EditorUtility.DisplayProgressBar("Menyiapkan Lumenfall", title, progress);
            try
            {
                action();
                Line("[ok] " + title + " (" + (EditorApplication.timeSinceStartup - begin).ToString("0.0") + " dtk)");
            }
            catch (Exception exception)
            {
                failures.Add(title);
                Line("[GAGAL] " + title + "\n" + exception);
                Debug.LogError("[Lumenfall] Langkah \"" + title + "\" gagal.");
                Debug.LogException(exception);
            }
            Write();
        }

        public void Write()
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Folder + "/setup.log", text.ToString());
        }

        public void Finish()
        {
            EditorUtility.ClearProgressBar();
            Line((Succeeded ? "Selesai" : "Selesai dengan " + failures.Count + " langkah gagal") + " dalam " + (EditorApplication.timeSinceStartup - started).ToString("0") + " detik");
            Write();
        }
    }
}

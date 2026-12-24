using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Lumenfall
{
    /// <summary>
    /// Menulis peringatan dan error ke Logs/LumenfallConsole.log di folder proyek supaya
    /// masalah mudah dibagikan dan ditelusuri tanpa menyalin isi Console satu per satu.
    /// </summary>
    public static class Diagnostics
    {
        private const int MaxEntries = 400;

        private static readonly object Gate = new object();
        private static string path;
        private static int entries;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Begin()
        {
            try
            {
                string root = Application.isEditor ? Path.GetDirectoryName(Application.dataPath) : Application.persistentDataPath;
                string folder = Path.Combine(root ?? ".", "Logs");
                Directory.CreateDirectory(folder);
                path = Path.Combine(folder, "LumenfallConsole.log");
                entries = 0;
                StringBuilder header = new StringBuilder();
                header.AppendLine("Lumenfall " + Application.version + " | Unity " + Application.unityVersion);
                header.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                header.AppendLine(SystemInfo.graphicsDeviceName + " | " + SystemInfo.graphicsDeviceVersion);
                header.AppendLine("Ray tracing: " + SystemInfo.supportsRayTracing + " | VRAM: " + SystemInfo.graphicsMemorySize + " MB");
                header.AppendLine(new string('-', 60));
                File.WriteAllText(path, header.ToString());
                Application.logMessageReceivedThreaded -= OnLog;
                Application.logMessageReceivedThreaded += OnLog;
            }
            catch (IOException)
            {
                path = null;
            }
            catch (UnauthorizedAccessException)
            {
                path = null;
            }
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Log && !message.StartsWith("[Lumenfall]", StringComparison.Ordinal)) return;
            lock (Gate)
            {
                if (path == null || entries >= MaxEntries) return;
                entries++;
                try
                {
                    string body = "[" + type + "] " + message + Environment.NewLine;
                    if (type != LogType.Log && !string.IsNullOrEmpty(stack)) body += stack + Environment.NewLine;
                    File.AppendAllText(path, body);
                }
                catch (IOException)
                {
                    path = null;
                }
            }
        }
    }
}

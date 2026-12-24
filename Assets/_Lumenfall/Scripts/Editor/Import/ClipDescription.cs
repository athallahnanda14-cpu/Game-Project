using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace Lumenfall.EditorTools
{
    /// <summary>Isi clips.json: panjang klip, apakah berulang, dan detik saat serangan mengenai sasaran.</summary>
    internal sealed class ClipDescription
    {
        public string name;
        public float length;
        public bool loop;
        public float[] hits = Array.Empty<float>();

        private static readonly Regex Entry = new Regex("\"(?<name>\\w+)\"\\s*:\\s*\\{(?<body>[^{}]*)\\}", RegexOptions.Singleline);
        private static readonly Regex Length = new Regex("\"length\"\\s*:\\s*(?<value>[-0-9.eE]+)");
        private static readonly Regex Loop = new Regex("\"loop\"\\s*:\\s*(?<value>true|false)");
        private static readonly Regex Hits = new Regex("\"hits\"\\s*:\\s*\\[(?<value>[^\\]]*)\\]", RegexOptions.Singleline);

        /// <summary>JsonUtility tidak mendukung kamus, jadi berkas sederhana ini dibaca dengan pola teks.</summary>
        public static Dictionary<string, ClipDescription> ReadAll()
        {
            Dictionary<string, ClipDescription> result = new Dictionary<string, ClipDescription>();
            string path = ProjectPaths.Animations + "clips.json";
            if (!File.Exists(path)) return result;
            foreach (Match match in Entry.Matches(File.ReadAllText(path)))
            {
                string body = match.Groups["body"].Value;
                ClipDescription clip = new ClipDescription { name = match.Groups["name"].Value };
                Match length = Length.Match(body);
                if (length.Success) clip.length = float.Parse(length.Groups["value"].Value, CultureInfo.InvariantCulture);
                Match loop = Loop.Match(body);
                clip.loop = loop.Success && loop.Groups["value"].Value == "true";
                Match hits = Hits.Match(body);
                if (hits.Success) clip.hits = ParseList(hits.Groups["value"].Value);
                result[clip.name] = clip;
            }
            return result;
        }

        private static float[] ParseList(string text)
        {
            string[] parts = text.Split(new[] { ',', ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            float[] values = new float[parts.Length];
            for (int i = 0; i < parts.Length; i++) values[i] = float.Parse(parts[i], CultureInfo.InvariantCulture);
            return values;
        }
    }
}

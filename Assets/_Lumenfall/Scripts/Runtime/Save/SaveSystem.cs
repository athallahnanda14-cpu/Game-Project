using System;
using System.IO;
using UnityEngine;

namespace Lumenfall
{
    /// <summary>Menyimpan kemajuan ke berkas JSON dengan salinan cadangan.</summary>
    public sealed class SaveSystem
    {
        private const string FileName = "lumenfall_save.json";

        public SaveData Data { get; private set; } = new SaveData();
        public bool Exists => File.Exists(FilePath);

        /// <summary>Folder simpanan. Uji otomatis memindahkannya supaya kemajuan pemain tidak tersentuh.</summary>
        public static string Folder { get; set; }

        private static string FilePath => Path.Combine(string.IsNullOrEmpty(Folder) ? Application.persistentDataPath : Folder, FileName);
        private static string BackupPath => FilePath + ".bak";
        private static string PreviousPath => FilePath + ".lama";

        public bool Load()
        {
            return TryRead(FilePath) || TryRead(BackupPath);
        }

        private bool TryRead(string path)
        {
            if (!File.Exists(path)) return false;
            try
            {
                SaveData loaded = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (loaded == null || loaded.characters == null || loaded.characters.Count == 0) return false;
                Data = loaded;
                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is ArgumentException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning("[Lumenfall] Berkas simpanan tidak terbaca: " + exception.Message);
                return false;
            }
        }

        public void Write()
        {
            try
            {
                string json = JsonUtility.ToJson(Data, true);
                string temporary = FilePath + ".tmp";
                File.WriteAllText(temporary, json);
                if (File.Exists(FilePath)) File.Copy(FilePath, BackupPath, true);
                File.Copy(temporary, FilePath, true);
                File.Delete(temporary);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning("[Lumenfall] Gagal menyimpan: " + exception.Message);
            }
        }

        /// <summary>Memulai petualangan baru. Simpanan sebelumnya disalin ke berkas .lama supaya masih bisa dipulihkan.</summary>
        public void StartNew()
        {
            try
            {
                if (File.Exists(FilePath)) File.Copy(FilePath, PreviousPath, true);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning("[Lumenfall] Simpanan lama tidak tersalin: " + exception.Message);
            }
            Data = new SaveData();
        }
    }
}

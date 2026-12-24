using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumenfall
{
    [Serializable]
    public sealed class PrefabEntry
    {
        public string name;
        public GameObject prefab;
    }

    [Serializable]
    public sealed class ClipEntry
    {
        public string name;
        public AnimationClip clip;
        public float length;
        public bool loop;
        public float[] hits;
    }

    [Serializable]
    public sealed class SoundEntry
    {
        public string name;
        public AudioClip clip;
    }

    [Serializable]
    public sealed class TextureEntry
    {
        public string name;
        public Texture2D texture;
    }

    [Serializable]
    public sealed class NatureLod
    {
        public Mesh mesh;
        public Material[] materials;
    }

    [Serializable]
    public sealed class NatureEntry
    {
        public string name;
        public string kind;
        public GameObject prefab;
        public NatureLod[] lods;
        public Vector3 boundsMin;
        public Vector3 boundsMax;
    }

    /// <summary>
    /// Daftar semua aset yang dipakai saat permainan berjalan. Berkas asetnya dibuat otomatis
    /// oleh menu Tools/Lumenfall sehingga tidak ada referensi yang perlu diisi dengan tangan.
    /// </summary>
    public sealed class GameCatalog : ScriptableObject
    {
        public const string ResourcePath = "LumenfallCatalog";

        /// <summary>Versi penyiapan yang membuat berkas ini; dipakai Editor untuk tahu kapan harus membangun ulang.</summary>
        public int setupVersion;

        [Header("Data")]
        public TextAsset characters;
        public TextAsset weapons;
        public TextAsset enemies;
        public TextAsset banners;
        public TextAsset story;
        public TextAsset world;

        [Header("Dunia")]
        public TextAsset placements;
        public TextAsset vegetation;
        public TextAsset worldInfo;
        public Texture2D worldMap;

        [Header("Aset")]
        public PrefabEntry[] prefabs = Array.Empty<PrefabEntry>();
        public ClipEntry[] clips = Array.Empty<ClipEntry>();
        public NatureEntry[] nature = Array.Empty<NatureEntry>();
        public SoundEntry[] sounds = Array.Empty<SoundEntry>();
        public TextureEntry[] textures = Array.Empty<TextureEntry>();

        [Header("Render")]
        public Shader vfxShader;
        public Material vfxMaterial;

        [Header("UI")]
        public PanelSettings panelSettings;
        public StyleSheet styleSheet;
        public Font bodyFont;
        public Font titleFont;

        private Dictionary<string, GameObject> prefabMap;
        private Dictionary<string, ClipEntry> clipMap;
        private Dictionary<string, NatureEntry> natureMap;
        private Dictionary<string, AudioClip> soundMap;
        private Dictionary<string, Texture2D> textureMap;

        private static GameCatalog instance;

        public static GameCatalog Instance
        {
            get
            {
                if (instance == null) instance = Resources.Load<GameCatalog>(ResourcePath);
                return instance;
            }
        }

        private void OnEnable()
        {
            prefabMap = null;
            clipMap = null;
            natureMap = null;
            soundMap = null;
            textureMap = null;
        }

        public GameDatabase CreateDatabase()
        {
            return new GameDatabase(characters.text, weapons.text, enemies.text, banners.text, story.text, world.text);
        }

        public GameObject Prefab(string name)
        {
            if (prefabMap == null)
            {
                prefabMap = new Dictionary<string, GameObject>();
                foreach (PrefabEntry entry in prefabs) prefabMap[entry.name] = entry.prefab;
            }
            return name != null && prefabMap.TryGetValue(name, out GameObject value) ? value : null;
        }

        public ClipEntry Clip(string name)
        {
            if (clipMap == null)
            {
                clipMap = new Dictionary<string, ClipEntry>();
                foreach (ClipEntry entry in clips) clipMap[entry.name] = entry;
            }
            return name != null && clipMap.TryGetValue(name, out ClipEntry value) ? value : null;
        }

        public NatureEntry Nature(string name)
        {
            if (natureMap == null)
            {
                natureMap = new Dictionary<string, NatureEntry>();
                foreach (NatureEntry entry in nature) natureMap[entry.name] = entry;
            }
            return name != null && natureMap.TryGetValue(name, out NatureEntry value) ? value : null;
        }

        public AudioClip Sound(string name)
        {
            if (soundMap == null)
            {
                soundMap = new Dictionary<string, AudioClip>();
                foreach (SoundEntry entry in sounds) soundMap[entry.name] = entry.clip;
            }
            return name != null && soundMap.TryGetValue(name, out AudioClip value) ? value : null;
        }

        public Texture2D Texture(string name)
        {
            if (textureMap == null)
            {
                textureMap = new Dictionary<string, Texture2D>();
                foreach (TextureEntry entry in textures) textureMap[entry.name] = entry.texture;
            }
            return name != null && textureMap.TryGetValue(name, out Texture2D value) ? value : null;
        }
    }
}

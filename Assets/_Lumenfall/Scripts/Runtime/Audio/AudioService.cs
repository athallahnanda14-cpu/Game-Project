using System.Collections.Generic;
using UnityEngine;

namespace Lumenfall
{
    /// <summary>Efek suara dengan kolam AudioSource serta musik latar yang berganti halus.</summary>
    public sealed class AudioService : MonoBehaviour
    {
        private const int Voices = 28;

        private readonly List<AudioSource> voices = new List<AudioSource>();
        private readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        private readonly Dictionary<string, AudioSource> loops = new Dictionary<string, AudioSource>();
        private readonly Dictionary<string, float> loopTargets = new Dictionary<string, float>();
        private AudioSource musicA;
        private AudioSource musicB;
        private AudioSource interfaceSource;
        private bool useA;
        private string currentMusic = string.Empty;
        private float duck;
        private int nextVoice;

        public float MasterVolume { get; set; } = 0.9f;
        public float MusicVolume { get; set; } = 0.6f;
        public float EffectVolume { get; set; } = 0.9f;

        private void Awake()
        {
            for (int i = 0; i < Voices; i++)
            {
                AudioSource source = CreateSource("Voice " + i);
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 4f;
                source.maxDistance = 42f;
                source.dopplerLevel = 0f;
                voices.Add(source);
            }
            interfaceSource = CreateSource("Interface");
            interfaceSource.ignoreListenerPause = true;
            musicA = CreateSource("Music A");
            musicB = CreateSource("Music B");
            musicA.loop = musicB.loop = true;
            musicA.volume = musicB.volume = 0f;
        }

        private AudioSource CreateSource(string sourceName)
        {
            GameObject child = new GameObject(sourceName);
            child.transform.SetParent(transform, false);
            AudioSource source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            return source;
        }

        private static AudioClip Resolve(string key)
        {
            GameCatalog catalog = GameCatalog.Instance;
            AudioClip direct = catalog.Sound(key);
            if (direct != null) return direct;
            int count = 0;
            while (count < 8 && catalog.Sound(key + (count + 1)) != null) count++;
            return count > 0 ? catalog.Sound(key + Random.Range(1, count + 1)) : null;
        }

        /// <summary>Memutar suara di dunia. Nama tanpa angka memilih variasi secara acak.</summary>
        public void Play(string key, Vector3 position, float volume = 1f, float pitch = 1f, float variance = 0.07f)
        {
            if (string.IsNullOrEmpty(key)) return;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(key, out float last) && now - last < 0.028f) return;
            AudioClip clip = Resolve(key);
            if (clip == null) return;
            lastPlayed[key] = now;
            AudioSource source = voices[nextVoice];
            for (int i = 0; i < voices.Count; i++)
            {
                AudioSource candidate = voices[(nextVoice + i) % voices.Count];
                if (candidate.isPlaying) continue;
                source = candidate;
                nextVoice = (nextVoice + i) % voices.Count;
                break;
            }
            nextVoice = (nextVoice + 1) % voices.Count;
            source.transform.position = position;
            source.clip = clip;
            source.volume = Mathf.Clamp01(volume * EffectVolume * MasterVolume);
            source.pitch = pitch * Random.Range(1f - variance, 1f + variance);
            source.Play();
        }

        public void PlayInterface(string key, float volume = 0.8f, float pitch = 1f)
        {
            AudioClip clip = Resolve(key);
            if (clip == null) return;
            interfaceSource.pitch = pitch;
            interfaceSource.PlayOneShot(clip, volume * EffectVolume * MasterVolume);
        }

        /// <summary>Suara lingkungan yang berulang (angin, ombak, malam) dengan volume target.</summary>
        public void SetLoop(string key, float volume)
        {
            loopTargets[key] = volume;
            if (loops.ContainsKey(key) || volume <= 0f) return;
            AudioClip clip = Resolve(key);
            if (clip == null) return;
            AudioSource source = CreateSource("Loop " + key);
            source.clip = clip;
            source.loop = true;
            source.volume = 0f;
            source.time = Random.Range(0f, clip.length * 0.9f);
            source.Play();
            loops[key] = source;
        }

        public void SetMusic(string key)
        {
            if (key == currentMusic) return;
            currentMusic = key ?? string.Empty;
            useA = !useA;
            AudioSource next = useA ? musicA : musicB;
            AudioClip clip = Resolve(key);
            next.clip = clip;
            next.volume = 0f;
            if (clip != null) next.Play();
        }

        /// <summary>Mengecilkan musik sesaat supaya momen penting terdengar jelas.</summary>
        public void Duck(float amount, float seconds)
        {
            duck = Mathf.Max(duck, amount);
            duckRelease = 1f / Mathf.Max(seconds, 0.05f);
        }

        private float duckRelease = 1f;

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            duck = Mathf.MoveTowards(duck, 0f, dt * duckRelease * 0.5f);
            float level = MusicVolume * MasterVolume * (1f - duck);
            Fade(musicA, useA ? level : 0f, dt);
            Fade(musicB, useA ? 0f : level, dt);
            foreach (KeyValuePair<string, AudioSource> loop in loops)
            {
                float target = loopTargets.TryGetValue(loop.Key, out float value) ? value : 0f;
                loop.Value.volume = Mathf.MoveTowards(loop.Value.volume, target * EffectVolume * MasterVolume, dt * 0.35f);
            }
        }

        private static void Fade(AudioSource source, float target, float dt)
        {
            source.volume = Mathf.MoveTowards(source.volume, target, dt * 0.55f);
            if (source.volume <= 0.0001f && target <= 0f && source.isPlaying) source.Stop();
        }
    }
}

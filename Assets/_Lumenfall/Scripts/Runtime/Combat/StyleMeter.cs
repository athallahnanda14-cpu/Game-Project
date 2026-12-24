using System.Collections.Generic;
using UnityEngine;

namespace Lumenfall
{
    /// <summary>
    /// Penilaian gaya bertarung dari D sampai SSS. Variasi jurus, parry, dan elakan sempurna
    /// menaikkan nilai; mengulang jurus yang sama hampir tidak memberi poin.
    /// </summary>
    public sealed class StyleMeter : MonoBehaviour
    {
        public static readonly string[] Ranks = { "D", "C", "B", "A", "S", "SS", "SSS" };
        public static readonly string[] Titles = { "Dasar", "Cakap", "Berani", "Anggun", "Spektakuler", "Surgawi", "Sang Legenda" };

        private readonly Queue<string> recent = new Queue<string>();
        private float comboTimer;

        public float Points { get; private set; }
        public int Hits { get; private set; }
        public int Rank => Mathf.Clamp((int)(Points / 100f), 0, Ranks.Length - 1);
        public float RankProgress => Rank >= Ranks.Length - 1 ? Mathf.Clamp01((Points - (Ranks.Length - 1) * 100f) / 100f) : Points % 100f / 100f;
        public bool Active => comboTimer > 0f;
        public string LastAction { get; private set; } = string.Empty;

        /// <summary>Bonus kerusakan kecil sebagai hadiah bertarung dengan gaya.</summary>
        public float DamageBonus => Rank * 0.03f;

        public void RegisterHit(string move, float value)
        {
            int repeats = 0;
            foreach (string item in recent) if (item == move) repeats++;
            recent.Enqueue(move);
            while (recent.Count > 6) recent.Dequeue();
            float freshness = 1f / (1f + repeats * 1.4f);
            Points = Mathf.Min(799f, Points + value * freshness);
            Hits++;
            comboTimer = 4.2f;
        }

        public void RegisterFlair(string label, float value)
        {
            Points = Mathf.Min(799f, Points + value);
            comboTimer = 5f;
            LastAction = label;
        }

        public void RegisterDamageTaken()
        {
            Points = Mathf.Max(0f, Points * 0.55f - 20f);
        }

        private void Update()
        {
            if (Game.Instance == null || Game.Instance.Mode != GameMode.Playing) return;
            float dt = Time.deltaTime;
            comboTimer -= dt;
            float decay = comboTimer > 2f ? 4f + Rank * 3f : 26f + Rank * 12f;
            Points = Mathf.Max(0f, Points - decay * dt);
            if (comboTimer > 0f) return;
            Hits = 0;
            LastAction = string.Empty;
            recent.Clear();
        }
    }
}

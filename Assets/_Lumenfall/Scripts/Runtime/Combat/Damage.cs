using UnityEngine;

namespace Lumenfall
{
    /// <summary>Satu benturan serangan yang dikirim ke korban.</summary>
    public struct HitInfo
    {
        public Combatant Attacker;
        public float Attack;
        public float Multiplier;
        public float CritRate;
        public float CritDamage;
        public float ElementBonus;
        public float DamageBonus;
        public Element Element;
        public bool ApplyElement;
        public HitWeight Weight;
        public float Poise;
        public float Break;
        public Vector3 Direction;
        public Vector3 Point;
        public float Push;
        public float Launch;
        public float HitStop;
        public float Shake;
        public bool Unparryable;
        public bool Unblockable;
        public bool FromSkill;
        public string Sound;
    }

    public enum HitOutcome
    {
        Missed,
        Hit,
        Critical,
        Blocked,
        Parried,
        Dodged,
        Killed
    }

    public struct HitResult
    {
        public HitOutcome Outcome;
        public float Damage;
        public Reaction Reaction;

        public bool Landed => Outcome == HitOutcome.Hit || Outcome == HitOutcome.Critical || Outcome == HitOutcome.Killed;

        public static readonly HitResult Missed = new HitResult { Outcome = HitOutcome.Missed };
    }

    /// <summary>Rumus kerusakan dan reaksi elemen. Murni perhitungan sehingga mudah diuji.</summary>
    public static class DamageFormula
    {
        public static float LevelScale(int level)
        {
            return 1f + (Mathf.Max(level, 1) - 1) * 0.085f;
        }

        public static float DefenseMultiplier(float defense)
        {
            return 100f / (100f + Mathf.Max(defense, 0f));
        }

        public static float Compute(in HitInfo hit, float defense, float vulnerability, float reactionMultiplier, bool critical, float variance)
        {
            float value = hit.Attack * hit.Multiplier;
            value *= 1f + hit.DamageBonus + hit.ElementBonus;
            value *= DefenseMultiplier(defense) * vulnerability * reactionMultiplier;
            if (critical) value *= 1f + hit.CritDamage;
            return Mathf.Max(1f, Mathf.Round(value * variance));
        }

        public static Reaction React(Element aura, Element incoming)
        {
            if (aura == Element.None || incoming == Element.None || aura == incoming) return Reaction.None;
            if (aura == Element.Ventus || incoming == Element.Ventus)
            {
                return aura == Element.Ignis || incoming == Element.Ignis ? Reaction.Blaze : Reaction.Swirl;
            }
            if (Pair(aura, incoming, Element.Ignis, Element.Aqua)) return Reaction.Steam;
            if (Pair(aura, incoming, Element.Ignis, Element.Glacies)) return Reaction.Melt;
            if (Pair(aura, incoming, Element.Aqua, Element.Glacies)) return Reaction.Freeze;
            if (Pair(aura, incoming, Element.Lux, Element.Umbra)) return Reaction.Eclipse;
            return Reaction.Resonance;
        }

        public static float ReactionMultiplier(Reaction reaction)
        {
            switch (reaction)
            {
                case Reaction.Steam: return 1.6f;
                case Reaction.Melt: return 1.8f;
                case Reaction.Freeze: return 1.15f;
                case Reaction.Swirl: return 1.25f;
                case Reaction.Blaze: return 1.35f;
                case Reaction.Eclipse: return 1.7f;
                case Reaction.Resonance: return 1.2f;
                default: return 1f;
            }
        }

        public static string ReactionName(Reaction reaction)
        {
            switch (reaction)
            {
                case Reaction.Steam: return "Uap";
                case Reaction.Melt: return "Leleh";
                case Reaction.Freeze: return "Beku";
                case Reaction.Swirl: return "Pusaran";
                case Reaction.Blaze: return "Kobaran";
                case Reaction.Eclipse: return "Gerhana";
                case Reaction.Resonance: return "Resonansi";
                default: return string.Empty;
            }
        }

        private static bool Pair(Element a, Element b, Element x, Element y)
        {
            return (a == x && b == y) || (a == y && b == x);
        }
    }

    public static class ElementPalette
    {
        public static Color Of(Element element)
        {
            switch (element)
            {
                case Element.Lux: return new Color(1f, 0.86f, 0.45f);
                case Element.Ignis: return new Color(1f, 0.38f, 0.20f);
                case Element.Umbra: return new Color(0.68f, 0.36f, 1f);
                case Element.Aqua: return new Color(0.24f, 0.72f, 1f);
                case Element.Ventus: return new Color(0.36f, 1f, 0.68f);
                case Element.Glacies: return new Color(0.62f, 0.93f, 1f);
                default: return new Color(0.94f, 0.96f, 1f);
            }
        }

        public static string NameOf(Element element)
        {
            switch (element)
            {
                case Element.Lux: return "Lux";
                case Element.Ignis: return "Ignis";
                case Element.Umbra: return "Umbra";
                case Element.Aqua: return "Aqua";
                case Element.Ventus: return "Ventus";
                case Element.Glacies: return "Glacies";
                default: return "Fisik";
            }
        }
    }
}

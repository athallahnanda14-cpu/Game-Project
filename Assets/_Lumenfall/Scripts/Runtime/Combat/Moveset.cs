using System.Collections.Generic;

namespace Lumenfall
{
    /// <summary>Satu langkah serangan: klip, kekuatan, jangkauan, dan jendela pembatalannya.</summary>
    public sealed class AttackStep
    {
        public string Clip;
        public float Speed = 1f;
        public float Multiplier = 1f;
        public float Poise = 14f;
        public float Break = 5f;
        public float Reach = 2.6f;
        public float Angle = 150f;
        public float Height = 2.4f;
        public float Lunge = 3.4f;
        public float Step = 0.7f;
        public float Push = 2.2f;
        public float Launch;
        public float HitStop = 0.05f;
        public float Shake = 0.22f;
        public float Chain = 0.12f;
        public float Exit = 0.34f;
        public float Trail = 0.10f;
        public HitWeight Weight = HitWeight.Light;
        public bool Projectile;
        public string Swing = "swing_light";
        public string Impact = "hit_cut";
    }

    public sealed class Moveset
    {
        public string Idle;
        public AttackStep[] Ground;
        public AttackStep[] Air;
        public AttackStep Charged;
        public AttackStep Launcher;
        public AttackStep Counter;
        public AttackStep Finisher;
        public AttackStep PlungeLand;
        public string Skill;
        public string Ultimate;
        public string ParryReady;
        public string ParryHit;
        public string Show;
        public float SkillStep;
    }

    /// <summary>Kumpulan jurus untuk tiap jenis senjata. Angka di sini mengatur rasa pertarungan.</summary>
    public static class MovesetLibrary
    {
        private static readonly Dictionary<WeaponKind, Moveset> Sets = new Dictionary<WeaponKind, Moveset>
        {
            { WeaponKind.Sword, BuildSword() },
            { WeaponKind.Greatsword, BuildGreatsword() },
            { WeaponKind.Polearm, BuildPolearm() },
            { WeaponKind.Tome, BuildTome() }
        };

        public static Moveset For(WeaponKind kind)
        {
            return Sets[kind];
        }

        private static Moveset BuildSword()
        {
            return new Moveset
            {
                Idle = "SwordIdle",
                Skill = "SwordSkill",
                Ultimate = "SwordUlt",
                ParryReady = "ParryReady",
                ParryHit = "ParryHit",
                Show = "SwordShow",
                SkillStep = 2.4f,
                Ground = new[]
                {
                    new AttackStep { Clip = "SwordAtk1", Multiplier = 0.62f, Chain = 0.10f, Exit = 0.26f },
                    new AttackStep { Clip = "SwordAtk2", Multiplier = 0.64f, Chain = 0.10f, Exit = 0.26f },
                    new AttackStep { Clip = "SwordAtk3", Multiplier = 0.44f, Chain = 0.12f, Exit = 0.30f, Angle = 200f, Swing = "swing_medium" },
                    new AttackStep { Clip = "SwordAtk4", Multiplier = 0.86f, Chain = 0.13f, Exit = 0.30f, Weight = HitWeight.Medium, HitStop = 0.07f, Reach = 3.0f, Lunge = 4.4f },
                    new AttackStep
                    {
                        Clip = "SwordAtk5", Multiplier = 1.55f, Poise = 32f, Break = 14f, Chain = 0.22f, Exit = 0.42f, Reach = 3.1f, Angle = 220f,
                        Weight = HitWeight.Heavy, HitStop = 0.11f, Shake = 0.5f, Push = 6.5f, Launch = 3.2f, Swing = "swing_heavy", Impact = "hit_heavy"
                    }
                },
                Air = new[]
                {
                    new AttackStep { Clip = "SwordAir1", Multiplier = 0.58f, Chain = 0.09f, Exit = 0.22f, Launch = 2.6f, Push = 0.4f, Height = 3f, Lunge = 3.8f, Step = 0.3f },
                    new AttackStep { Clip = "SwordAir2", Multiplier = 0.60f, Chain = 0.09f, Exit = 0.22f, Launch = 2.6f, Push = 0.4f, Height = 3f, Lunge = 3.8f, Step = 0.3f },
                    new AttackStep
                    {
                        Clip = "SwordAir3", Multiplier = 0.95f, Poise = 24f, Break = 9f, Chain = 0.16f, Exit = 0.26f, Launch = 3.4f, Push = 1.2f, Height = 3.2f, Angle = 260f,
                        Weight = HitWeight.Medium, HitStop = 0.08f, Lunge = 3.8f, Swing = "swing_medium"
                    }
                },
                Charged = new AttackStep
                {
                    Clip = "SwordCharged", Multiplier = 1.05f, Poise = 28f, Break = 16f, Reach = 3.8f, Angle = 210f, Lunge = 5.5f, Step = 1.8f, Chain = 0.14f, Exit = 0.34f,
                    Weight = HitWeight.Heavy, HitStop = 0.09f, Shake = 0.45f, Push = 4.5f, Swing = "swing_heavy", Impact = "hit_heavy"
                },
                Launcher = new AttackStep
                {
                    Clip = "SwordLauncher", Multiplier = 0.95f, Poise = 40f, Break = 8f, Reach = 2.9f, Angle = 190f, Height = 3.4f, Launch = 9.6f, Push = 0.5f, Lunge = 4.0f, Chain = 0.12f,
                    Exit = 0.30f, Weight = HitWeight.Medium, HitStop = 0.08f, Shake = 0.35f, Swing = "swing_medium"
                },
                Counter = new AttackStep
                {
                    Clip = "Counter", Multiplier = 2.4f, Poise = 60f, Break = 26f, Reach = 3.6f, Angle = 220f, Lunge = 7f, Step = 2.2f, Chain = 0.18f, Exit = 0.34f,
                    Weight = HitWeight.Heavy, HitStop = 0.15f, Shake = 0.7f, Push = 5f, Swing = "swing_heavy", Impact = "hit_heavy"
                },
                Finisher = new AttackStep
                {
                    Clip = "Finisher", Multiplier = 7.5f, Poise = 100f, Reach = 4.2f, Angle = 360f, Lunge = 6f, Chain = 0.6f, Exit = 0.8f,
                    Weight = HitWeight.Finisher, HitStop = 0.24f, Shake = 1.1f, Push = 8f, Launch = 5f, Swing = "swing_heavy", Impact = "hit_finisher"
                },
                PlungeLand = new AttackStep
                {
                    Clip = "PlungeLand", Multiplier = 1.5f, Poise = 45f, Break = 14f, Reach = 3.9f, Angle = 360f, Height = 2.6f, Launch = 4.6f, Push = 4f, Chain = 0.28f, Exit = 0.40f,
                    Weight = HitWeight.Heavy, HitStop = 0.11f, Shake = 0.75f, Impact = "hit_heavy"
                }
            };
        }

        private static Moveset BuildGreatsword()
        {
            return new Moveset
            {
                Idle = "GreatIdle",
                Skill = "GreatSkill",
                Ultimate = "GreatUlt",
                ParryReady = "GreatParryReady",
                ParryHit = "GreatParryHit",
                Show = "GreatShow",
                SkillStep = 1.6f,
                Ground = new[]
                {
                    new AttackStep
                    {
                        Clip = "GreatAtk1", Speed = 1.18f, Multiplier = 1.10f, Poise = 26f, Break = 9f, Reach = 3.3f, Angle = 200f, Chain = 0.16f, Exit = 0.40f, Trail = 0.13f,
                        Weight = HitWeight.Medium, HitStop = 0.09f, Shake = 0.42f, Push = 3.4f, Swing = "swing_heavy", Impact = "hit_heavy"
                    },
                    new AttackStep
                    {
                        Clip = "GreatAtk2", Speed = 1.18f, Multiplier = 1.15f, Poise = 26f, Break = 9f, Reach = 3.3f, Angle = 200f, Chain = 0.16f, Exit = 0.40f, Trail = 0.13f,
                        Weight = HitWeight.Medium, HitStop = 0.09f, Shake = 0.42f, Push = 3.4f, Swing = "swing_heavy", Impact = "hit_heavy"
                    },
                    new AttackStep
                    {
                        Clip = "GreatAtk3", Speed = 1.15f, Multiplier = 1.45f, Poise = 36f, Break = 13f, Reach = 3.5f, Angle = 240f, Chain = 0.18f, Exit = 0.44f, Trail = 0.14f,
                        Weight = HitWeight.Heavy, HitStop = 0.11f, Shake = 0.55f, Push = 5f, Swing = "swing_heavy", Impact = "hit_heavy"
                    },
                    new AttackStep
                    {
                        Clip = "GreatAtk4", Speed = 1.12f, Multiplier = 1.35f, Poise = 46f, Break = 16f, Reach = 3.9f, Angle = 300f, Chain = 0.26f, Exit = 0.52f, Trail = 0.15f,
                        Weight = HitWeight.Heavy, HitStop = 0.13f, Shake = 0.8f, Push = 7f, Launch = 4f, Swing = "swing_heavy", Impact = "hit_heavy"
                    }
                },
                Air = new[]
                {
                    new AttackStep
                    {
                        Clip = "GreatAir1", Speed = 1.1f, Multiplier = 0.98f, Poise = 24f, Break = 8f, Reach = 3.3f, Angle = 230f, Height = 3.2f, Launch = 3.0f, Push = 0.6f, Chain = 0.12f, Exit = 0.24f,
                        Weight = HitWeight.Medium, HitStop = 0.08f, Shake = 0.35f, Lunge = 3.6f, Swing = "swing_heavy", Impact = "hit_heavy"
                    },
                    new AttackStep
                    {
                        Clip = "GreatAir2", Speed = 1.1f, Multiplier = 1.20f, Poise = 32f, Break = 11f, Reach = 3.5f, Angle = 280f, Height = 3.4f, Launch = 3.6f, Push = 1.4f, Chain = 0.16f, Exit = 0.28f,
                        Weight = HitWeight.Heavy, HitStop = 0.10f, Shake = 0.45f, Lunge = 3.6f, Swing = "swing_heavy", Impact = "hit_heavy"
                    }
                },
                Charged = new AttackStep
                {
                    Clip = "GreatCharged", Speed = 1.25f, Multiplier = 3.1f, Poise = 80f, Break = 34f, Reach = 4.3f, Angle = 220f, Lunge = 5f, Step = 1.6f, Chain = 0.24f, Exit = 0.50f, Trail = 0.16f,
                    Weight = HitWeight.Heavy, HitStop = 0.17f, Shake = 1f, Push = 8f, Launch = 4.5f, Swing = "swing_heavy", Impact = "hit_finisher"
                },
                Launcher = new AttackStep
                {
                    Clip = "GreatLauncher", Speed = 1.15f, Multiplier = 1.35f, Poise = 60f, Break = 12f, Reach = 3.4f, Angle = 200f, Height = 3.6f, Launch = 10f, Push = 0.5f, Lunge = 4f, Chain = 0.14f, Exit = 0.36f,
                    Weight = HitWeight.Heavy, HitStop = 0.10f, Shake = 0.5f, Swing = "swing_heavy", Impact = "hit_heavy"
                },
                Counter = new AttackStep
                {
                    Clip = "GreatCounter", Speed = 1.1f, Multiplier = 3.2f, Poise = 90f, Break = 36f, Reach = 4.0f, Angle = 240f, Lunge = 6.5f, Step = 2f, Chain = 0.22f, Exit = 0.44f,
                    Weight = HitWeight.Heavy, HitStop = 0.18f, Shake = 0.95f, Push = 7f, Launch = 3.4f, Swing = "swing_heavy", Impact = "hit_finisher"
                },
                Finisher = new AttackStep
                {
                    Clip = "GreatFinisher", Multiplier = 8.5f, Poise = 100f, Reach = 4.6f, Angle = 360f, Lunge = 6f, Chain = 0.6f, Exit = 0.8f,
                    Weight = HitWeight.Finisher, HitStop = 0.26f, Shake = 1.3f, Push = 9f, Launch = 5f, Swing = "swing_heavy", Impact = "hit_finisher"
                },
                PlungeLand = new AttackStep
                {
                    Clip = "PlungeLand", Multiplier = 2.2f, Poise = 70f, Break = 22f, Reach = 4.6f, Angle = 360f, Height = 2.8f, Launch = 5.4f, Push = 5f, Chain = 0.32f, Exit = 0.46f,
                    Weight = HitWeight.Heavy, HitStop = 0.14f, Shake = 1f, Impact = "hit_finisher"
                }
            };
        }

        private static Moveset BuildPolearm()
        {
            return new Moveset
            {
                Idle = "PoleIdle",
                Skill = "PoleSkill",
                Ultimate = "PoleUlt",
                ParryReady = "PoleParryReady",
                ParryHit = "PoleParryHit",
                Show = "PoleShow",
                SkillStep = 3.2f,
                Ground = new[]
                {
                    new AttackStep { Clip = "PoleAtk1", Multiplier = 0.60f, Reach = 3.4f, Angle = 110f, Chain = 0.10f, Exit = 0.26f },
                    new AttackStep { Clip = "PoleAtk2", Multiplier = 0.66f, Reach = 3.4f, Angle = 200f, Chain = 0.11f, Exit = 0.28f },
                    new AttackStep { Clip = "PoleAtk3", Multiplier = 0.46f, Reach = 3.5f, Angle = 240f, Chain = 0.12f, Exit = 0.30f, Swing = "swing_medium" },
                    new AttackStep { Clip = "PoleAtk4", Multiplier = 0.34f, Reach = 3.7f, Angle = 80f, Chain = 0.12f, Exit = 0.30f, HitStop = 0.035f, Lunge = 4.2f },
                    new AttackStep
                    {
                        Clip = "PoleAtk5", Multiplier = 1.60f, Poise = 34f, Break = 14f, Reach = 4.0f, Angle = 280f, Chain = 0.22f, Exit = 0.44f,
                        Weight = HitWeight.Heavy, HitStop = 0.11f, Shake = 0.55f, Push = 6.5f, Launch = 3.4f, Swing = "swing_heavy", Impact = "hit_heavy"
                    }
                },
                Air = new[]
                {
                    new AttackStep { Clip = "PoleAir1", Multiplier = 0.62f, Reach = 3.4f, Angle = 230f, Height = 3.2f, Launch = 2.7f, Push = 0.4f, Chain = 0.10f, Exit = 0.22f, Lunge = 3.8f, Step = 0.3f },
                    new AttackStep
                    {
                        Clip = "PoleAir2", Multiplier = 0.95f, Poise = 24f, Break = 9f, Reach = 3.7f, Angle = 300f, Height = 3.4f, Launch = 3.4f, Push = 1.2f, Chain = 0.14f, Exit = 0.26f,
                        Weight = HitWeight.Medium, HitStop = 0.08f, Lunge = 3.8f, Swing = "swing_medium"
                    }
                },
                Charged = new AttackStep
                {
                    Clip = "PoleCharged", Multiplier = 2.0f, Poise = 50f, Break = 22f, Reach = 4.6f, Angle = 100f, Lunge = 7f, Step = 3.2f, Chain = 0.18f, Exit = 0.38f,
                    Weight = HitWeight.Heavy, HitStop = 0.12f, Shake = 0.6f, Push = 6f, Swing = "swing_heavy", Impact = "hit_heavy"
                },
                Launcher = new AttackStep
                {
                    Clip = "PoleLauncher", Multiplier = 0.98f, Poise = 42f, Break = 8f, Reach = 3.5f, Angle = 200f, Height = 3.8f, Launch = 9.8f, Push = 0.5f, Lunge = 4.2f, Chain = 0.12f, Exit = 0.30f,
                    Weight = HitWeight.Medium, HitStop = 0.08f, Shake = 0.38f, Swing = "swing_medium"
                },
                Counter = new AttackStep
                {
                    Clip = "PoleCounter", Multiplier = 2.5f, Poise = 62f, Break = 28f, Reach = 4.4f, Angle = 240f, Lunge = 7f, Step = 2.6f, Chain = 0.18f, Exit = 0.36f,
                    Weight = HitWeight.Heavy, HitStop = 0.15f, Shake = 0.75f, Push = 5.5f, Swing = "swing_heavy", Impact = "hit_heavy"
                },
                Finisher = new AttackStep
                {
                    Clip = "PoleFinisher", Multiplier = 7.8f, Poise = 100f, Reach = 4.8f, Angle = 360f, Lunge = 6f, Chain = 0.6f, Exit = 0.8f,
                    Weight = HitWeight.Finisher, HitStop = 0.24f, Shake = 1.1f, Push = 8f, Launch = 5f, Swing = "swing_heavy", Impact = "hit_finisher"
                },
                PlungeLand = new AttackStep
                {
                    Clip = "PlungeLand", Multiplier = 1.6f, Poise = 48f, Break = 14f, Reach = 4.1f, Angle = 360f, Height = 2.6f, Launch = 4.8f, Push = 4f, Chain = 0.28f, Exit = 0.40f,
                    Weight = HitWeight.Heavy, HitStop = 0.11f, Shake = 0.8f, Impact = "hit_heavy"
                }
            };
        }

        private static Moveset BuildTome()
        {
            return new Moveset
            {
                Idle = "CastIdle",
                Skill = "CastSkill",
                Ultimate = "CastUlt",
                ParryReady = "CastParryReady",
                ParryHit = "CastParryHit",
                Show = "CastShow",
                SkillStep = 0f,
                Ground = new[]
                {
                    new AttackStep { Clip = "CastAtk1", Multiplier = 0.58f, Projectile = true, Reach = 15f, Lunge = 0f, Step = 0.15f, Chain = 0.12f, Exit = 0.26f, Swing = "cast_shot", Impact = "cast_hit" },
                    new AttackStep { Clip = "CastAtk2", Multiplier = 0.58f, Projectile = true, Reach = 15f, Lunge = 0f, Step = 0.15f, Chain = 0.12f, Exit = 0.26f, Swing = "cast_shot", Impact = "cast_hit" },
                    new AttackStep { Clip = "CastAtk3", Multiplier = 0.74f, Projectile = true, Reach = 15f, Lunge = 0f, Step = 0.15f, Chain = 0.14f, Exit = 0.28f, Swing = "cast_shot", Impact = "cast_hit" },
                    new AttackStep
                    {
                        Clip = "CastAtk4", Multiplier = 1.45f, Projectile = true, Poise = 30f, Break = 12f, Reach = 15f, Lunge = 0f, Step = 0f, Chain = 0.22f, Exit = 0.40f,
                        Weight = HitWeight.Heavy, HitStop = 0.09f, Shake = 0.4f, Push = 5f, Launch = 3f, Swing = "cast_shot", Impact = "hit_heavy"
                    }
                },
                Air = new[]
                {
                    new AttackStep { Clip = "CastAir1", Multiplier = 0.56f, Projectile = true, Reach = 15f, Lunge = 0f, Step = 0f, Launch = 2.4f, Push = 0.4f, Chain = 0.12f, Exit = 0.22f, Swing = "cast_shot", Impact = "cast_hit" },
                    new AttackStep
                    {
                        Clip = "CastAir2", Multiplier = 0.88f, Projectile = true, Poise = 22f, Break = 8f, Reach = 15f, Lunge = 0f, Step = 0f, Launch = 3.2f, Push = 1f, Chain = 0.16f, Exit = 0.26f,
                        Weight = HitWeight.Medium, HitStop = 0.07f, Swing = "cast_shot", Impact = "cast_hit"
                    }
                },
                Charged = new AttackStep
                {
                    Clip = "CastCharged", Multiplier = 2.4f, Projectile = true, Poise = 55f, Break = 24f, Reach = 18f, Lunge = 0f, Step = 0f, Chain = 0.22f, Exit = 0.40f,
                    Weight = HitWeight.Heavy, HitStop = 0.12f, Shake = 0.6f, Push = 6f, Swing = "cast_shot", Impact = "hit_heavy"
                },
                Launcher = new AttackStep
                {
                    Clip = "CastLauncher", Multiplier = 0.92f, Poise = 40f, Break = 8f, Reach = 4.4f, Angle = 240f, Height = 4f, Launch = 9.6f, Push = 0.4f, Lunge = 1.5f, Chain = 0.14f, Exit = 0.32f,
                    Weight = HitWeight.Medium, HitStop = 0.08f, Shake = 0.35f, Swing = "cast_shot", Impact = "cast_hit"
                },
                Counter = new AttackStep
                {
                    Clip = "CastCounter", Multiplier = 2.3f, Poise = 60f, Break = 26f, Reach = 4.6f, Angle = 360f, Lunge = 2f, Step = 0.5f, Chain = 0.18f, Exit = 0.36f,
                    Weight = HitWeight.Heavy, HitStop = 0.14f, Shake = 0.7f, Push = 7f, Swing = "cast_shot", Impact = "hit_heavy"
                },
                Finisher = new AttackStep
                {
                    Clip = "CastFinisher", Multiplier = 7.4f, Poise = 100f, Reach = 5.5f, Angle = 360f, Lunge = 3f, Chain = 0.6f, Exit = 0.8f,
                    Weight = HitWeight.Finisher, HitStop = 0.24f, Shake = 1.1f, Push = 8f, Launch = 5f, Swing = "cast_shot", Impact = "hit_finisher"
                },
                PlungeLand = new AttackStep
                {
                    Clip = "PlungeLand", Multiplier = 1.5f, Poise = 45f, Break = 13f, Reach = 4.2f, Angle = 360f, Height = 2.6f, Launch = 4.6f, Push = 4f, Chain = 0.28f, Exit = 0.40f,
                    Weight = HitWeight.Heavy, HitStop = 0.11f, Shake = 0.75f, Impact = "hit_heavy"
                }
            };
        }
    }
}

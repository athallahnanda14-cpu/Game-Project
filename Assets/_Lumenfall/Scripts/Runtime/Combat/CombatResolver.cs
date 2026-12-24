using UnityEngine;

namespace Lumenfall
{
    /// <summary>Parameter satu ledakan atau tebasan area.</summary>
    public struct Strike
    {
        public string Move;
        public float Multiplier;
        public float Poise;
        public float Break;
        public float Push;
        public float Launch;
        public float HitStop;
        public float Shake;
        public HitWeight Weight;
        public bool ApplyElement;
        public bool Skill;
        public bool Ultimate;
        public bool FreezeAttacker;
        public string Sound;

        public static Strike FromStep(AttackStep step, bool applyElement)
        {
            return new Strike
            {
                Move = step.Clip,
                Multiplier = step.Multiplier,
                Poise = step.Poise,
                Break = step.Break,
                Push = step.Push,
                Launch = step.Launch,
                HitStop = step.HitStop,
                Shake = step.Shake,
                Weight = step.Weight,
                ApplyElement = applyElement,
                FreezeAttacker = true,
                Sound = step.Impact
            };
        }
    }

    /// <summary>Menghitung siapa yang terkena serangan pemain dan menyalurkan semua umpan balik.</summary>
    public static class CombatResolver
    {
        private static Game Game => Game.Instance;

        public static HitInfo BuildHit(PlayerController player, PartyMember member, in Strike strike)
        {
            CharacterStats stats = member.Stats;
            float bonus = Game.Style.DamageBonus;
            if (strike.Skill) bonus += stats.SkillBonus;
            if (strike.Ultimate) bonus += stats.UltimateBonus;
            return new HitInfo
            {
                Attacker = player,
                Attack = member.CurrentAttack,
                Multiplier = strike.Multiplier,
                CritRate = stats.CritRate,
                CritDamage = stats.CritDamage,
                ElementBonus = stats.ElementBonus,
                DamageBonus = bonus,
                Element = member.Data.Element,
                ApplyElement = strike.ApplyElement || member.Infused,
                Weight = strike.Weight,
                Poise = strike.Poise,
                Break = strike.Break,
                Push = strike.Push,
                Launch = strike.Launch,
                HitStop = strike.HitStop,
                Shake = strike.Shake,
                FromSkill = strike.Skill || strike.Ultimate,
                Sound = strike.Sound
            };
        }

        /// <summary>Tebasan berbentuk busur di depan pemain.</summary>
        public static int Arc(PlayerController player, AttackStep step, in Strike strike)
        {
            Vector3 origin = player.transform.position;
            Vector3 forward = player.transform.forward;
            HitInfo hit = BuildHit(player, player.Member, strike);
            int landed = 0;
            bool killed = false;
            for (int i = Game.Enemies.Active.Count - 1; i >= 0; i--)
            {
                Enemy enemy = Game.Enemies.Active[i];
                if (!enemy.Alive) continue;
                float dy = enemy.transform.position.y - origin.y;
                if (dy > step.Height || dy + enemy.BodyHeight < -step.Height * 0.55f) continue;
                if (!MathUtil.InArc(origin, forward, enemy.transform.position, step.Reach, enemy.BodyRadius, step.Angle)) continue;
                Vector3 direction = MathUtil.FlatDirection(enemy.transform.position - origin, forward);
                hit.Direction = Vector3.Slerp(direction, forward, 0.4f).normalized;
                hit.Point = ContactPoint(player, enemy);
                HitResult result = enemy.ReceiveHit(hit);
                if (!result.Landed) continue;
                landed++;
                killed |= result.Outcome == HitOutcome.Killed;
            }
            Feedback(player, strike, landed, killed, forward);
            return landed;
        }

        /// <summary>Ledakan melingkar yang bisa berada di mana saja, untuk skill dan proyektil.</summary>
        public static int Area(PlayerController player, PartyMember member, Vector3 center, float radius, in Strike strike, float height = 4.5f)
        {
            HitInfo hit = BuildHit(player, member, strike);
            int landed = 0;
            bool killed = false;
            for (int i = Game.Enemies.Active.Count - 1; i >= 0; i--)
            {
                Enemy enemy = Game.Enemies.Active[i];
                if (!enemy.Alive) continue;
                if (MathUtil.FlatDistance(enemy.transform.position, center) > radius + enemy.BodyRadius) continue;
                float dy = enemy.transform.position.y - center.y;
                if (dy > height || dy + enemy.BodyHeight < -height) continue;
                hit.Direction = MathUtil.FlatDirection(enemy.transform.position - center, player.transform.forward);
                hit.Point = enemy.Center;
                HitResult result = enemy.ReceiveHit(hit);
                if (!result.Landed) continue;
                landed++;
                killed |= result.Outcome == HitOutcome.Killed;
            }
            Feedback(player, strike, landed, killed, player.transform.forward);
            return landed;
        }

        public static void Feedback(PlayerController player, in Strike strike, int landed, bool killed, Vector3 direction)
        {
            if (landed <= 0) return;
            float stop = strike.HitStop * (killed ? 1.35f : 1f);
            if (strike.FreezeAttacker) player.Freeze(stop);
            Game.View.Shake(strike.Shake * (landed > 2 ? 1.2f : 1f));
            Game.View.Kick(direction, strike.Weight == HitWeight.Light ? 0.45f : strike.Weight == HitWeight.Medium ? 0.9f : 1.7f);
            if (strike.Weight >= HitWeight.Heavy) Game.View.KickFov(-2.4f);
            float energy = strike.Weight == HitWeight.Light ? 1.6f : strike.Weight == HitWeight.Medium ? 2.6f : 4.2f;
            if (strike.Ultimate) energy = 0f;
            Game.Party.ShareEnergy(energy);
            Game.Style.RegisterHit(strike.Move, 9f + strike.Multiplier * 7f + landed * 2f);
            Game.Controls.Rumble(0.15f + strike.Shake * 0.5f, 0.25f + strike.Shake * 0.5f, 0.09f + stop);
            if (killed && !Game.Enemies.AnyAliveNear(player.transform.position, 26f))
            {
                Game.Clock.SlowMotion(0.22f, 0.34f, 0.4f);
                Game.View.KickFov(-5f);
            }
        }

        private static Vector3 ContactPoint(PlayerController player, Enemy enemy)
        {
            Vector3 point = enemy.Center;
            Transform blade = player.Visual != null ? player.Visual.WeaponTransform : null;
            if (blade != null)
            {
                Vector3 tip = blade.TransformPoint(Vector3.Lerp(player.Visual.BladeBase, player.Visual.BladeTip, 0.65f));
                point.y = Mathf.Clamp(tip.y, enemy.transform.position.y + 0.3f, enemy.transform.position.y + enemy.BodyHeight * 0.95f);
            }
            Vector3 toPlayer = MathUtil.FlatDirection(player.transform.position - enemy.transform.position, -player.transform.forward);
            return point + toPlayer * (enemy.BodyRadius * 0.75f);
        }
    }
}

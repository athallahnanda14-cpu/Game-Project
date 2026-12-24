using System.Collections;
using UnityEngine;

namespace Lumenfall
{
    /// <summary>Vharos, Penjaga Takhta Gerhana. Tiga fase dengan tempo yang terus naik.</summary>
    public sealed class BossBrain : EnemyBrain
    {
        private static readonly EnemyMove Combo = new EnemyMove
        {
            Clip = "BossCombo", MaxRange = 4.2f, Reach = 3.5f, Angle = 160f, Damage = 0.75f, Advance = 2.2f, HitWeight = HitWeight.Medium, Push = 3.5f, Recovery = 1.1f, Weight = 1.3f
        };

        private static readonly EnemyMove Sweep = new EnemyMove
        {
            Clip = "BossSweep", MaxRange = 4.6f, Reach = 4.0f, Angle = 230f, Damage = 0.95f, Advance = 1.6f, HitWeight = HitWeight.Medium, Push = 5f, Recovery = 1.0f, Weight = 1.1f
        };

        private static readonly EnemyMove Thrust = new EnemyMove
        {
            Clip = "BossThrust", MinRange = 3.6f, MaxRange = 11f, Reach = 4.0f, Angle = 60f, Damage = 1.35f, Advance = 7.5f, HitWeight = HitWeight.Heavy, Push = 8f, Recovery = 1.3f, Lane = true, Weight = 1.3f
        };

        private static readonly EnemyMove Slam = new EnemyMove
        {
            Clip = "BossSlam", MaxRange = 7f, Damage = 1.55f, Advance = 0f, BlastRadius = 4.6f, BlastForward = 2.6f, HitWeight = HitWeight.Heavy, Push = 9f, Unparryable = true, Recovery = 1.6f, Weight = 0.9f
        };

        private static readonly EnemyMove Cast = new EnemyMove
        {
            Clip = "BossCast", MaxRange = 30f, Damage = 1.0f, Advance = 0f, HitWeight = HitWeight.Medium, Push = 5f, Recovery = 1.4f, Weight = 0.8f, Swing = "boss_cast"
        };

        private static readonly EnemyMove[] PhaseOne = { Combo, Sweep, Thrust, Slam };
        private static readonly EnemyMove[] PhaseTwo = { Combo, Sweep, Thrust, Slam, Cast };

        private const float ArenaRadius = 58f;

        private int parryChain;
        private bool transition;
        private float tempo = 1f;
        private int repeat;
        private EnemyMove lastMove;

        public int Phase { get; private set; } = 1;

        public BossBrain(Enemy self) : base(self)
        {
            Cooldown = 0.6f;
        }

        public override string IdleClip => "BossIdle";
        public override string HurtSound => "boss_hurt";
        public override string DeathSound => "boss_death";
        public override float AttackArmor => 8f;
        public override bool Untouchable => transition;
        protected override EnemyMove[] Moves => Phase == 1 ? PhaseOne : PhaseTwo;
        protected override float PreferredRange => 3.4f;
        protected override float SightRange => 26f;

        public override bool InterruptedByParry()
        {
            parryChain++;
            bool lastHit = NextHit >= HitCount - 1;
            if (!lastHit && parryChain < 3) return false;
            parryChain = 0;
            return true;
        }

        public override void OnStateChanged(EnemyState previous, EnemyState next)
        {
            base.OnStateChanged(previous, next);
            if (next == EnemyState.Broken) parryChain = 0;
        }

        protected override void TickIdle(float dt)
        {
            Self.Move(Vector3.zero, dt);
            Self.PlayCycle(IdleClip, 0.3f, 1f);
            if (TargetValid && Distance < SightRange) Self.Alert(false);
        }

        protected override void TickAlert(float dt)
        {
            Self.Move(Vector3.zero, dt);
            Self.Face(ToTarget, 6f, dt);
            if (Self.StateTime <= dt * 1.5f) Roar();
            if (Self.StateTime > 2.1f) Self.SetState(EnemyState.Chase);
        }

        private void Roar()
        {
            Self.Play("BossRoar", 0.15f);
            Game.Audio.Play("boss_roar", Self.Center, 1f);
            Self.StartCoroutine(RoarEffects());
        }

        private IEnumerator RoarEffects()
        {
            yield return new WaitForSeconds(0.6f);
            Color color = ElementPalette.Of(Element.Umbra);
            for (int i = 0; i < 4; i++)
            {
                Game.Vfx.Shockwave(Self.transform.position, color, 7f + i * 2f, 0.6f);
                Game.Vfx.Ring(Self.Center, color, 6f + i, 0.5f);
                Game.View.Shake(0.35f);
                yield return new WaitForSeconds(0.24f);
            }
        }

        public override void Tick(float dt)
        {
            CheckPhase();
            base.Tick(dt);
        }

        private void CheckPhase()
        {
            if (transition || Self.State == EnemyState.Attack || Self.State == EnemyState.Return || !Self.Aggro) return;
            float ratio = Self.Health / Self.MaxHealth;
            int wanted = ratio < 0.32f ? 3 : ratio < 0.66f ? 2 : 1;
            if (wanted <= Phase) return;
            Phase = wanted;
            tempo = Phase == 2 ? 1.12f : 1.24f;
            Self.StartCoroutine(ChangePhase());
        }

        private IEnumerator ChangePhase()
        {
            transition = true;
            Self.SetState(EnemyState.Recover);
            RecoverTime = 2.4f;
            Roar();
            GameEvents.ShowBanner(Phase == 2 ? "Fase II" : "Fase Akhir", Phase == 2 ? "Bulan hitam menutup langit" : "Tekad terakhir sang ksatria");
            Game.Graphics.PulseEclipse(2.2f);
            Vector3 center = Self.transform.position;
            Game.Vfx.Rune(center, ElementPalette.Of(Element.Umbra), 8f, 2.4f);
            float time = 0f;
            while (time < 1.5f)
            {
                time += Time.deltaTime;
                Game.Vfx.Motes(Self.Center, ElementPalette.Of(Element.Umbra), 3, 2.4f, 1.8f, 0.3f);
                yield return null;
            }
            HitInfo hit = BuildHit(Slam);
            hit.Multiplier = 0.7f;
            Blast(center, 7f, hit);
            Self.Visual.SetAura(ElementPalette.Of(Element.Umbra) * (Phase == 3 ? 2.6f : 1.6f), Phase == 3 ? 0.9f : 0.5f);
            transition = false;
        }

        protected override void TickChase(float dt)
        {
            Approach(dt, 1.35f);
        }

        protected override void TickCircle(float dt)
        {
            Approach(dt, 1f);
        }

        /// <summary>Pertarungan berakhir bila seluruh tim tumbang atau pemain meninggalkan arena.</summary>
        private bool LeaveFight()
        {
            bool abandoned = MathUtil.FlatDistance(Target.transform.position, Self.Home) > ArenaRadius;
            if (Game.Party.AnyAlive && !abandoned) return false;
            Self.SetState(EnemyState.Return);
            return true;
        }

        /// <summary>Berjalan kembali ke takhta lalu memulihkan diri, sehingga tantangan berikutnya mulai dari fase pertama.</summary>
        protected override void TickReturn(float dt)
        {
            Vector3 to = MathUtil.Flat(Self.Home - Self.transform.position);
            if (to.magnitude > 1.4f && Self.StateTime < 16f)
            {
                Self.Face(to, 5f, dt);
                Self.Move(to.normalized * Self.Data.runSpeed, dt);
                Self.PlayCycle("BossWalk", 0.3f, 1.9f);
                return;
            }
            if (to.magnitude > 1.4f) Self.WarpTo(Self.Home);
            Phase = 1;
            tempo = 1f;
            lastMove = null;
            Self.Visual.SetAura(Color.white, 0f);
            Self.CalmDown();
            Self.SetState(EnemyState.Idle);
        }

        private void Approach(float dt, float hurry)
        {
            if (LeaveFight()) return;
            float distance = Distance;
            Vector3 forward = MathUtil.FlatDirection(ToTarget, Self.transform.forward);
            Self.Face(forward, 5f, dt);
            float speed = distance > PreferredRange + 1f ? Self.Data.runSpeed * hurry : distance > PreferredRange - 0.4f ? Self.Data.walkSpeed * 0.7f : 0f;
            Vector3 side = Vector3.Cross(Vector3.up, forward) * CircleSide;
            Vector3 motion = distance > PreferredRange + 1f ? forward * speed : side * speed;
            Self.Move(motion, dt);
            if (speed > 0.1f) Self.PlayCycle("BossWalk", 0.3f, Mathf.Clamp(speed / 1.05f, 0.8f, 2.1f));
            else Self.PlayCycle(IdleClip, 0.3f, 1f);
            if (!Game.Enemies.HasToken(Self)) Game.Enemies.RequestToken(Self);
            if (Cooldown > 0f || !TargetValid) return;
            EnemyMove choice = Choose(distance);
            if (choice != null) Begin(choice);
        }

        protected override bool Usable(EnemyMove item, float distance)
        {
            if (item == lastMove && repeat >= 1) return false;
            return base.Usable(item, distance);
        }

        protected override void Begin(EnemyMove move)
        {
            repeat = move == lastMove ? repeat + 1 : 0;
            lastMove = move;
            parryChain = 0;
            float original = move.Speed;
            move.Speed = tempo;
            base.Begin(move);
            move.Speed = original;
            if (move == Cast) Self.StartCoroutine(CastRoutine());
        }

        protected override void TickAttack(float dt)
        {
            if (Move != null && Move != Cast)
            {
                base.TickAttack(dt * tempo);
                if (Self.State == EnemyState.Recover) Cooldown /= tempo;
                return;
            }
            if (Move == null)
            {
                Self.SetState(EnemyState.Circle);
                return;
            }
            MoveTime += dt;
            Self.Face(ToTarget, 4f, dt);
            Self.Move(Vector3.zero, dt);
            if (MoveTime < (MoveClip != null ? MoveClip.length : 2.2f) - 0.1f) return;
            Self.SetState(EnemyState.Recover);
            RecoverTime = 0.4f;
            Cooldown = 1.2f / tempo;
        }

        /// <summary>Hujan pecahan gerhana di sekitar pemain; fase akhir menambah bola pemburu.</summary>
        private IEnumerator CastRoutine()
        {
            Color color = ElementPalette.Of(Element.Umbra);
            Game.Audio.Play("boss_cast", Self.Center, 0.9f);
            Game.Vfx.Rune(Self.transform.position, color, 3.4f, 1.6f);
            yield return new WaitForSeconds(0.55f);
            int count = Phase == 3 ? 9 : 6;
            for (int i = 0; i < count; i++)
            {
                if (!Self.Alive || Self.Broken) yield break;
                Vector2 scatter = Random.insideUnitCircle * (i % 3 == 0 ? 0.6f : 5.5f);
                Vector3 point = Target.transform.position + new Vector3(scatter.x, 0f, scatter.y);
                point = Game.World.Ground(point.x, point.z, 10f);
                Self.StartCoroutine(Meteor(point, color));
                yield return new WaitForSeconds(0.17f);
            }
            if (Phase < 3) yield break;
            yield return new WaitForSeconds(0.35f);
            Vector3 muzzle = Self.Center + Vector3.up * 0.8f;
            for (int i = 0; i < 5; i++)
            {
                Vector3 direction = Quaternion.Euler(-12f, (i - 2) * 34f, 0f) * Self.transform.forward;
                HitInfo orb = BuildHit(Cast);
                orb.Multiplier = 0.6f;
                orb.Weight = HitWeight.Light;
                Projectile.FireEnemy(Self, orb, muzzle, direction, 10.5f, 1f, 1.9f);
            }
            Game.Audio.Play("cast_shot", muzzle, 0.8f, 0.7f);
        }

        private IEnumerator Meteor(Vector3 point, Color color)
        {
            const float Radius = 2.1f;
            const float Delay = 0.95f;
            Game.Vfx.CircleMarker(point, Radius, Delay, true);
            yield return new WaitForSeconds(Delay);
            Game.Vfx.Pillar(point, color, 11f, 2.4f, 0.45f);
            Game.Vfx.ElementBurst(Element.Umbra, point + Vector3.up * 0.6f, 0.7f);
            HitInfo hit = BuildHit(Cast);
            hit.Unparryable = true;
            Blast(point, Radius, hit);
        }

        protected override void Strike(int index)
        {
            base.Strike(index);
            Color color = ElementPalette.Of(Element.Umbra);
            Vector3 front = Self.transform.position + Self.transform.forward * 2.2f;
            Game.Vfx.SlashLine(front + Vector3.up * 1.3f, Quaternion.Euler(0f, 0f, index * 60f) * Self.transform.right, color, 5f);
            Game.View.Shake(0.14f);
            if (Move != Slam || Phase < 2) return;
            Self.StartCoroutine(SlamWaves(Self.transform.position, Self.transform.forward, color));
        }

        private IEnumerator SlamWaves(Vector3 origin, Vector3 forward, Color color)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 point = origin + forward * (6.4f + i * 2.4f);
                point = Game.World.Ground(point.x, point.z, 10f);
                yield return new WaitForSeconds(0.13f);
                Game.Vfx.Pillar(point, color, 5f, 1.8f, 0.4f);
                HitInfo hit = BuildHit(Slam);
                hit.Multiplier = 0.65f;
                hit.Weight = HitWeight.Medium;
                Blast(point, 1.6f, hit);
            }
        }
    }
}

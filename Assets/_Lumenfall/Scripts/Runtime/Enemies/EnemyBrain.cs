using UnityEngine;

namespace Lumenfall
{
    /// <summary>Definisi satu serangan musuh.</summary>
    public sealed class EnemyMove
    {
        public string Clip;
        public float Speed = 1f;
        public float MinRange;
        public float MaxRange = 3f;
        public float Reach = 2.6f;
        public float Angle = 130f;
        public float Damage = 1f;
        public float Advance = 1.6f;
        public float Push = 4f;
        public float Recovery = 0.9f;
        public float Weight = 1f;
        public HitWeight HitWeight = HitWeight.Medium;
        public bool Unparryable;
        public float BlastRadius;
        public float BlastForward;
        public bool Lane;
        public string Swing = "swing_heavy";
        public string Sound = "hurt";
    }

    /// <summary>Dasar kecerdasan musuh: mengejar, mengitari, dan menyerang bergiliran.</summary>
    public abstract class EnemyBrain
    {
        protected readonly Enemy Self;
        protected EnemyMove Move;
        protected ClipEntry MoveClip;
        protected float MoveTime;
        protected int NextHit;
        protected int NextWarning;
        protected float Cooldown = 1.2f;
        protected float RecoverTime;
        protected float CircleTimer;
        protected float CircleSide = 1f;
        protected GroundMarker Marker;

        protected static Game Game => Game.Instance;
        protected PlayerController Target => Game.Player;

        public virtual string IdleClip => "EnemyIdle";
        public virtual string HurtSound => "enemy_hurt";
        public virtual string DeathSound => "enemy_death";
        public virtual float AttackArmor => 2.4f;
        public virtual bool Untouchable => false;
        protected virtual float SightRange => 17f;
        protected virtual float PreferredRange => 3.6f;
        protected abstract EnemyMove[] Moves { get; }

        protected EnemyBrain(Enemy self)
        {
            Self = self;
            CircleSide = Random.value < 0.5f ? -1f : 1f;
            Cooldown = Random.Range(0.6f, 1.8f);
        }

        protected Vector3 ToTarget => Target.transform.position - Self.transform.position;
        protected float Distance => MathUtil.Flat(ToTarget).magnitude;
        protected bool TargetValid => Target != null && Target.Alive && Game.Mode == GameMode.Playing;

        public virtual void OnStateChanged(EnemyState previous, EnemyState next)
        {
            if (next == EnemyState.Dead || next == EnemyState.Broken || next == EnemyState.Ice || next == EnemyState.Airborne) Game.Enemies.ReleaseToken(Self);
        }

        public virtual void OnAttackInterrupted()
        {
            if (Marker != null)
            {
                Marker.Cancel();
                Marker = null;
            }
            Game.Enemies.ReleaseToken(Self);
            Move = null;
        }

        public virtual bool InterruptedByParry()
        {
            return true;
        }

        public void RecoverFor(float seconds)
        {
            RecoverTime = seconds;
        }

        /// <summary>Animasi prosedural untuk musuh tanpa rangka.</summary>
        public virtual void Animate(float dt)
        {
        }

        public virtual void Tick(float dt)
        {
            Cooldown -= dt;
            switch (Self.State)
            {
                case EnemyState.Idle: TickIdle(dt); break;
                case EnemyState.Alert: TickAlert(dt); break;
                case EnemyState.Chase: TickChase(dt); break;
                case EnemyState.Circle: TickCircle(dt); break;
                case EnemyState.Attack: TickAttack(dt); break;
                case EnemyState.Recover: TickRecover(dt); break;
                case EnemyState.Return: TickReturn(dt); break;
            }
        }

        protected virtual void TickIdle(float dt)
        {
            Self.Move(Vector3.zero, dt);
            Self.PlayCycle(IdleClip, 0.3f, 1f);
            if (!TargetValid) return;
            float distance = Distance;
            bool seen = distance < SightRange && Mathf.Abs(ToTarget.y) < 9f;
            bool close = distance < 6f;
            if (seen && (close || Vector3.Angle(Self.transform.forward, ToTarget) < 95f)) Self.Alert(true);
        }

        protected virtual void TickAlert(float dt)
        {
            Self.Move(Vector3.zero, dt);
            Self.Face(ToTarget, 9f, dt);
            if (Self.StateTime <= dt * 1.5f)
            {
                Self.Play("EnemyAlert", 0.1f, 1.25f);
                Game.Audio.Play("enemy_alert", Self.Center, 0.7f);
                Game.Vfx.Star(Self.Center + Vector3.up * (Self.BodyHeight * 0.6f), new Color(1f, 0.6f, 0.25f), 1.4f, 0.35f);
            }
            if (Self.StateTime > 0.75f) Self.SetState(EnemyState.Chase);
        }

        protected bool ShouldReturn()
        {
            if (Self.Data.boss) return false;
            bool far = MathUtil.FlatDistance(Self.transform.position, Self.Home) > 46f;
            bool lost = Distance > 38f || Target.Swimming;
            if (!far && !lost && Target.Alive) return false;
            Self.SetState(EnemyState.Return);
            return true;
        }

        protected virtual void TickChase(float dt)
        {
            if (ShouldReturn()) return;
            float distance = Distance;
            if (distance < PreferredRange + Self.BodyRadius)
            {
                Self.SetState(EnemyState.Circle);
                return;
            }
            Vector3 direction = Steer(ToTarget.normalized);
            Self.Face(direction, 8f, dt);
            Self.Move(direction * Self.Data.runSpeed, dt);
            Self.PlayCycle("EnemyRun", 0.2f, Self.Data.runSpeed / (3.4f * Self.VisualScale));
            TryAttack(distance);
        }

        protected virtual void TickCircle(float dt)
        {
            if (ShouldReturn()) return;
            float distance = Distance;
            if (distance > PreferredRange + 3.2f)
            {
                Self.SetState(EnemyState.Chase);
                return;
            }
            CircleTimer -= dt;
            if (CircleTimer <= 0f)
            {
                CircleTimer = Random.Range(1.2f, 2.8f);
                CircleSide = Random.value < 0.5f ? -1f : 1f;
            }
            Vector3 forward = MathUtil.FlatDirection(ToTarget, Self.transform.forward);
            Vector3 side = Vector3.Cross(Vector3.up, forward) * CircleSide;
            float error = distance - PreferredRange;
            Vector3 motion = side * 0.75f + forward * Mathf.Clamp(error, -1f, 1f);
            motion = Steer(motion.normalized) * Self.Data.walkSpeed;
            Self.Face(forward, 8f, dt);
            Self.Move(motion, dt);
            Self.PlayCycle("EnemyWalk", 0.25f, Mathf.Clamp(Self.Data.walkSpeed / (0.95f * Self.VisualScale), 0.7f, 1.7f));
            TryAttack(distance);
        }

        /// <summary>Menjauhkan musuh satu sama lain dan membelok sebelum menabrak dinding.</summary>
        protected Vector3 Steer(Vector3 direction)
        {
            direction.y = 0f;
            foreach (Enemy other in Game.Enemies.Active)
            {
                if (other == Self || !other.Alive) continue;
                Vector3 away = MathUtil.Flat(Self.transform.position - other.transform.position);
                float limit = Self.BodyRadius + other.BodyRadius + 0.9f;
                float gap = away.magnitude;
                if (gap < limit && gap > 0.01f) direction += away / gap * ((limit - gap) / limit * 1.6f);
            }
            Vector3 origin = Self.transform.position + Vector3.up * 0.8f;
            Vector3 heading = direction.sqrMagnitude > 0.001f ? direction.normalized : Self.transform.forward;
            if (Physics.Raycast(origin, heading, 1.6f + Self.BodyRadius, WorldMask.Solid, QueryTriggerInteraction.Ignore))
            {
                Vector3 left = Quaternion.Euler(0f, -55f, 0f) * heading;
                Vector3 right = Quaternion.Euler(0f, 55f, 0f) * heading;
                bool leftBlocked = Physics.Raycast(origin, left, 2.2f, WorldMask.Solid, QueryTriggerInteraction.Ignore);
                heading = leftBlocked ? right : left;
            }
            return heading;
        }

        protected virtual void TryAttack(float distance)
        {
            if (Cooldown > 0f || !TargetValid || Mathf.Abs(ToTarget.y) > 3.2f) return;
            EnemyMove choice = Choose(distance);
            if (choice == null) return;
            if (!Game.Enemies.RequestToken(Self)) return;
            Begin(choice);
        }

        protected virtual EnemyMove Choose(float distance)
        {
            float total = 0f;
            foreach (EnemyMove item in Moves)
            {
                if (Usable(item, distance)) total += item.Weight;
            }
            if (total <= 0f) return null;
            float pick = Random.value * total;
            foreach (EnemyMove item in Moves)
            {
                if (!Usable(item, distance)) continue;
                pick -= item.Weight;
                if (pick <= 0f) return item;
            }
            return null;
        }

        protected virtual bool Usable(EnemyMove item, float distance)
        {
            return distance >= item.MinRange && distance <= item.MaxRange + Self.BodyRadius;
        }

        protected virtual void Begin(EnemyMove move)
        {
            Self.SetState(EnemyState.Attack);
            Move = move;
            MoveClip = Game.Catalog.Clip(move.Clip);
            MoveTime = 0f;
            NextHit = 0;
            NextWarning = 0;
            Self.Play(move.Clip, 0.12f, move.Speed);
            float first = HitAt(0);
            if (move.BlastRadius > 0f)
            {
                Vector3 center = Self.transform.position + MathUtil.FlatDirection(ToTarget, Self.transform.forward) * move.BlastForward;
                Marker = Game.Vfx.CircleMarker(center, move.BlastRadius, first / move.Speed, move.Unparryable);
            }
            else if (move.Lane)
            {
                Marker = Game.Vfx.LaneMarker(Self.transform.position, ToTarget, 2f, move.Reach + move.Advance, first / move.Speed, move.Unparryable);
            }
        }

        protected float HitAt(int index)
        {
            return MoveClip != null && MoveClip.hits != null && index < MoveClip.hits.Length ? MoveClip.hits[index] : 0.7f;
        }

        protected int HitCount => MoveClip != null && MoveClip.hits != null ? MoveClip.hits.Length : 1;

        /// <summary>Sisa waktu sebelum serangan berikutnya mendarat, dipakai elakan sempurna.</summary>
        public float TimeToHit
        {
            get
            {
                if (Self.State != EnemyState.Attack || Move == null || NextHit >= HitCount) return float.MaxValue;
                return (HitAt(NextHit) - MoveTime) / Mathf.Max(Move.Speed, 0.1f);
            }
        }

        public virtual float ThreatRange => Move == null ? 0f : Move.BlastRadius > 0f ? Move.BlastRadius + Move.BlastForward : Move.Reach + Self.BodyRadius;

        protected virtual void TickAttack(float dt)
        {
            if (Move == null)
            {
                Self.SetState(EnemyState.Circle);
                return;
            }
            MoveTime += dt * Move.Speed;
            float first = HitAt(0);
            bool tracking = MoveTime < HitAt(Mathf.Min(NextHit, HitCount - 1)) - 0.22f;
            if (tracking && Move.BlastRadius <= 0f && !Move.Lane) Self.Face(ToTarget, 7f, dt);

            Vector3 motion = Vector3.zero;
            float start = first * 0.55f;
            if (Move.Advance > 0f && MoveTime > start && MoveTime < HitAt(HitCount - 1) && Distance > Self.BodyRadius + 1.1f)
            {
                motion = Self.transform.forward * (Move.Advance / Mathf.Max(first - start, 0.1f) * Move.Speed * 0.75f);
            }
            Self.Move(motion, dt);

            while (NextWarning < HitCount && MoveTime >= HitAt(NextWarning) - (NextWarning == 0 ? 0.44f : 0.30f))
            {
                Vector3 glint = Self.EyePoint.position + Self.transform.forward * 0.35f;
                Game.Vfx.Telegraph(glint, Move.Unparryable);
                Game.Audio.Play(Move.Unparryable ? "glint_red" : "glint", glint, 0.6f);
                NextWarning++;
            }
            while (NextHit < HitCount && MoveTime >= HitAt(NextHit))
            {
                Strike(NextHit);
                NextHit++;
                if (Self.State != EnemyState.Attack) return;
            }
            float length = MoveClip != null ? MoveClip.length : 1.5f;
            if (MoveTime < length - 0.08f) return;
            float recovery = Move.Recovery;
            Self.SetState(EnemyState.Recover);
            RecoverTime = recovery * 0.35f;
            Cooldown = recovery + Random.Range(0.4f, 1.5f);
        }

        protected HitInfo BuildHit(EnemyMove move)
        {
            return new HitInfo
            {
                Attacker = Self,
                Attack = Self.Attack,
                Multiplier = move.Damage,
                Element = Self.Data.Element,
                Weight = move.HitWeight,
                Push = move.Push,
                Unparryable = move.Unparryable,
                Sound = move.Sound
            };
        }

        protected virtual void Strike(int index)
        {
            Game.Audio.Play(Move.Swing, Self.Center, 0.7f, Self.Data.heavy || Self.Data.boss ? 0.8f : 1f);
            HitInfo hit = BuildHit(Move);
            if (Move.BlastRadius > 0f)
            {
                Vector3 center = Marker != null ? Marker.transform.position : Self.transform.position + Self.transform.forward * Move.BlastForward;
                Blast(center, Move.BlastRadius, hit);
                Marker = null;
                return;
            }
            Vector3 to = ToTarget;
            if (Mathf.Abs(to.y) > Mathf.Max(2.2f, Self.BodyHeight)) return;
            if (!MathUtil.InArc(Self.transform.position, Self.transform.forward, Target.transform.position, Move.Reach + Self.BodyRadius, Target.BodyRadius, Move.Angle)) return;
            hit.Direction = MathUtil.FlatDirection(to, Self.transform.forward);
            hit.Point = Target.Center;
            Target.ReceiveHit(hit);
        }

        protected void Blast(Vector3 center, float radius, HitInfo hit)
        {
            Color color = ElementPalette.Of(Self.Data.Element);
            Game.Vfx.Shockwave(center, color, radius * 1.05f, 0.5f);
            Game.Vfx.GroundRing(center, color, radius, 0.4f);
            Game.Vfx.Dust(center, VfxSystem.GroundColor(center), 14, radius * 1.6f, 1.2f);
            Game.Audio.Play("slam", center, 0.95f);
            float near = Mathf.Clamp01(1f - MathUtil.FlatDistance(Target.transform.position, center) / 22f);
            Game.View.Shake(0.55f * near);
            if (MathUtil.FlatDistance(Target.transform.position, center) > radius + Target.BodyRadius) return;
            if (Mathf.Abs(Target.transform.position.y - center.y) > 1.9f) return;
            hit.Direction = MathUtil.FlatDirection(Target.transform.position - center, Self.transform.forward);
            hit.Point = Target.Center;
            Target.ReceiveHit(hit);
        }

        protected virtual void TickRecover(float dt)
        {
            Self.Move(Vector3.zero, dt);
            RecoverTime -= dt;
            if (RecoverTime > 0f) return;
            Self.SetState(EnemyState.Circle);
        }

        protected virtual void TickReturn(float dt)
        {
            Vector3 to = MathUtil.Flat(Self.Home - Self.transform.position);
            if (to.magnitude < 1.4f)
            {
                Self.CalmDown();
                Self.SetState(EnemyState.Idle);
                return;
            }
            Vector3 direction = Steer(to.normalized);
            Self.Face(direction, 6f, dt);
            Self.Move(direction * (Self.Data.runSpeed * 0.85f), dt);
            Self.PlayCycle("EnemyRun", 0.2f, Self.Data.runSpeed * 0.85f / (3.4f * Self.VisualScale));
            if (Self.StateTime > 22f) Self.WarpTo(Self.Home);
            if (TargetValid && Distance < 9f && MathUtil.FlatDistance(Self.transform.position, Self.Home) < 26f) Self.SetState(EnemyState.Chase);
        }
    }

    /// <summary>Prajurit Husk dengan pedang.</summary>
    public sealed class SoldierBrain : EnemyBrain
    {
        private static readonly EnemyMove[] SoldierMoves =
        {
            new EnemyMove { Clip = "EnemyAtk1", Speed = 1.05f, MaxRange = 3.0f, Reach = 2.5f, Angle = 110f, Damage = 1.0f, Advance = 1.6f, Weight = 1.2f },
            new EnemyMove { Clip = "EnemyAtk2", Speed = 1.05f, MaxRange = 3.0f, Reach = 2.5f, Angle = 160f, Damage = 0.9f, Advance = 1.4f, HitWeight = HitWeight.Light, Weight = 1.2f },
            new EnemyMove { Clip = "EnemyAtk3", Speed = 1f, MinRange = 2.4f, MaxRange = 5.4f, Reach = 2.7f, Angle = 90f, Damage = 1.25f, Advance = 3.6f, HitWeight = HitWeight.Heavy, Push = 7f, Weight = 0.9f },
            new EnemyMove { Clip = "EnemyCombo", Speed = 1.05f, MaxRange = 3.2f, Reach = 2.5f, Angle = 150f, Damage = 0.72f, Advance = 1.5f, HitWeight = HitWeight.Light, Recovery = 1.4f, Weight = 0.8f }
        };

        public SoldierBrain(Enemy self) : base(self)
        {
        }

        protected override EnemyMove[] Moves => SoldierMoves;
    }

    /// <summary>Golem batu: lambat, kebal goyah, dan menghantam area.</summary>
    public sealed class GolemBrain : EnemyBrain
    {
        private static readonly EnemyMove[] GolemMoves =
        {
            new EnemyMove { Clip = "EnemyAtk1", Speed = 0.78f, MaxRange = 4.4f, Damage = 1.35f, Advance = 0f, BlastRadius = 3.2f, BlastForward = 2.6f, HitWeight = HitWeight.Heavy, Push = 8f, Recovery = 1.8f, Weight = 1.2f },
            new EnemyMove { Clip = "EnemyAtk2", Speed = 0.82f, MaxRange = 3.8f, Reach = 3.4f, Angle = 190f, Damage = 1.1f, Advance = 1.4f, Push = 6f, Recovery = 1.5f, Weight = 1.1f },
            new EnemyMove { Clip = "EnemyAtk3", Speed = 0.72f, MinRange = 3f, MaxRange = 10f, Damage = 1.6f, Advance = 0f, BlastRadius = 4.4f, BlastForward = 5.2f, HitWeight = HitWeight.Heavy, Push = 9f, Unparryable = true, Recovery = 2.2f, Weight = 0.9f }
        };

        private int parries;

        public GolemBrain(Enemy self) : base(self)
        {
        }

        public override string HurtSound => "golem_hurt";
        public override float AttackArmor => 5f;
        protected override EnemyMove[] Moves => GolemMoves;
        protected override float PreferredRange => 3.4f;

        public override bool InterruptedByParry()
        {
            parries++;
            return parries % 2 == 0;
        }
    }

    /// <summary>Lendir pelompat: mendarat menimpa pemain.</summary>
    public sealed class SlimeBrain : EnemyBrain
    {
        private static readonly EnemyMove[] SlimeMoves =
        {
            new EnemyMove { Clip = string.Empty, MaxRange = 8.5f, Damage = 0.95f, BlastRadius = 1.7f, HitWeight = HitWeight.Medium, Push = 5f, Recovery = 1.6f, Swing = "slime_hop" }
        };

        private Vector3 landing;
        private float hopTimer;
        private float squash = 1f;
        private float squashTarget = 1f;
        private bool leaping;
        private bool wasGrounded = true;

        public SlimeBrain(Enemy self) : base(self)
        {
        }

        public override string HurtSound => "slime_hurt";
        public override string DeathSound => "slime_death";
        protected override EnemyMove[] Moves => SlimeMoves;
        protected override float PreferredRange => 5f;
        public override float ThreatRange => 2.2f;

        protected override void TickChase(float dt)
        {
            if (ShouldReturn()) return;
            Hop(ToTarget, Self.Data.runSpeed, dt);
            if (Self.Grounded) TryAttack(Distance);
        }

        protected override void TickCircle(float dt)
        {
            if (ShouldReturn()) return;
            Vector3 side = Vector3.Cross(Vector3.up, ToTarget.normalized) * CircleSide;
            Hop(side + ToTarget.normalized * Mathf.Clamp(Distance - PreferredRange, -1f, 1f), Self.Data.walkSpeed, dt);
            if (Self.StateTime > 2.6f)
            {
                CircleSide = -CircleSide;
                Self.SetState(EnemyState.Chase);
            }
            if (Self.Grounded) TryAttack(Distance);
        }

        protected override void TickReturn(float dt)
        {
            Vector3 to = MathUtil.Flat(Self.Home - Self.transform.position);
            Hop(to, Self.Data.runSpeed, dt);
            if (Self.StateTime > 22f) Self.WarpTo(Self.Home);
            if (to.magnitude > 1.6f) return;
            Self.CalmDown();
            Self.SetState(EnemyState.Idle);
        }

        private void Hop(Vector3 direction, float speed, float dt)
        {
            Self.Face(direction, 7f, dt);
            hopTimer -= dt;
            if (hopTimer <= 0f && Self.Grounded)
            {
                hopTimer = Random.Range(0.62f, 0.85f);
                Vector3 heading = Steer(MathUtil.FlatDirection(direction, Self.transform.forward));
                Self.Leap(heading * speed * 1.5f + Vector3.up * 5f);
                squash = 1.35f;
                Game.Audio.Play("slime_hop", Self.transform.position, 0.35f, 1.1f);
            }
            Self.Move(Vector3.zero, dt);
        }

        protected override void Begin(EnemyMove move)
        {
            Self.SetState(EnemyState.Attack);
            Move = move;
            MoveClip = null;
            MoveTime = 0f;
            NextHit = 0;
            NextWarning = 0;
            leaping = false;
            landing = Target.transform.position + Target.transform.forward * 0.3f;
            Marker = Game.Vfx.CircleMarker(landing, move.BlastRadius, 1.05f, false);
        }

        protected override void TickAttack(float dt)
        {
            if (Move == null)
            {
                Self.SetState(EnemyState.Circle);
                return;
            }
            MoveTime += dt;
            if (MoveTime < 0.5f)
            {
                squashTarget = 0.55f;
                Self.Face(landing - Self.transform.position, 10f, dt);
                Self.Move(Vector3.zero, dt);
                return;
            }
            if (!leaping)
            {
                leaping = true;
                squashTarget = 1f;
                squash = 1.55f;
                Self.Leap(MathUtil.Ballistic(Self.transform.position, landing, 0.55f, 21f));
                Game.Vfx.Telegraph(Self.Center + Vector3.up * 0.5f, false);
                Game.Audio.Play("glint", Self.Center, 0.55f);
                Game.Audio.Play("slime_hop", Self.Center, 0.7f);
            }
            Vector3 position = Self.transform.position;
            Vector3 toLanding = MathUtil.Flat(landing - position);
            Self.Move(toLanding * 2f, dt);
            if (MoveTime < 0.72f || (!Self.Grounded && MoveTime < 1.7f)) return;
            NextHit = 1;
            squash = 0.5f;
            // Berganti keadaan mengosongkan Move, jadi jedanya dicatat lebih dulu.
            float recovery = Move.Recovery;
            HitInfo hit = BuildHit(Move);
            Blast(Self.transform.position, Move.BlastRadius, hit);
            Marker = null;
            Self.SetState(EnemyState.Recover);
            RecoverTime = 0.8f;
            Cooldown = recovery + Random.Range(0.4f, 1.6f);
        }

        public override void Animate(float dt)
        {
            Transform model = Self.Visual.model;
            if (model == null) return;
            bool grounded = Self.Grounded;
            if (grounded && !wasGrounded) squash = Mathf.Min(squash, 0.66f);
            wasGrounded = grounded;
            if (Self.State != EnemyState.Attack) squashTarget = 1f + Mathf.Sin(Time.time * 4f + Self.Home.x) * 0.05f;
            if (!Self.Alive) squashTarget = 0.25f;
            squash = MathUtil.Damp(squash, squashTarget, 11f, dt);
            float side = 1f / Mathf.Sqrt(Mathf.Max(squash, 0.1f));
            model.localScale = new Vector3(side, squash, side) * Self.VisualScale;
        }
    }

    /// <summary>Mata Gerhana yang melayang dan menembakkan bola sihir.</summary>
    public sealed class EyeBrain : EnemyBrain
    {
        private static readonly EnemyMove[] EyeMoves =
        {
            new EnemyMove { Clip = "single", MaxRange = 17f, Damage = 0.85f, HitWeight = HitWeight.Medium, Push = 3f, Recovery = 1.3f, Weight = 1.2f },
            new EnemyMove { Clip = "fan", MaxRange = 15f, Damage = 0.6f, HitWeight = HitWeight.Light, Push = 2f, Recovery = 2f, Weight = 0.8f }
        };

        private float hover;
        private int shots;
        private float charge;

        public EyeBrain(Enemy self) : base(self)
        {
        }

        public override string HurtSound => "eye_hurt";
        protected override EnemyMove[] Moves => EyeMoves;
        protected override float PreferredRange => 9f;
        protected override float SightRange => 22f;
        public override float ThreatRange => 0f;

        protected override void TickChase(float dt)
        {
            if (ShouldReturn()) return;
            Float(ToTarget.normalized, Self.Data.runSpeed, dt);
            if (Distance < PreferredRange + 2f) Self.SetState(EnemyState.Circle);
        }

        protected override void TickCircle(float dt)
        {
            if (ShouldReturn()) return;
            float distance = Distance;
            Vector3 forward = MathUtil.FlatDirection(ToTarget, Self.transform.forward);
            Vector3 side = Vector3.Cross(Vector3.up, forward) * CircleSide;
            Float((side + forward * Mathf.Clamp((distance - PreferredRange) * 0.5f, -1.2f, 1f)).normalized, Self.Data.walkSpeed, dt);
            if (Self.StateTime > 3.2f)
            {
                CircleSide = -CircleSide;
                Self.SetState(EnemyState.Circle);
            }
            TryAttack(distance);
        }

        private void Float(Vector3 direction, float speed, float dt)
        {
            Self.Face(ToTarget, 6f, dt);
            Self.Move(Steer(direction) * speed, dt);
        }

        protected override void TickReturn(float dt)
        {
            Vector3 to = MathUtil.Flat(Self.Home - Self.transform.position);
            Self.Face(to, 5f, dt);
            Self.Move(to.normalized * Self.Data.runSpeed, dt);
            if (Self.StateTime > 22f) Self.WarpTo(Self.Home);
            if (to.magnitude > 1.6f) return;
            Self.CalmDown();
            Self.SetState(EnemyState.Idle);
        }

        protected override void Begin(EnemyMove move)
        {
            Self.SetState(EnemyState.Attack);
            Move = move;
            MoveClip = null;
            MoveTime = 0f;
            shots = 0;
            Game.Audio.Play("eye_charge", Self.Center, 0.6f);
        }

        protected override void TickAttack(float dt)
        {
            if (Move == null)
            {
                Self.SetState(EnemyState.Circle);
                return;
            }
            MoveTime += dt;
            Self.Face(ToTarget, 8f, dt);
            Self.Move(Vector3.zero, dt);
            charge = Mathf.Clamp01(MoveTime / 0.75f);
            Vector3 muzzle = Self.Center + Self.transform.forward * 0.7f;
            Color color = ElementPalette.Of(Self.Data.Element);
            if (MoveTime < 0.75f)
            {
                Game.Vfx.Motes(muzzle, color, 1, 0.5f, 0.1f, 0.2f);
                return;
            }
            if (shots == 0)
            {
                shots = 1;
                Game.Vfx.Telegraph(muzzle, false);
                Game.Audio.Play("glint", muzzle, 0.5f);
            }
            if (MoveTime < 1.05f || shots != 1) 
            {
                if (MoveTime > 1.6f) Finish();
                return;
            }
            shots = 2;
            charge = 0f;
            bool fan = Move.Clip == "fan";
            Vector3 aim = (Target.Center - muzzle).normalized;
            int count = fan ? 5 : 1;
            for (int i = 0; i < count; i++)
            {
                float angle = fan ? (i - 2) * 13f : 0f;
                Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * aim;
                Projectile.FireEnemy(Self, BuildHit(Move), muzzle, direction, fan ? 9.5f : 13f, fan ? 0.8f : 1.15f, fan ? 0f : 1.1f);
            }
            Game.Vfx.Ring(muzzle, color, 1.7f, 0.25f);
            Game.Audio.Play("cast_shot", muzzle, 0.7f, 0.8f);
        }

        private void Finish()
        {
            Cooldown = Move.Recovery + Random.Range(0.6f, 1.8f);
            Self.SetState(EnemyState.Circle);
        }

        public override void Animate(float dt)
        {
            Transform model = Self.Visual.model;
            if (model == null) return;
            bool fallen = Self.State == EnemyState.Airborne || Self.State == EnemyState.Down || Self.State == EnemyState.Broken || !Self.Alive;
            float target = fallen ? 0.1f : 0.55f + Mathf.Sin(Time.time * 1.9f + Self.Home.z) * 0.16f;
            hover = MathUtil.Damp(hover, target, 5f, dt);
            Vector3 position = model.localPosition;
            position.y = hover;
            model.localPosition = position;
            float pulse = 1f + charge * 0.16f + Mathf.Sin(Time.time * 24f) * charge * 0.03f;
            model.localScale = Vector3.one * (Self.VisualScale * pulse);
            Vector3 look = Target != null && Self.Aggro ? Target.Center - Self.Center : Self.transform.forward;
            Quaternion wanted = Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.forward);
            if (fallen) wanted = Self.transform.rotation * Quaternion.Euler(28f, 0f, 14f);
            model.rotation = MathUtil.Damp(model.rotation, wanted, 9f, dt);
            if (Self.State != EnemyState.Attack) charge = Mathf.MoveTowards(charge, 0f, dt * 3f);
        }
    }
}

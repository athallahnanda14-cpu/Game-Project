using System.Collections;
using UnityEngine;

namespace Lumenfall
{
    public enum AttackKind
    {
        Combo,
        Air,
        Charged,
        Launcher,
        Counter,
        Finisher,
        Entry
    }

    public sealed partial class PlayerController
    {
        private const float PerfectParryWindow = 0.22f;
        private const float CounterWindow = 1.05f;
        private const float HeavyHoldTime = 0.27f;
        private const float LockRange = 24f;

        private AttackStep step;
        private ClipEntry stepClip;
        private AttackKind attackKind;
        private Enemy attackTarget;
        private float attackTime;
        private int nextHit;
        private int nextTrail;
        private bool attackQueued;
        private int combo;
        private int airCombo;
        private float comboMemory;
        private float parryAge;
        private float parryLock;
        private float counterTimer;
        private Enemy counterTarget;
        private float invulnerable;
        private bool perfectDodgeUsed;
        private float hurtDuration;
        private bool knocked;
        private bool gettingUp;
        private float plungeHeight;
        private Coroutine abilityRoutine;
        private ClipEntry abilityClip;
        private float abilityTime;
        private float abilityStep;
        private float ultimateLock;
        private float fallenTimer;
        private bool fallenHandled;

        public Enemy LockTarget { get; private set; }
        public bool CounterReady => counterTimer > 0f && counterTarget != null && counterTarget.Alive;
        public bool Guarding => State == PlayerState.Parry;
        public Enemy FinisherTarget { get; private set; }

        // ------------------------------------------------------------------ masukan

        private void HandleSwitchInput()
        {
            int index = Game.Controls.SwitchPressed;
            if (index < 0) return;
            if (State == PlayerState.Ultimate || State == PlayerState.Fallen || State == PlayerState.Climb || State == PlayerState.Mantle || State == PlayerState.Swim) return;
            if (attackKind == AttackKind.Finisher && State == PlayerState.Attack) return;
            if (!Game.Party.CanSwitch(index)) return;
            CancelCombat();
            Game.Party.Switch(index);
        }

        private void HandleLockInput()
        {
            FinisherTarget = Game.Enemies.FinisherCandidate(transform.position, 5f);
            if (LockTarget != null && (!LockTarget.Alive || MathUtil.FlatDistance(LockTarget.transform.position, transform.position) > LockRange * 1.35f))
            {
                LockTarget = LockTarget.Alive ? null : Game.Enemies.BestTarget(transform.position, transform.forward, LockRange * 0.7f, 360f);
            }
            if (!Game.Controls.LockPressed) return;
            if (LockTarget != null)
            {
                LockTarget = null;
                return;
            }
            // Musuh di depan kamera didahulukan. Kalau semuanya di samping atau belakang, kamera berputar ke yang terdekat.
            LockTarget = Game.Enemies.BestTarget(transform.position, Game.View.PlanarForward, LockRange, 130f);
            if (LockTarget == null) LockTarget = Game.Enemies.BestTarget(transform.position, Game.View.PlanarForward, LockRange * 0.7f, 360f);
            if (LockTarget != null) Game.Audio.PlayInterface("ui_click", 0.4f, 1.5f);
        }

        public void ClearLock()
        {
            LockTarget = null;
        }

        private void UpdateCombatTimers(float dt)
        {
            invulnerable -= dt;
            counterTimer -= dt;
            dashCooldown -= dt;
            comboMemory -= dt;
            if (comboMemory <= 0f && State != PlayerState.Attack) combo = 0;
        }

        /// <summary>Memeriksa semua tombol tempur. Mengembalikan true bila state berganti.</summary>
        private bool TryCombatActions()
        {
            InputService controls = Game.Controls;
            if (TryCancelActions()) return true;
            if (controls.InteractPressed && FinisherTarget != null)
            {
                StartFinisher(FinisherTarget);
                return true;
            }
            bool air = State == PlayerState.Air || (State != PlayerState.Ground && !body.isGrounded);
            if (controls.ConsumeLauncher())
            {
                if (air) StartPlunge();
                else StartAttack(Member.Moves.Launcher, AttackKind.Launcher, null);
                return true;
            }
            if (!air && controls.ConsumeHeavyHold(HeavyHoldTime))
            {
                StartAttack(Member.Moves.Charged, AttackKind.Charged, null);
                return true;
            }
            if (!controls.ConsumeAttack()) return false;
            if (CounterReady) StartCounter();
            else if (air) StartAirAttack();
            else StartComboAttack();
            return true;
        }

        private bool TryCancelActions()
        {
            InputService controls = Game.Controls;
            if (controls.ConsumeUltimate() && TryUltimate()) return true;
            if (controls.ConsumeSkill() && TrySkill()) return true;
            if (controls.ConsumeParry())
            {
                StartParry();
                return true;
            }
            return controls.ConsumeDodge() && TryDodge();
        }

        /// <summary>Menghentikan serangan yang sedang berjalan tanpa menghapus efek yang sudah lepas.</summary>
        private void CancelCombat()
        {
            attackQueued = false;
            step = null;
            if (Member != null && Member.Trail != null) Member.Trail.Stop();
        }

        // ------------------------------------------------------------------ serangan

        private void StartComboAttack()
        {
            AttackStep[] chain = Member.Moves.Ground;
            if (combo >= chain.Length) combo = 0;
            AttackStep next = chain[combo];
            combo++;
            StartAttack(next, AttackKind.Combo, null);
        }

        private void StartAirAttack()
        {
            AttackStep[] chain = Member.Moves.Air;
            if (airCombo >= chain.Length)
            {
                StartPlunge();
                return;
            }
            AttackStep next = chain[airCombo];
            airCombo++;
            StartAttack(next, AttackKind.Air, null);
        }

        private void StartCounter()
        {
            Enemy target = counterTarget;
            counterTimer = 0f;
            invulnerable = Mathf.Max(invulnerable, 0.45f);
            StartAttack(Member.Moves.Counter, AttackKind.Counter, target);
            Game.Style.RegisterFlair("Serangan Balik", 34f);
            GameEvents.RaisePerformed("counter");
        }

        private void StartFinisher(Enemy target)
        {
            invulnerable = 2.4f;
            target.BeginExecution();
            Vector3 direction = MathUtil.FlatDirection(transform.position - target.transform.position, -transform.forward);
            Vector3 place = target.transform.position + direction * (target.BodyRadius + 1.35f);
            place.y = transform.position.y;
            body.Move(place - transform.position);
            StartAttack(Member.Moves.Finisher, AttackKind.Finisher, target);
            FaceNow(-direction);
            Game.View.Play(new CameraShot
            {
                Subject = transform,
                From = new Vector3(1.9f, 1.25f, -1.7f),
                To = new Vector3(2.5f, 0.95f, 0.4f),
                LookFrom = new Vector3(0f, 1.2f, 0.9f),
                LookTo = new Vector3(0f, 1.1f, 1.3f),
                FovFrom = 44f,
                FovTo = 38f,
                Duration = stepClip != null ? stepClip.hits[0] + 0.45f : 1f
            });
            Game.Audio.Duck(0.5f, 1.2f);
            Game.Audio.Play("finisher_start", Center, 0.9f);
            GameEvents.RaisePerformed("finisher");
        }

        private void StartAttack(AttackStep next, AttackKind kind, Enemy target)
        {
            CancelCombat();
            step = next;
            attackKind = kind;
            stepClip = Game.Catalog.Clip(next.Clip);
            attackTime = 0f;
            nextHit = 0;
            nextTrail = 0;
            attackQueued = false;
            SetState(PlayerState.Attack);
            ShowWeapon(true);
            PlayClip(next.Clip, kind == AttackKind.Counter ? 0.03f : 0.06f, next.Speed);
            if (Visual.face != null) Visual.face.SetMood(next.Weight >= HitWeight.Heavy ? "shout" : "battle", 0.7f);

            float seek = next.Projectile ? next.Reach : Mathf.Max(next.Lunge + next.Reach, 4f);
            attackTarget = target != null ? target : PickTarget(seek);
            if (attackTarget != null) FaceNow(attackTarget.transform.position - transform.position);
            else FaceNow(WishDirection());
            if (kind == AttackKind.Charged)
            {
                Color color = ElementPalette.Of(Member.Data.Element);
                Game.Vfx.Motes(Center, color, 18, 1.1f, 0.4f, 0.2f);
                Game.Audio.Play("charge", Center, 0.6f);
            }
            if (kind == AttackKind.Air) vertical = Mathf.Max(vertical * 0.2f, 0.4f);
        }

        /// <summary>Target terbaik mempertimbangkan kunci target, arah gerak, lalu jarak.</summary>
        private Enemy PickTarget(float range)
        {
            if (LockTarget != null && LockTarget.Alive && MathUtil.FlatDistance(LockTarget.transform.position, transform.position) < range + 2f) return LockTarget;
            Vector3 wish = WishDirection();
            bool steering = wish.sqrMagnitude > 0.05f;
            return Game.Enemies.BestTarget(transform.position, steering ? wish : transform.forward, range, steering ? 110f : 240f);
        }

        private float FirstHit => stepClip != null && stepClip.hits != null && stepClip.hits.Length > 0 ? stepClip.hits[0] : 0.2f;
        private float LastHit => stepClip != null && stepClip.hits != null && stepClip.hits.Length > 0 ? stepClip.hits[stepClip.hits.Length - 1] : 0.2f;

        private void StepAttack(float dt)
        {
            if (step == null || stepClip == null)
            {
                SetState(body.isGrounded ? PlayerState.Ground : PlayerState.Air);
                return;
            }
            bool committed = attackKind == AttackKind.Finisher;
            if (!committed && attackTime > 0.04f && TryCancelActions()) return;

            attackTime += dt * step.Speed;
            StepLunge(dt);
            if (State != PlayerState.Attack) return;
            StepAttackEvents();
            if (State != PlayerState.Attack || step == null) return;

            InputService controls = Game.Controls;
            if (attackTime > 0.05f && controls.PeekAttack())
            {
                controls.ConsumeAttack();
                attackQueued = true;
            }

            float chainAt = LastHit + step.Chain;
            if (!committed && attackTime >= chainAt)
            {
                comboMemory = 0.75f;
                bool air = attackKind == AttackKind.Air || !body.isGrounded;
                if (controls.InteractPressed && FinisherTarget != null)
                {
                    StartFinisher(FinisherTarget);
                    return;
                }
                if (controls.ConsumeLauncher())
                {
                    if (air) StartPlunge();
                    else StartAttack(Member.Moves.Launcher, AttackKind.Launcher, null);
                    return;
                }
                if (!air && controls.ConsumeHeavyHold(HeavyHoldTime))
                {
                    StartAttack(Member.Moves.Charged, AttackKind.Charged, null);
                    return;
                }
                if (attackQueued)
                {
                    if (CounterReady) StartCounter();
                    else if (air) StartAirAttack();
                    else StartComboAttack();
                    return;
                }
                if (!air && controls.ConsumeJump())
                {
                    Jump(JumpSpeed);
                    return;
                }
            }

            bool moving = controls.Move.sqrMagnitude > 0.1f;
            if (attackTime >= stepClip.length - 0.03f || (!committed && moving && attackTime >= LastHit + step.Exit))
            {
                FinishAttack();
            }
        }

        private void FinishAttack()
        {
            comboMemory = 0.6f;
            CancelCombat();
            if (body.isGrounded)
            {
                SetState(PlayerState.Ground);
                landTimer = 0f;
            }
            else
            {
                SetState(PlayerState.Air);
                airTime = 0.2f;
                PlayClip("Fall", 0.2f);
            }
        }

        private void StepLunge(float dt)
        {
            float hitTime = FirstHit * 0.94f;
            float remaining = hitTime - attackTime;
            Vector3 motion = Vector3.zero;
            bool air = attackKind == AttackKind.Air;
            if (attackTarget != null && attackTarget.Alive)
            {
                Vector3 to = MathUtil.Flat(attackTarget.transform.position - transform.position);
                float distance = to.magnitude;
                if (attackTime < LastHit) Face(to, 22f, dt);
                if (remaining > 0f && step.Lunge > 0f)
                {
                    float ideal = attackTarget.BodyRadius + Mathf.Min(step.Reach * 0.42f, 1.35f);
                    float travel = Mathf.Clamp(distance - ideal, -0.25f, step.Lunge);
                    float speed = travel / Mathf.Max(remaining / step.Speed, 0.03f);
                    motion = to / Mathf.Max(distance, 0.01f) * Mathf.Clamp(speed, -4f, 30f);
                }
                if (air && remaining > 0f)
                {
                    float height = attackTarget.transform.position.y - transform.position.y;
                    vertical = Mathf.Clamp(height * 7f, -9f, 9f);
                }
            }
            else if (remaining > 0f)
            {
                motion = transform.forward * (step.Step / Mathf.Max(hitTime / step.Speed, 0.05f));
                if (!air && attackTime < FirstHit) Face(WishDirection(), 8f, dt);
            }

            if (air || !body.isGrounded)
            {
                if (remaining <= 0f) vertical = Mathf.MoveTowards(vertical, -2.2f, 13f * dt);
                planar = Vector3.MoveTowards(planar, Vector3.zero, 22f * dt);
            }
            else
            {
                vertical = -5f;
                planar = Vector3.MoveTowards(planar, Vector3.zero, 45f * dt);
            }
            MoveBody(motion + planar + Vector3.up * vertical, dt);
            if (TryEnterWater()) return;
            if (air && body.isGrounded && remaining <= 0f)
            {
                vertical = -5f;
                Land();
            }
        }

        private void StepAttackEvents()
        {
            float[] hits = stepClip.hits;
            Color color = Color.Lerp(ElementPalette.Of(Member.Data.Element), Color.white, 0.25f);
            while (nextTrail < hits.Length && attackTime >= hits[nextTrail] - step.Trail)
            {
                if (Member.Trail != null) Member.Trail.Emit((step.Trail + 0.085f) / step.Speed, color, step.Weight >= HitWeight.Heavy ? 0.19f : 0.14f, step.Weight >= HitWeight.Heavy ? 2.3f : 1.7f);
                Game.Audio.Play(step.Swing, Center, step.Weight >= HitWeight.Heavy ? 0.75f : 0.5f);
                nextTrail++;
            }
            while (nextHit < hits.Length && attackTime >= hits[nextHit])
            {
                nextHit++;
                ResolveHit(nextHit - 1);
                if (step == null) return;
            }
        }

        private void ResolveHit(int index)
        {
            bool applies = attackKind == AttackKind.Charged || attackKind == AttackKind.Counter || attackKind == AttackKind.Finisher || attackKind == AttackKind.Entry;
            Strike strike = Strike.FromStep(step, applies);
            if (step.Projectile)
            {
                FireProjectile(strike, step.Weight >= HitWeight.Heavy ? 1.7f : 1f);
                return;
            }
            int landed = CombatResolver.Arc(this, step, strike);
            Color color = ElementPalette.Of(Member.Data.Element);
            Vector3 front = transform.position + transform.forward * (step.Reach * 0.55f);
            if (step.Weight >= HitWeight.Heavy && body.isGrounded)
            {
                Game.Vfx.Shockwave(front, color, step.Reach * 0.7f, 0.42f);
                Game.Vfx.Dust(front, VfxSystem.GroundColor(front), 9, 4.2f, 0.9f);
            }
            if (attackKind == AttackKind.Finisher)
            {
                Game.Clock.SlowMotion(0.14f, 0.42f, 0.5f);
                Game.Vfx.ElementBurst(Member.Data.Element, attackTarget != null ? attackTarget.Center : front + Vector3.up, 1.7f);
                Game.Style.RegisterFlair("Eksekusi", 60f);
                Game.Party.ShareEnergy(18f);
                return;
            }
            if (attackKind == AttackKind.Launcher)
            {
                Game.Vfx.Pillar(front, color, 3.2f, 1.5f, 0.32f);
                if (landed > 0) GameEvents.RaisePerformed("launcher");
                if (landed > 0 && (Game.Controls.LauncherHeld || Game.Controls.JumpHeld)) FollowLaunch();
                return;
            }
            if (attackKind == AttackKind.Air && landed > 0)
            {
                vertical = Mathf.Max(vertical, 1.5f);
                GameEvents.RaisePerformed("aircombo");
            }
            if (landed > 0) GameEvents.RaisePerformed("hit");
        }

        /// <summary>Menahan tombol peluncur membuat pemain ikut naik untuk combo udara.</summary>
        private void FollowLaunch()
        {
            CancelCombat();
            planar = Vector3.zero;
            vertical = 9.2f;
            airCombo = 0;
            airDashes = 1;
            SetState(PlayerState.Air);
            airTime = 0f;
            PlayClip("JumpStart", 0.06f);
        }

        private void FireProjectile(Strike strike, float size)
        {
            strike.FreezeAttacker = false;
            Transform hand = Visual.weaponLeft != null ? Visual.weaponLeft : transform;
            Vector3 origin = hand.position + transform.forward * 0.4f;
            Vector3 aim = attackTarget != null && attackTarget.Alive ? attackTarget.Center - origin : transform.forward;
            Projectile.FirePlayer(this, Member, strike, origin, aim.normalized, 19f, attackTarget, size);
            Color color = ElementPalette.Of(Member.Data.Element);
            Game.Vfx.Glow(origin, color, 0.9f * size, 0.18f);
            Game.Vfx.Ring(origin, color, 1.1f * size, 0.22f);
        }

        private void StartPlunge()
        {
            if (HeightAboveGround() < 1.1f)
            {
                StartComboAttack();
                return;
            }
            CancelCombat();
            SetState(PlayerState.Plunge);
            ShowWeapon(true);
            plungeHeight = transform.position.y;
            planar = Vector3.zero;
            vertical = 3.2f;
            PlayClip("Plunge", 0.08f);
            Game.Audio.Play("swing_medium", Center, 0.7f, 0.8f);
        }

        private void StepPlunge(float dt)
        {
            if (stateTime < 0.12f && TryCancelActions()) return;
            vertical = stateTime < 0.12f ? Mathf.MoveTowards(vertical, 0f, 30f * dt) : Mathf.MoveTowards(vertical, -32f, 260f * dt);
            Color color = Color.Lerp(ElementPalette.Of(Member.Data.Element), Color.white, 0.3f);
            if (Member.Trail != null) Member.Trail.Emit(0.05f, color, 0.2f, 2.2f);
            MoveBody(Vector3.up * vertical + WishDirection() * 2f, dt);
            if (TryEnterWater()) return;
            if (!body.isGrounded) return;

            float fall = Mathf.Max(0f, plungeHeight - transform.position.y);
            AttackStep landing = Member.Moves.PlungeLand;
            Strike strike = Strike.FromStep(landing, true);
            strike.Multiplier *= 1f + Mathf.Clamp(fall * 0.07f, 0f, 1.4f);
            strike.FreezeAttacker = true;
            step = landing;
            stepClip = Game.Catalog.Clip(landing.Clip);
            CombatResolver.Area(this, Member, transform.position, landing.Reach, strike, 2.6f);
            Game.Vfx.Shockwave(transform.position, color, landing.Reach * 1.1f, 0.5f);
            Game.Vfx.GroundRing(transform.position, color, landing.Reach * 0.85f, 0.36f);
            Game.Vfx.Landing(transform.position, 1f);
            Game.Vfx.Pillar(transform.position, color, 4.2f, 2f, 0.35f);
            Game.View.Shake(0.55f + Mathf.Clamp(fall * 0.03f, 0f, 0.5f));
            Game.Audio.Play("land_heavy", transform.position, 1f);
            Game.Audio.Play("hit_heavy", transform.position, 0.7f, 0.8f);
            GameEvents.RaisePerformed("plunge");

            airCombo = 0;
            attackKind = AttackKind.Charged;
            attackTime = 0f;
            nextHit = nextTrail = int.MaxValue;
            attackTarget = null;
            SetState(PlayerState.Attack);
            PlayClip(landing.Clip, 0.03f);
        }

        // ------------------------------------------------------------------ parry

        private void StartParry()
        {
            CancelCombat();
            SetState(PlayerState.Parry);
            ShowWeapon(true);
            parryAge = 0f;
            parryLock = 0f;
            Enemy threat = Game.Enemies.ThreatTo(this, 0.7f);
            if (threat == null) threat = LockTarget != null ? LockTarget : Game.Enemies.BestTarget(transform.position, transform.forward, 6f, 300f);
            if (threat != null) FaceNow(threat.transform.position - transform.position);
            PlayClip(Member.Moves.ParryReady, 0.04f, 1.35f);
            Game.Audio.Play("guard_up", Center, 0.4f);
        }

        private void StepParry(float dt)
        {
            parryAge += dt;
            parryLock -= dt;
            InputService controls = Game.Controls;
            if (CounterReady && controls.ConsumeAttack())
            {
                StartCounter();
                return;
            }
            if (controls.ConsumeParry())
            {
                parryAge = 0f;
                PlayClip(Member.Moves.ParryReady, 0.03f, 1.5f);
            }
            if (parryAge > 0.06f)
            {
                if (controls.ConsumeUltimate() && TryUltimate()) return;
                if (controls.ConsumeSkill() && TrySkill()) return;
                if (controls.ConsumeDodge() && TryDodge()) return;
            }
            bool held = controls.ParryHeld;
            Vector3 wish = held && parryAge > 0.3f ? WishDirection() * 1.4f : Vector3.zero;
            planar = Vector3.MoveTowards(planar, wish, 30f * dt);
            vertical = body.isGrounded ? -5f : vertical - Gravity * dt;
            MoveBody(planar + Vector3.up * vertical, dt);
            if (LockTarget != null) Face(LockTarget.transform.position - transform.position, 12f, dt);
            if (parryLock > 0f || held || parryAge < 0.32f) return;
            SetState(body.isGrounded ? PlayerState.Ground : PlayerState.Air);
        }

        private HitResult PerfectParry(in HitInfo hit)
        {
            Enemy attacker = hit.Attacker as Enemy;
            counterTarget = attacker;
            counterTimer = CounterWindow;
            invulnerable = Mathf.Max(invulnerable, 0.30f);
            parryAge = 0.05f;
            parryLock = 0.30f;
            Stamina = Mathf.Min(MaxStamina, Stamina + 26f);
            Vector3 facing = MathUtil.FlatDirection(-hit.Direction, transform.forward);
            FaceNow(facing);
            planar = -facing * 2.6f;
            PlayClip(Member.Moves.ParryHit, 0.02f, 1.1f);
            Vector3 point = Center + facing * 0.65f + Vector3.up * 0.15f;
            Game.Vfx.Parry(point, facing, true);
            Game.Audio.Play("parry", point, 1f);
            Game.View.Shake(0.55f);
            Game.View.Kick(-facing, 1.6f);
            Game.View.KickFov(-4.5f);
            Freeze(0.13f);
            Game.Clock.SlowMotion(0.32f, 0.16f, 0.22f);
            Game.Graphics.PulseImpact(0.8f);
            Game.Controls.Rumble(0.8f, 1f, 0.16f);
            Game.Party.ShareEnergy(9f);
            Game.Style.RegisterFlair("Parry Sempurna", 48f);
            GameEvents.ShowDamage(new DamageText { Position = point + Vector3.up * 0.5f, Label = "PARRY" });
            GameEvents.RaisePerformed("parry");
            if (attacker != null) attacker.OnParried(hit);
            return new HitResult { Outcome = HitOutcome.Parried };
        }

        private HitResult Block(in HitInfo hit)
        {
            Vector3 facing = MathUtil.FlatDirection(-hit.Direction, transform.forward);
            float cost = hit.Weight == HitWeight.Light ? 16f : hit.Weight == HitWeight.Medium ? 24f : 36f;
            SpendStamina(cost);
            float damage = DamageFormula.Compute(hit, Member.Stats.Defense, 1f, 1f, false, 1f) * 0.16f;
            Member.Damage(Mathf.Min(damage, Member.Health - 1f));
            planar = -facing * (3f + (int)hit.Weight * 1.8f);
            parryLock = 0.18f;
            Vector3 point = Center + facing * 0.6f;
            Game.Vfx.Parry(point, facing, false);
            Game.Audio.Play("guard", point, 0.8f);
            Game.View.Shake(0.22f);
            Freeze(0.05f);
            if (Stamina <= 1f)
            {
                GameEvents.ShowToast("Pertahanan runtuh!");
                EnterHurt(HitWeight.Heavy, hit.Direction, 3f);
            }
            return new HitResult { Outcome = HitOutcome.Blocked, Damage = damage };
        }

        // ------------------------------------------------------------------ elak sempurna

        private void CheckPerfectDodge()
        {
            Enemy threat = Game.Enemies.ThreatTo(this, 0.34f);
            if (threat != null) PerfectDodge(threat);
        }

        private void PerfectDodge(Enemy attacker)
        {
            perfectDodgeUsed = true;
            counterTarget = attacker;
            counterTimer = CounterWindow + 0.45f;
            invulnerable = Mathf.Max(invulnerable, 0.45f);
            Stamina = Mathf.Min(MaxStamina, Stamina + 22f);
            Color color = Color.Lerp(ElementPalette.Of(Member.Data.Element), Color.white, 0.35f);
            for (int i = 0; i < 3; i++) AfterImage.Spawn(Visual, color, 0.42f + i * 0.12f, -dashDirection * (i * 0.55f));
            Game.Enemies.SlowAll(0.13f, 1.25f);
            Game.Graphics.PulseDodge(1.2f);
            Game.Audio.Play("perfect_dodge", Center, 0.95f);
            Game.View.KickFov(7f);
            Game.Party.ShareEnergy(7f);
            Game.Style.RegisterFlair("Elakan Sempurna", 42f);
            GameEvents.RaisePerformed("dodge");
        }

        // ------------------------------------------------------------------ kemampuan

        private bool TrySkill()
        {
            if (!Member.SkillReady)
            {
                Game.Audio.PlayInterface("ui_error", 0.4f);
                return false;
            }
            Member.StartSkillCooldown();
            BeginAbility(Member.Moves.Skill, PlayerState.Skill, Member.Moves.SkillStep);
            abilityRoutine = StartCoroutine(SkillLibrary.Skill(this, Member, abilityClip));
            GameEvents.RaisePerformed("skill");
            return true;
        }

        private bool TryUltimate()
        {
            if (!Member.UltimateReady || !body.isGrounded && State == PlayerState.Glide)
            {
                Game.Audio.PlayInterface("ui_error", 0.4f);
                return false;
            }
            Member.SpendUltimate();
            BeginAbility(Member.Moves.Ultimate, PlayerState.Ultimate, 0f);
            float firstHit = abilityClip != null && abilityClip.hits != null && abilityClip.hits.Length > 0 ? abilityClip.hits[0] : 1f;
            ultimateLock = Mathf.Min(firstHit * 0.86f, 1.35f);
            invulnerable = (abilityClip != null ? abilityClip.length : 2.4f) + 0.4f;
            Game.Enemies.SlowAll(0.02f, ultimateLock);
            Game.View.Play(new CameraShot
            {
                Subject = transform,
                From = new Vector3(-1.15f, 1.05f, 2.35f),
                To = new Vector3(0.75f, 1.45f, 1.9f),
                LookFrom = new Vector3(0f, 1.18f, 0f),
                LookTo = new Vector3(0f, 1.38f, 0f),
                FovFrom = 40f,
                FovTo = 30f,
                Duration = ultimateLock
            });
            Game.Ui.ShowCutIn(Member.Data);
            Game.Audio.Duck(0.6f, 1.6f);
            Game.Audio.Play("ult_charge", Center, 1f);
            Game.Style.RegisterFlair(Member.Data.ultimateName, 40f);
            abilityRoutine = StartCoroutine(SkillLibrary.Ultimate(this, Member, abilityClip));
            GameEvents.RaisePerformed("ultimate");
            return true;
        }

        private void BeginAbility(string clip, PlayerState state, float forward)
        {
            CancelCombat();
            abilityClip = Game.Catalog.Clip(clip);
            abilityTime = 0f;
            abilityStep = forward;
            SetState(state);
            ShowWeapon(true);
            attackTarget = PickTarget(12f);
            FaceNow(attackTarget != null ? attackTarget.transform.position - transform.position : WishDirection());
            PlayClip(clip, 0.06f);
            vertical = 0f;
            planar = Vector3.zero;
            if (Visual.face != null) Visual.face.SetMood("shout", 1.1f);
        }

        public Enemy AbilityTarget => attackTarget != null && attackTarget.Alive ? attackTarget : null;

        private void StepSkill(float dt)
        {
            abilityTime += dt;
            float[] hits = abilityClip != null ? abilityClip.hits : null;
            float first = hits != null && hits.Length > 0 ? hits[0] : 0.5f;
            float last = hits != null && hits.Length > 0 ? hits[hits.Length - 1] : 0.5f;
            StepAbilityMotion(first, dt);
            if (abilityTime > last + 0.12f && TryCancelActions()) return;
            if (abilityTime > last + 0.22f && Game.Controls.PeekAttack())
            {
                Game.Controls.ConsumeAttack();
                if (body.isGrounded) StartComboAttack();
                else StartAirAttack();
                return;
            }
            float length = abilityClip != null ? abilityClip.length : 1f;
            if (abilityTime >= length - 0.05f || (abilityTime > last + 0.36f && Game.Controls.Move.sqrMagnitude > 0.1f)) FinishAttack();
        }

        private void StepUltimate(float dt)
        {
            abilityTime += dt;
            StepAbilityMotion(0f, dt);
            float length = abilityClip != null ? abilityClip.length : 2f;
            float[] hits = abilityClip != null ? abilityClip.hits : null;
            float last = hits != null && hits.Length > 0 ? hits[hits.Length - 1] : length * 0.6f;
            if (abilityTime >= length - 0.06f || (abilityTime > last + 0.5f && Game.Controls.Move.sqrMagnitude > 0.1f)) FinishAttack();
        }

        private void StepAbilityMotion(float first, float dt)
        {
            Vector3 motion = Vector3.zero;
            if (abilityStep > 0f && abilityTime < first)
            {
                float reach = abilityStep;
                if (AbilityTarget != null)
                {
                    float gap = MathUtil.FlatDistance(AbilityTarget.transform.position, transform.position) - AbilityTarget.BodyRadius - 1.2f;
                    reach = Mathf.Clamp(gap, 0f, abilityStep + 1.5f);
                    Face(AbilityTarget.transform.position - transform.position, 14f, dt);
                }
                motion = transform.forward * (reach / Mathf.Max(first, 0.1f));
            }
            vertical = body.isGrounded ? -5f : Mathf.MoveTowards(vertical, -3f, 12f * dt);
            MoveBody(motion + Vector3.up * vertical, dt);
        }

        /// <summary>Menunggu memakai waktu lokal pemain sehingga ikut berhenti saat hitstop.</summary>
        public IEnumerator WaitLocal(float seconds)
        {
            while (seconds > 0f)
            {
                yield return null;
                seconds -= LocalDelta;
            }
        }

        // ------------------------------------------------------------------ masuk dan terluka

        private void OnSwitchedIn()
        {
            CancelCombat();
            combo = 0;
            invulnerable = Mathf.Max(invulnerable, 0.35f);
            Enemy near = Game.Enemies.BestTarget(transform.position, transform.forward, 7f, 360f);
            if (near != null && Game.Enemies.InCombat)
            {
                AttackStep counter = Member.Moves.Counter;
                AttackStep entry = new AttackStep
                {
                    Clip = counter.Clip, Speed = counter.Speed, Multiplier = counter.Multiplier * 0.55f, Poise = 40f, Break = 12f, Reach = counter.Reach, Angle = counter.Angle,
                    Height = 3f, Lunge = 6.5f, Step = counter.Step, Push = 4f, HitStop = 0.09f, Shake = 0.4f, Chain = counter.Chain, Exit = counter.Exit,
                    Trail = counter.Trail, Weight = HitWeight.Medium, Swing = counter.Swing, Impact = counter.Impact
                };
                StartAttack(entry, AttackKind.Entry, near);
                Game.Style.RegisterFlair("Serangan Masuk", 16f);
                return;
            }
            if (body.isGrounded)
            {
                SetState(PlayerState.Ground);
                PlayClip("Idle", 0.05f);
            }
            else
            {
                SetState(PlayerState.Air);
                PlayClip("Fall", 0.05f);
            }
        }

        private bool HyperArmor(HitWeight weight)
        {
            if (State == PlayerState.Skill || State == PlayerState.Plunge) return true;
            if (State != PlayerState.Attack) return false;
            if (attackKind == AttackKind.Finisher || attackKind == AttackKind.Counter) return true;
            return weight == HitWeight.Light && Member.Data.Weapon == WeaponKind.Greatsword;
        }

        public override HitResult ReceiveHit(in HitInfo hit)
        {
            if (!Alive || Game.Mode != GameMode.Playing || State == PlayerState.Fallen) return HitResult.Missed;
            if (State == PlayerState.Dash && stateTime < 0.31f)
            {
                if (!perfectDodgeUsed) PerfectDodge(hit.Attacker as Enemy);
                return new HitResult { Outcome = HitOutcome.Dodged };
            }
            if (invulnerable > 0f || State == PlayerState.Ultimate || State == PlayerState.Mantle || State == PlayerState.Scripted) return new HitResult { Outcome = HitOutcome.Dodged };

            if (State == PlayerState.Parry && !hit.Unparryable)
            {
                bool facing = Vector3.Dot(transform.forward, -MathUtil.FlatDirection(hit.Direction, transform.forward)) > -0.35f;
                if (parryAge <= PerfectParryWindow) return PerfectParry(hit);
                if (facing && !hit.Unblockable && Stamina > 1f) return Block(hit);
            }

            float damage = DamageFormula.Compute(hit, Member.Stats.Defense, 1f, 1f, false, Random.Range(0.94f, 1.06f));
            Member.Damage(damage);
            Game.Style.RegisterDamageTaken();
            Visual.Flash(new Color(1f, 0.35f, 0.3f), 0.9f);
            Game.Vfx.Impact(Center, hit.Direction, hit.Element, hit.Weight, false);
            Game.Audio.Play(hit.Weight >= HitWeight.Heavy ? "hurt_heavy" : "hurt", Center, 0.85f);
            Game.View.Shake(0.3f + (int)hit.Weight * 0.18f);
            Game.View.Kick(hit.Direction, 1.1f);
            Game.Graphics.PulseHurt(Mathf.Clamp01(damage / Mathf.Max(Member.Stats.MaxHealth, 1f) * 4f + 0.35f));
            Game.Controls.Rumble(0.9f, 0.5f, 0.2f);
            GameEvents.ShowDamage(new DamageText { Position = Center + Vector3.up * 0.7f, Amount = damage, Element = hit.Element, OnPlayer = true });
            if (Visual.face != null) Visual.face.SetMood("pain", 0.8f);
            Freeze(0.05f + (int)hit.Weight * 0.02f);
            if (!Member.Alive)
            {
                EnterFallen();
                return new HitResult { Outcome = HitOutcome.Killed, Damage = damage };
            }
            if (!HyperArmor(hit.Weight)) EnterHurt(hit.Weight, hit.Direction, hit.Push);
            return new HitResult { Outcome = HitOutcome.Hit, Damage = damage };
        }

        private void EnterHurt(HitWeight weight, Vector3 direction, float push)
        {
            if (State == PlayerState.Climb || State == PlayerState.Swim) return;
            CancelCombat();
            SetState(PlayerState.Hurt);
            knocked = weight >= HitWeight.Heavy;
            gettingUp = false;
            hurtDuration = knocked ? 0.95f : 0.36f;
            invulnerable = knocked ? 1.9f : 0.42f;
            planar = MathUtil.FlatDirection(direction, -transform.forward) * (knocked ? Mathf.Max(push, 6f) : Mathf.Max(push * 0.6f, 2f));
            vertical = knocked ? 3.2f : 0f;
            if (knocked) FaceNow(-direction);
            PlayClip(knocked ? "Knockdown" : "HitLight", 0.04f);
        }

        private void StepHurt(float dt)
        {
            planar = Vector3.MoveTowards(planar, Vector3.zero, (knocked ? 9f : 14f) * dt);
            vertical = body.isGrounded && vertical <= 0f ? -5f : vertical - Gravity * dt;
            MoveBody(planar + Vector3.up * vertical, dt);
            if (TryEnterWater()) return;
            bool canTech = stateTime > (knocked && !gettingUp ? 0.42f : 0.16f);
            if (canTech && Game.Controls.ConsumeDodge() && TryDodge()) return;
            if (stateTime < hurtDuration) return;
            if (knocked && !gettingUp)
            {
                gettingUp = true;
                stateTime = 0f;
                hurtDuration = 0.72f;
                PlayClip("GetUp", 0.08f, 1.1f);
                return;
            }
            SetState(body.isGrounded ? PlayerState.Ground : PlayerState.Air);
        }

        private void EnterFallen()
        {
            CancelCombat();
            SetState(PlayerState.Fallen);
            fallenTimer = 1.7f;
            fallenHandled = false;
            LockTarget = null;
            planar = Vector3.zero;
            PlayClip("Death", 0.08f);
            Game.Audio.Play("fallen", Center, 0.9f);
            Game.Clock.SlowMotion(0.35f, 0.5f, 0.5f);
        }

        private void StepFallen(float dt)
        {
            vertical = body.isGrounded ? -4f : vertical - Gravity * dt;
            MoveBody(Vector3.up * vertical, dt);
            fallenTimer -= dt;
            if (fallenTimer > 0f || fallenHandled) return;
            fallenHandled = true;
            invulnerable = 1.2f;
            if (!Game.Party.SwitchToNextAlive()) Game.Ui.ShowDefeat();
        }

        /// <summary>Bangkit di titik teleportasi terdekat setelah seluruh tim tumbang.</summary>
        public void Respawn(Vector3 position)
        {
            Game.Party.RestoreAll();
            Stamina = MaxStamina;
            LockTarget = null;
            Teleport(position, transform.eulerAngles.y);
            Game.Party.Switch(0, true);
            SetState(PlayerState.Ground);
            invulnerable = 2f;
        }
    }
}

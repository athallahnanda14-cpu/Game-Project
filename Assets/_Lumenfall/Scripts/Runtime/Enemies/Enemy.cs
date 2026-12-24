using UnityEngine;

namespace Lumenfall
{
    public enum EnemyState
    {
        Idle,
        Alert,
        Chase,
        Circle,
        Attack,
        Recover,
        Flinch,
        Airborne,
        Down,
        Broken,
        Executed,
        Ice,
        Return,
        Dead
    }

    /// <summary>
    /// Tubuh musuh: nyawa, ketahanan, meter hancur, elemen, dan fisika terlempar.
    /// Pengambilan keputusan dipisahkan ke kelas EnemyBrain.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class Enemy : Combatant
    {
        private const float Gravity = 21f;

        private CharacterController body;
        private EnemyBrain brain;
        private Vector3 slide;
        private float vertical;
        private float poise;
        private float poiseRecover;
        private float juggle;
        private float auraTimer;
        private float burnTimer;
        private float burnTick;
        private float burnDamage;
        private float iceTimer;
        private float deathTimer;
        private bool dissolving;
        private float breakDecay;

        public EnemyData Data { get; private set; }
        public int Level { get; private set; }
        public string CampId { get; private set; }
        public Vector3 Home { get; private set; }
        public EnemyState State { get; private set; }
        public float StateTime { get; private set; }
        public float Health { get; private set; }
        public float MaxHealth { get; private set; }
        public float Attack { get; private set; }
        public float Defense { get; private set; }
        public float BreakValue { get; private set; }
        public Element Aura { get; private set; }
        public bool Aggro { get; private set; }
        public int ChainedFlinches { get; private set; }
        public bool Broken => State == EnemyState.Broken;
        public bool Airborne => State == EnemyState.Airborne;
        public bool Executing => State == EnemyState.Executed;
        public bool Procedural { get; private set; }
        public float VisualScale { get; private set; } = 1f;
        public float LastHitTime { get; private set; } = -10f;
        public EnemyBrain Brain => brain;

        public override bool Alive => State != EnemyState.Dead && Health > 0f;
        public override float BodyRadius => Data != null ? Data.radius : 0.4f;
        public override float BodyHeight => Data != null ? Data.height : 1.7f;
        public Transform EyePoint => Visual != null && Visual.head != null ? Visual.head : transform;

        private static Game Game => Game.Instance;

        public void Setup(EnemyData data, int level, string campId, Vector3 home, float yaw)
        {
            Data = data;
            Level = Mathf.Max(1, level);
            CampId = campId;
            Home = home;
            float scale = DamageFormula.LevelScale(Level);
            MaxHealth = data.hp * scale * (1f + Level * 0.02f);
            Health = MaxHealth;
            Attack = data.attack * scale;
            Defense = data.defense * (1f + Level * 0.03f);
            poise = data.poise;
            VisualScale = data.scale > 0f ? data.scale : 1f;

            gameObject.layer = WorldMask.CharacterLayer;
            // Dimatikan selama dipindah. Kalau tidak, gerakan pertamanya masih dihitung dari titik nol dunia dan musuh jatuh menembus tanah.
            body = GetComponent<CharacterController>();
            body.enabled = false;
            body.radius = data.radius;
            body.height = Mathf.Max(data.height, data.radius * 2f);
            body.center = new Vector3(0f, body.height * 0.5f + 0.02f, 0f);
            body.stepOffset = Mathf.Min(0.45f, body.height * 0.3f);
            body.slopeLimit = 55f;
            body.skinWidth = 0.03f;
            transform.SetPositionAndRotation(home, Quaternion.Euler(0f, yaw, 0f));
            body.enabled = true;

            GameObject prefab = Game.Catalog.Prefab(data.prefab);
            GameObject model = prefab != null ? Instantiate(prefab, transform) : new GameObject(data.prefab);
            if (prefab == null) model.transform.SetParent(transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            Visual = model.GetComponent<CharacterVisual>();
            if (Visual == null) Visual = model.AddComponent<CharacterVisual>();
            Visual.Prepare();
            if (Visual.model != null) Visual.model.localScale = Vector3.one * VisualScale;
            if (!string.IsNullOrEmpty(data.weapon)) Visual.EquipWeapon(data.weapon, WeaponKind.Sword);
            Procedural = Visual.animationPlayer == null;

            switch (data.behaviour)
            {
                case "slime": brain = new SlimeBrain(this); break;
                case "eye": brain = new EyeBrain(this); break;
                case "golem": brain = new GolemBrain(this); break;
                case "boss": brain = new BossBrain(this); break;
                default: brain = new SoldierBrain(this); break;
            }
            SetState(EnemyState.Idle);
            Visual.SetDissolveInstant(1f);
            Visual.SetDissolve(0f, 1.6f, ElementPalette.Of(data.Element));
        }

        public void SetState(EnemyState next)
        {
            EnemyState previous = State;
            State = next;
            StateTime = 0f;
            if (previous == EnemyState.Attack && next != EnemyState.Attack) brain?.OnAttackInterrupted();
            brain?.OnStateChanged(previous, next);
        }

        public void Play(string clip, float fade = 0.12f, float speed = 1f, bool restart = true)
        {
            if (Visual.animationPlayer != null) Visual.animationPlayer.Play(clip, fade, speed, restart);
        }

        public void PlayCycle(string clip, float fade, float speed)
        {
            if (Visual.animationPlayer != null) Visual.animationPlayer.PlayCycle(clip, fade, speed);
        }

        public void Alert(bool spread)
        {
            if (Aggro || !Alive) return;
            Aggro = true;
            if (State == EnemyState.Idle || State == EnemyState.Return) SetState(EnemyState.Alert);
            if (spread) Game.Enemies.AlertCamp(this);
        }

        public void CalmDown()
        {
            Aggro = false;
            Health = MaxHealth;
            BreakValue = 0f;
        }

        public void Face(Vector3 direction, float sharpness, float dt)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) return;
            transform.rotation = MathUtil.Damp(transform.rotation, Quaternion.LookRotation(direction), sharpness, dt);
        }

        public void Move(Vector3 planarVelocity, float dt)
        {
            vertical = body.isGrounded && vertical <= 0f ? -5f : vertical - Gravity * dt;
            slide = Vector3.MoveTowards(slide, Vector3.zero, 13f * dt);
            body.Move((planarVelocity + slide + Vector3.up * vertical) * dt);
        }

        public bool Grounded => body.isGrounded;

        /// <summary>Digeser paksa, misalnya oleh pusaran.</summary>
        public void Drag(Vector3 delta)
        {
            if (Data.boss) return;
            body.Move(delta * (Data.heavy ? 0.35f : 1f));
        }

        public void Leap(Vector3 velocity)
        {
            slide = MathUtil.Flat(velocity);
            vertical = velocity.y;
        }

        public void WarpTo(Vector3 position)
        {
            body.enabled = false;
            transform.position = position;
            body.enabled = true;
        }

        private void Update()
        {
            if (Data == null || Game == null || Game.Mode == GameMode.Title) return;
            AdvanceLocalTime();
            float dt = LocalDelta;
            UpdateStatus(Time.deltaTime);
            if (dt > 0f && (Game.Mode == GameMode.Playing || !Standing))
            {
                StateTime += dt;
                Step(dt);
                // Musuh yang terdorong menembus daratan dikembalikan ke tempatnya.
                Vector3 place = transform.position;
                if (place.y < Game.World.Height(place.x, place.z) - 4f) WarpTo(Home);
            }
            else if (dt > 0f)
            {
                if (State == EnemyState.Attack) SetState(EnemyState.Circle);
                if (!Procedural) PlayCycle(brain.IdleClip, 0.3f, 1f);
            }
            if (iceTimer > 0f) dt = 0f;
            Visual.Wind = Game.Lighting.WindVector * 2f - body.velocity * 0.3f;
            Visual.Tick(dt);
            if (Procedural) brain.Animate(Time.deltaTime);
        }

        /// <summary>Benar selama musuh berdiri dan dikendalikan otaknya, bukan terlempar atau tumbang.</summary>
        private bool Standing => State <= EnemyState.Recover || State == EnemyState.Return;

        private void Step(float dt)
        {
            switch (State)
            {
                case EnemyState.Flinch:
                    Move(Vector3.zero, dt);
                    if (StateTime > 0.40f) SetState(EnemyState.Circle);
                    break;
                case EnemyState.Airborne:
                    StepAirborne(dt);
                    break;
                case EnemyState.Down:
                    Move(Vector3.zero, dt);
                    if (StateTime > 0.62f && StateTime - dt <= 0.62f) Play("GetUp", 0.1f, 1.2f);
                    if (StateTime > 1.25f) SetState(EnemyState.Circle);
                    break;
                case EnemyState.Broken:
                    Move(Vector3.zero, dt);
                    BreakValue = Mathf.MoveTowards(BreakValue, 0f, Data.breakGauge * dt / BrokenDuration);
                    if (StateTime > BrokenDuration) EndBreak();
                    break;
                case EnemyState.Executed:
                    Move(Vector3.zero, dt);
                    if (StateTime > 2.4f) EndBreak();
                    break;
                case EnemyState.Ice:
                    Move(Vector3.zero, dt);
                    iceTimer -= dt;
                    if (iceTimer <= 0f) Thaw();
                    break;
                case EnemyState.Dead:
                    StepDead(dt);
                    break;
                default:
                    brain.Tick(dt);
                    break;
            }
        }

        private float BrokenDuration => Data.boss ? 7f : Data.heavy ? 6f : 4.6f;

        private void EndBreak()
        {
            BreakValue = 0f;
            poise = Data.poise;
            Visual.SetAura(Color.white, 0f);
            SetState(EnemyState.Circle);
        }

        private void UpdateStatus(float dt)
        {
            if (auraTimer > 0f)
            {
                auraTimer -= dt;
                if (auraTimer <= 0f) SetElementAura(Element.None);
            }
            poiseRecover -= dt;
            if (poiseRecover <= 0f)
            {
                poise = Mathf.MoveTowards(poise, Data.poise, Data.poise * dt);
                if (poiseRecover < -1.2f) ChainedFlinches = 0;
            }
            breakDecay -= dt;
            if (breakDecay <= 0f && State != EnemyState.Broken && State != EnemyState.Executed) BreakValue = Mathf.MoveTowards(BreakValue, 0f, Data.breakGauge * 0.035f * dt);
            if (burnTimer <= 0f || !Alive) return;
            burnTimer -= dt;
            burnTick -= dt;
            if (burnTick > 0f) return;
            burnTick = 0.5f;
            ApplyDirectDamage(burnDamage, Element.Ignis, string.Empty);
            Game.Vfx.Motes(Center, ElementPalette.Of(Element.Ignis), 6, 0.5f, 2f, 0.24f);
        }

        private void SetElementAura(Element element)
        {
            Aura = element;
            if (element == Element.None)
            {
                Visual.SetAura(Color.white, 0f);
                return;
            }
            auraTimer = 7f;
            Visual.SetAura(ElementPalette.Of(element) * 1.4f, 0.5f);
        }

        // ------------------------------------------------------------------ menerima serangan

        public override HitResult ReceiveHit(in HitInfo hit)
        {
            if (!Alive || (State == EnemyState.Dead)) return HitResult.Missed;
            if (brain.Untouchable) return new HitResult { Outcome = HitOutcome.Dodged };
            LastHitTime = Time.time;
            if (!Aggro) Alert(true);

            Reaction reaction = Reaction.None;
            if (hit.ApplyElement)
            {
                reaction = DamageFormula.React(Aura, hit.Element);
                if (reaction == Reaction.None) SetElementAura(hit.Element);
                else SetElementAura(Element.None);
            }

            bool critical = Random.value < hit.CritRate;
            float vulnerability = State == EnemyState.Broken || State == EnemyState.Executed ? 1.5f : State == EnemyState.Ice ? 1.25f : 1f;
            float damage = DamageFormula.Compute(hit, Defense, vulnerability, DamageFormula.ReactionMultiplier(reaction), critical, Random.Range(0.95f, 1.05f));
            Health = Mathf.Max(0f, Health - damage);

            Color color = ElementPalette.Of(hit.Element);
            Visual.Flash(Color.Lerp(Color.white, color, 0.25f), 0.95f);
            Game.Vfx.Impact(hit.Point, hit.Direction, hit.Element, hit.Weight, critical);
            Game.Audio.Play(hit.Sound, hit.Point, hit.Weight >= HitWeight.Heavy ? 0.95f : 0.72f);
            Game.Audio.Play(brain.HurtSound, hit.Point, 0.4f);
            if (critical) Game.Audio.Play("crit", hit.Point, 0.5f);
            ShakeBody(0.045f + (int)hit.Weight * 0.03f, 0.12f + hit.HitStop);
            Freeze(hit.HitStop * 1.15f);
            GameEvents.ShowDamage(new DamageText
            {
                Position = hit.Point + Vector3.up * 0.35f + Random.insideUnitSphere * 0.25f,
                Amount = damage,
                Element = hit.Element,
                Critical = critical,
                Label = DamageFormula.ReactionName(reaction)
            });

            if (Health <= 0f)
            {
                Die(hit);
                return new HitResult { Outcome = HitOutcome.Killed, Damage = damage, Reaction = reaction };
            }

            AddBreak(hit.Break * (hit.Weight >= HitWeight.Heavy ? 1.15f : 1f), reaction);
            TriggerReaction(reaction, hit);
            if (State != EnemyState.Broken && State != EnemyState.Executed && State != EnemyState.Ice) React(hit);
            else if (State == EnemyState.Broken && !Data.heavy && hit.Launch > 5f) Launch(hit);
            return new HitResult { Outcome = critical ? HitOutcome.Critical : HitOutcome.Hit, Damage = damage, Reaction = reaction };
        }

        private void AddBreak(float amount, Reaction reaction)
        {
            if (State == EnemyState.Broken || State == EnemyState.Executed || Data.breakGauge <= 0f) return;
            if (reaction == Reaction.Eclipse) amount += 26f;
            else if (reaction != Reaction.None) amount += 10f;
            BreakValue += amount;
            breakDecay = 4f;
            if (BreakValue >= Data.breakGauge) BecomeBroken();
        }

        private void BecomeBroken()
        {
            BreakValue = Data.breakGauge;
            SetState(EnemyState.Broken);
            Play(Data.boss ? "BossStagger" : "EnemyStagger", 0.08f, Data.boss ? 0.55f : 0.45f);
            Visual.SetAura(new Color(1.6f, 1.3f, 0.6f), 0.7f);
            Game.Vfx.Star(Center, new Color(1f, 0.9f, 0.6f), 5f, 0.4f);
            Game.Vfx.Ring(Center, new Color(1f, 0.85f, 0.5f), 5f, 0.45f);
            Game.Vfx.Sparks(Center, Vector3.up, new Color(1f, 0.85f, 0.5f), 50, 12f, 1.4f, 0.15f);
            Game.Audio.Play("break", Center, 1f);
            Game.View.Shake(0.6f);
            Game.Clock.SlowMotion(0.25f, 0.22f, 0.3f);
            GameEvents.ShowDamage(new DamageText { Position = Center + Vector3.up * 0.9f, Label = "HANCUR" });
            GameEvents.RaisePerformed("break");
        }

        private void TriggerReaction(Reaction reaction, in HitInfo hit)
        {
            switch (reaction)
            {
                case Reaction.Freeze:
                    if (!Data.boss) FreezeSolid(Data.heavy ? 1.2f : 2.3f);
                    break;
                case Reaction.Blaze:
                    burnTimer = 4f;
                    burnTick = 0.3f;
                    burnDamage = Mathf.Max(1f, hit.Attack * 0.22f);
                    break;
                case Reaction.Swirl:
                    Game.Enemies.Pull(transform.position, 5f, 0.7f);
                    Game.Vfx.Shockwave(transform.position, ElementPalette.Of(Element.Ventus), 4f, 0.4f);
                    break;
                case Reaction.Steam:
                case Reaction.Melt:
                    Game.Vfx.Dust(Center, new Color(0.95f, 0.95f, 1f), 10, 3f, 1.4f);
                    break;
                case Reaction.Eclipse:
                    Game.Vfx.Ring(Center, ElementPalette.Of(Element.Umbra), 4.4f, 0.4f);
                    Game.Vfx.Ring(Center, ElementPalette.Of(Element.Lux), 3.2f, 0.32f);
                    break;
            }
            if (reaction != Reaction.None) Game.Audio.Play("reaction", hit.Point, 0.6f);
        }

        public void FreezeSolid(float seconds)
        {
            if (!Alive || State == EnemyState.Broken || State == EnemyState.Executed) return;
            iceTimer = Mathf.Max(iceTimer, seconds);
            SetState(EnemyState.Ice);
            Visual.SetAura(new Color(1.2f, 2.0f, 2.4f), 1.6f);
            Game.Vfx.Dust(Center, new Color(0.85f, 0.97f, 1f), 8, 1.6f, 1.2f);
        }

        private void Thaw()
        {
            iceTimer = 0f;
            Visual.SetAura(Color.white, 0f);
            Game.Vfx.Sparks(Center, Vector3.up, new Color(0.8f, 0.96f, 1f), 24, 6f, 1.4f, 0.14f);
            Game.Audio.Play("ice", Center, 0.6f, 1.2f);
            if (body.isGrounded) SetState(EnemyState.Circle);
            else
            {
                SetState(EnemyState.Airborne);
                Play("EnemyAir", 0.1f);
            }
        }

        private void React(in HitInfo hit)
        {
            bool airborne = State == EnemyState.Airborne;
            poiseRecover = 1.6f;
            float armor = State == EnemyState.Attack ? brain.AttackArmor : 1f;
            poise -= hit.Poise / armor;
            if (airborne)
            {
                juggle += 1f;
                float lift = Mathf.Max(hit.Launch, 2.2f) / (1f + juggle * 0.05f);
                vertical = hit.Launch < 0f ? hit.Launch : lift;
                slide = hit.Direction * hit.Push;
                Play("EnemyAir", 0.04f);
                return;
            }
            if (poise > 0f || Data.boss) 
            {
                if (!Data.heavy && !Data.boss) slide = hit.Direction * (hit.Push * 0.5f);
                return;
            }
            poise = Data.poise;
            if (Data.heavy)
            {
                if (hit.Weight >= HitWeight.Heavy && State != EnemyState.Attack) Flinch(hit, 0.5f);
                return;
            }
            if (hit.Launch >= 5f)
            {
                Launch(hit);
                return;
            }
            // Setelah beberapa kali tersentak berturut-turut, musuh menahan diri lalu membalas.
            if (ChainedFlinches >= 7 && hit.Weight < HitWeight.Heavy) return;
            Flinch(hit, 1f);
        }

        private void Flinch(in HitInfo hit, float pushScale)
        {
            ChainedFlinches++;
            slide = hit.Direction * (hit.Push * pushScale);
            if (Data.heavy == false) transform.rotation = Quaternion.LookRotation(-MathUtil.FlatDirection(hit.Direction, transform.forward));
            SetState(EnemyState.Flinch);
            Play(hit.Weight >= HitWeight.Heavy ? "EnemyStagger" : "EnemyHit", 0.03f);
        }

        private void Launch(in HitInfo hit)
        {
            juggle = 0f;
            vertical = hit.Launch;
            slide = hit.Direction * hit.Push;
            transform.rotation = Quaternion.LookRotation(-MathUtil.FlatDirection(hit.Direction, transform.forward));
            SetState(EnemyState.Airborne);
            Play("EnemyAir", 0.05f);
        }

        private void StepAirborne(float dt)
        {
            vertical -= Gravity * (0.78f + juggle * 0.045f) * dt;
            vertical = Mathf.Max(vertical, -24f);
            slide = Vector3.MoveTowards(slide, Vector3.zero, 2.2f * dt);
            body.Move((slide + Vector3.up * vertical) * dt);
            if (!body.isGrounded || vertical > 0f || StateTime < 0.12f) return;
            Game.Vfx.Landing(transform.position, 0.6f);
            Game.Audio.Play("land_heavy", transform.position, 0.5f);
            slide *= 0.4f;
            SetState(EnemyState.Down);
            Play("Knockdown", 0.06f, 1.4f);
        }

        /// <summary>Dipanggil ketika pemain menangkis sempurna serangan musuh ini.</summary>
        public void OnParried(in HitInfo hit)
        {
            Freeze(0.15f);
            ShakeBody(0.08f, 0.28f);
            AddBreak(Data.boss ? 17f : Data.heavy ? 22f : 30f, Reaction.None);
            if (State == EnemyState.Broken) return;
            if (!brain.InterruptedByParry()) return;
            slide = -transform.forward * (Data.heavy || Data.boss ? 2f : 5f);
            SetState(EnemyState.Recover);
            brain.RecoverFor(Data.boss ? 1.5f : 1.25f);
            Play(Data.boss ? "BossStagger" : "EnemyStagger", 0.05f, Data.boss ? 1.5f : 1.25f);
        }

        public void BeginExecution()
        {
            SetState(EnemyState.Executed);
            slide = Vector3.zero;
        }

        /// <summary>Kerusakan berkala tanpa reaksi tubuh.</summary>
        private void ApplyDirectDamage(float amount, Element element, string label)
        {
            amount = Mathf.Max(1f, Mathf.Round(amount * DamageFormula.DefenseMultiplier(Defense)));
            Health = Mathf.Max(Data.boss ? 1f : 0f, Health - amount);
            GameEvents.ShowDamage(new DamageText { Position = Center + Vector3.up * 0.4f, Amount = amount, Element = element, Label = label });
            if (Health > 0f) return;
            Die(new HitInfo { Direction = -transform.forward, Element = element, Weight = HitWeight.Light, Point = Center });
        }

        // ------------------------------------------------------------------ mati

        private void Die(in HitInfo hit)
        {
            Health = 0f;
            iceTimer = 0f;
            slide = hit.Direction * Mathf.Max(hit.Push, 3f);
            vertical = Mathf.Max(hit.Launch * 0.8f, body.isGrounded ? 2f : 1f);
            SetState(EnemyState.Dead);
            deathTimer = Data.boss ? 3.4f : 1.15f;
            dissolving = false;
            Play("EnemyDeath", 0.06f, Data.boss ? 0.7f : 1.15f);
            Color color = ElementPalette.Of(hit.Element);
            Game.Vfx.ElementBurst(hit.Element, Center, Data.boss ? 2.6f : 0.9f);
            Game.Vfx.Motes(Center, color, 24, 0.7f, 2.2f, 0.22f);
            Game.Audio.Play(brain.DeathSound, Center, 0.9f);
            if (Data.boss) Game.Clock.SlowMotion(0.12f, 0.9f, 0.7f);
            GameEvents.RaiseEnemyDefeated(this);
        }

        private void StepDead(float dt)
        {
            vertical = body.isGrounded && vertical <= 0f ? -4f : vertical - Gravity * dt;
            slide = Vector3.MoveTowards(slide, Vector3.zero, 7f * dt);
            if (body.enabled) body.Move((slide + Vector3.up * vertical) * dt);
            deathTimer -= dt;
            if (deathTimer <= 0.75f && !dissolving)
            {
                dissolving = true;
                Visual.SetDissolve(1f, 1.5f, ElementPalette.Of(Data.Element));
                Game.Vfx.Motes(Center, ElementPalette.Of(Data.Element), 26, 0.8f, 1.8f, 0.2f);
            }
            if (deathTimer <= 0f) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (Game != null && Game.Enemies != null) Game.Enemies.Forget(this);
        }
    }
}

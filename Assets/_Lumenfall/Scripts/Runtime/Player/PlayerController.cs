using UnityEngine;

namespace Lumenfall
{
    public enum PlayerState
    {
        Ground,
        Air,
        Dash,
        Attack,
        Plunge,
        Parry,
        Skill,
        Ultimate,
        Hurt,
        Climb,
        Mantle,
        Glide,
        Swim,
        Fallen,
        Scripted
    }

    /// <summary>
    /// Gerak pemain: lari, lompat, elak, panjat, melayang, dan berenang.
    /// Bagian tempur berada di PlayerController.Combat.cs.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed partial class PlayerController : Combatant
    {
        private const float WalkSpeed = 1.7f;
        private const float RunSpeed = 4.9f;
        private const float SprintSpeed = 7.6f;
        private const float GlideSpeed = 7.4f;
        private const float SwimSpeed = 2.7f;
        private const float SwimFastSpeed = 4.4f;
        private const float ClimbSpeed = 1.9f;
        private const float Gravity = 23f;
        private const float JumpSpeed = 8.4f;
        private const float DashTime = 0.36f;
        private const float DashDistance = 4.9f;
        private const float WaistDepth = 1.12f;

        public const float MaxStamina = 120f;

        private CharacterController body;
        private Vector3 planar;
        private float vertical;
        private float coyote;
        private float stateTime;
        private float sprintHold;
        private float staminaDelay;
        private float stepDistance;
        private float airTime;
        private float highestY;
        private float dashCooldown;
        private int airDashes;
        private int airJumps;
        private Vector3 dashDirection;
        private bool dashBackward;
        private Vector3 wallNormal;
        private float wallPush;
        private float climbLock;
        private Vector3 mantleFrom;
        private Vector3 mantleTo;
        private float mantleAround;
        private float climbBlocked;
        private float drownTimer;
        private float swimDepth = WaistDepth;
        private float lean;
        private float lastYaw;
        private float safeTimer;
        private float weaponTimer;
        private bool weaponShown;
        private string landClip;
        private float landTimer;

        public PlayerState State { get; private set; } = PlayerState.Ground;
        public PartyMember Member { get; private set; }
        public float Stamina { get; private set; } = MaxStamina;
        public Vector3 SafePosition { get; private set; }
        public bool Grounded => body != null && body.isGrounded;
        public bool Swimming => State == PlayerState.Swim;
        public bool Exploring => State == PlayerState.Climb || State == PlayerState.Glide || State == PlayerState.Swim || State == PlayerState.Mantle;
        public float CameraHeight => State == PlayerState.Swim ? 1.05f : 1.36f;
        public float CameraExtraDistance => State == PlayerState.Glide ? 1.6f : State == PlayerState.Climb ? 0.7f : 0f;
        public float CameraFovOffset => State == PlayerState.Dash ? 5f : Sprinting ? 4f : State == PlayerState.Glide ? 5f : 0f;
        public bool Sprinting { get; private set; }

        public override bool Alive => Member != null && Member.Alive;
        public override float BodyRadius => 0.32f;
        public override float BodyHeight => 1.62f;

        private Game Game => Game.Instance;

        private void Awake()
        {
            body = GetComponent<CharacterController>();
        }

        public void OnMemberChanged(PartyMember member, bool animated)
        {
            Member = member;
            Visual = member.Visual;
            weaponShown = false;
            Visual.SetWeaponVisible(false);
            if (!animated)
            {
                Visual.animationPlayer?.Play("Idle", 0f);
                return;
            }
            OnSwitchedIn();
        }

        public void Teleport(Vector3 position, float yaw)
        {
            body.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            body.enabled = true;
            planar = Vector3.zero;
            vertical = -2f;
            SafePosition = position;
            lastYaw = yaw;
            SetState(PlayerState.Ground);
            if (Visual != null && Visual.springs != null) Visual.springs.Teleported();
            Game.View.SnapBehind(yaw);
        }

        /// <summary>Mengunci pemain untuk dialog atau adegan, sambil memutar klip tertentu.</summary>
        public void EnterScripted(string clip, Vector3 lookAt)
        {
            CancelCombat();
            SetState(PlayerState.Scripted);
            planar = Vector3.zero;
            Vector3 direction = MathUtil.Flat(lookAt - transform.position);
            if (direction.sqrMagnitude > 0.01f) scriptedFacing = Quaternion.LookRotation(direction);
            else scriptedFacing = transform.rotation;
            ShowWeapon(false);
            PlayClip(clip, 0.2f);
        }

        /// <summary>Mundur sampai cukup jauh dari lawan bicara supaya punggung pemain tidak menutupi kamera percakapan.</summary>
        public void StepBackFrom(Vector3 point, float distance)
        {
            Vector3 away = MathUtil.Flat(transform.position - point);
            float missing = distance - away.magnitude;
            if (missing > 0.05f) body.Move(MathUtil.FlatDirection(away, -transform.forward) * missing + Vector3.down * 0.2f);
        }

        private Quaternion scriptedFacing = Quaternion.identity;

        public void ExitScripted()
        {
            if (State == PlayerState.Scripted) SetState(PlayerState.Ground);
        }

        private void PlayClip(string clip, float fade = 0.1f, float speed = 1f, bool restart = true)
        {
            if (Visual != null && Visual.animationPlayer != null) Visual.animationPlayer.Play(clip, fade, speed, restart);
        }

        private void PlayCycle(string clip, float fade, float speed)
        {
            if (Visual != null && Visual.animationPlayer != null) Visual.animationPlayer.PlayCycle(clip, fade, speed);
        }

        private void SetState(PlayerState next)
        {
            if (State == PlayerState.Glide && next != PlayerState.Glide && Visual != null) Visual.ShowWings(false);
            State = next;
            stateTime = 0f;
            if (next != PlayerState.Ground) Sprinting = false;
        }

        private void Update()
        {
            if (Game == null || Member == null || Visual == null || Game.Mode == GameMode.Title) return;
            AdvanceLocalTime();
            float dt = LocalDelta;
            if (Game.Mode == GameMode.Playing)
            {
                HandleSwitchInput();
                HandleLockInput();
            }
            UpdateStamina(Time.deltaTime);
            UpdateCombatTimers(Time.deltaTime);
            if (dt > 0f)
            {
                stateTime += dt;
                StepState(dt);
                SeparateFromEnemies(dt);
                UpdateLean(dt);
            }
            UpdateWeaponVisibility(Time.deltaTime);
            UpdateSafePosition(Time.deltaTime);
            Visual.Wind = Game.Lighting.WindVector * 3f - body.velocity * 0.35f;
            Visual.Tick(dt);
        }

        private void StepState(float dt)
        {
            switch (State)
            {
                case PlayerState.Ground: StepGround(dt); break;
                case PlayerState.Air: StepAir(dt); break;
                case PlayerState.Dash: StepDash(dt); break;
                case PlayerState.Attack: StepAttack(dt); break;
                case PlayerState.Plunge: StepPlunge(dt); break;
                case PlayerState.Parry: StepParry(dt); break;
                case PlayerState.Skill: StepSkill(dt); break;
                case PlayerState.Ultimate: StepUltimate(dt); break;
                case PlayerState.Hurt: StepHurt(dt); break;
                case PlayerState.Climb: StepClimb(dt); break;
                case PlayerState.Mantle: StepMantle(dt); break;
                case PlayerState.Glide: StepGlide(dt); break;
                case PlayerState.Swim: StepSwim(dt); break;
                case PlayerState.Fallen: StepFallen(dt); break;
                case PlayerState.Scripted: StepScripted(dt); break;
            }
        }

        // ------------------------------------------------------------------ dasar gerak

        private Vector3 WishDirection()
        {
            Vector2 input = Game.Controls.Move;
            Vector3 wish = Game.View.PlanarForward * input.y + Game.View.PlanarRight * input.x;
            return Vector3.ClampMagnitude(wish, 1f);
        }

        private void Face(Vector3 direction, float sharpness, float dt)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0004f) return;
            transform.rotation = MathUtil.Damp(transform.rotation, Quaternion.LookRotation(direction), sharpness, dt);
        }

        private void FaceNow(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0004f) transform.rotation = Quaternion.LookRotation(direction);
        }

        private CollisionFlags MoveBody(Vector3 velocity, float dt)
        {
            return body.Move(velocity * dt);
        }

        private bool SpendStamina(float amount)
        {
            if (Stamina <= 1f) return false;
            Stamina = Mathf.Max(0f, Stamina - amount);
            staminaDelay = 0.85f;
            return true;
        }

        private void UpdateStamina(float dt)
        {
            staminaDelay -= dt;
            if (staminaDelay > 0f || State == PlayerState.Climb || State == PlayerState.Glide || State == PlayerState.Swim) return;
            Stamina = Mathf.Min(MaxStamina, Stamina + 34f * dt);
        }

        private void UpdateSafePosition(float dt)
        {
            safeTimer -= dt;
            if (safeTimer > 0f || State != PlayerState.Ground || !body.isGrounded) return;
            safeTimer = 0.6f;
            if (transform.position.y > WorldService.SeaLevel - 0.3f) SafePosition = transform.position;
        }

        private void UpdateLean(float dt)
        {
            float yaw = transform.eulerAngles.y;
            float turn = Mathf.DeltaAngle(lastYaw, yaw) / Mathf.Max(dt, 0.001f);
            lastYaw = yaw;
            float target = 0f;
            if (State == PlayerState.Ground && planar.magnitude > 3f) target = Mathf.Clamp(-turn * 0.03f, -11f, 11f);
            else if (State == PlayerState.Glide) target = Mathf.Clamp(-turn * 0.16f, -26f, 26f);
            lean = MathUtil.Damp(lean, target, 8f, dt);
            if (Visual.model != null) Visual.model.localRotation = Quaternion.Euler(0f, 0f, lean);
        }

        private void Footsteps(float speed, float dt)
        {
            stepDistance += speed * dt;
            float stride = speed > 6.2f ? 2.0f : speed > 2.6f ? 1.36f : 0.78f;
            if (stepDistance < stride) return;
            stepDistance = 0f;
            Surface surface = Game.World.SurfaceAt(transform.position);
            string key;
            switch (surface)
            {
                case Surface.Sand: key = "step_sand"; break;
                case Surface.Snow: key = "step_snow"; break;
                case Surface.Stone: key = "step_stone"; break;
                case Surface.Wood: key = "step_wood"; break;
                default: key = "step_grass"; break;
            }
            Game.Audio.Play(key, transform.position, speed > 6f ? 0.5f : 0.34f);
            if (speed > 6f || surface == Surface.Sand || surface == Surface.Snow)
            {
                Game.Vfx.Dust(transform.position + Vector3.up * 0.05f, VfxSystem.GroundColor(transform.position), 2, 0.9f, 0.42f);
            }
        }

        private float WaterDepth()
        {
            Vector3 p = transform.position;
            return WorldService.SeaLevel - Mathf.Max(p.y, Game.World.Height(p.x, p.z));
        }

        private bool TryEnterWater()
        {
            if (transform.position.y > WorldService.SeaLevel - WaistDepth || WaterDepth() < WaistDepth) return false;
            CancelCombat();
            SetState(PlayerState.Swim);
            Vector3 surface = new Vector3(transform.position.x, WorldService.SeaLevel + 0.05f, transform.position.z);
            Game.Vfx.GroundRing(surface, new Color(0.8f, 0.95f, 1f), 1.6f, 0.7f);
            Game.Vfx.Sparks(surface, Vector3.up, new Color(0.8f, 0.94f, 1f), 26, 5f, 0.8f, 0.12f);
            Game.Audio.Play("splash", surface, Mathf.Clamp(-vertical * 0.08f, 0.35f, 1f));
            vertical = Mathf.Max(vertical * 0.25f, -3f);
            swimDepth = 1.26f;
            drownTimer = 0f;
            return true;
        }

        // ------------------------------------------------------------------ darat

        private void StepGround(float dt)
        {
            if (TryCombatActions()) return;
            InputService controls = Game.Controls;
            Vector3 wish = WishDirection();
            float amount = wish.magnitude;

            sprintHold = controls.SprintHeld ? sprintHold + dt : 0f;
            Sprinting = sprintHold > 0.05f && amount > 0.4f && Stamina > 1f;
            float speed = amount < 0.08f ? 0f : amount < 0.55f ? WalkSpeed : RunSpeed;
            if (Sprinting)
            {
                speed = SprintSpeed;
                if (Game.Enemies.InCombat) SpendStamina(9f * dt);
            }
            if (landTimer > 0f)
            {
                landTimer -= dt;
                if (landClip == "LandRoll") speed = Mathf.Max(speed, 4.2f) * 0.8f;
                else speed *= 0.55f;
            }

            Vector3 target = amount > 0.08f ? wish.normalized * speed : Vector3.zero;
            planar = Vector3.MoveTowards(planar, target, (speed > 0f ? 34f : 42f) * dt);
            Face(wish, 15f, dt);

            if (controls.ConsumeJump())
            {
                Jump(JumpSpeed);
                return;
            }

            vertical = body.isGrounded ? -5f : vertical - Gravity * dt;
            Vector3 slope = Vector3.zero;
            if (body.isGrounded) slope = SlideOnSteep();
            CollisionFlags flags = MoveBody(planar + slope + Vector3.up * vertical, dt);
            if (TryEnterWater()) return;
            if ((flags & CollisionFlags.Sides) != 0 && TryStartClimb(wish, dt)) return;

            if (body.isGrounded)
            {
                coyote = 0.12f;
                airDashes = 1;
                airJumps = 0;
            }
            else
            {
                coyote -= dt;
                if (coyote <= 0f)
                {
                    vertical = Mathf.Max(vertical, -1.5f);
                    EnterAir(false);
                    return;
                }
            }

            AnimateGround(dt);
        }

        private Vector3 SlideOnSteep()
        {
            if (!Physics.SphereCast(transform.position + Vector3.up * 0.6f, 0.22f, Vector3.down, out RaycastHit hit, 0.9f, WorldMask.Solid, QueryTriggerInteraction.Ignore)) return Vector3.zero;
            if (hit.normal.y > 0.60f || hit.normal.y < 0.05f) return Vector3.zero;
            Vector3 down = Vector3.ProjectOnPlane(Vector3.down, hit.normal).normalized;
            return down * 5.5f;
        }

        private void AnimateGround(float dt)
        {
            float speed = MathUtil.Flat(body.velocity).magnitude;
            speed = Mathf.Min(speed, planar.magnitude + 0.2f);
            if (landTimer > 0f && speed < 0.6f && landClip == "Land") return;
            if (landTimer > 0f && landClip == "LandRoll") return;
            if (speed < 0.25f)
            {
                string idle = weaponShown ? Member.Moves.Idle : "Idle";
                PlayClip(idle, 0.22f, 1f, false);
                return;
            }
            if (speed < 2.7f) PlayCycle("Walk", 0.2f, Mathf.Clamp(speed / 1.05f, 0.7f, 1.9f));
            else if (speed < 6.2f) PlayCycle("Run", 0.16f, Mathf.Clamp(speed / 4.3f, 0.8f, 1.3f));
            else PlayCycle("Sprint", 0.16f, Mathf.Clamp(speed / 7.2f, 0.85f, 1.2f));
            Footsteps(speed, dt);
        }

        private void Jump(float speed)
        {
            vertical = speed;
            coyote = 0f;
            EnterAir(true);
            Game.Audio.Play("jump", transform.position, 0.45f);
            Game.Vfx.Dust(transform.position, VfxSystem.GroundColor(transform.position), 4, 1.6f, 0.5f);
        }

        private void EnterAir(bool jumped)
        {
            SetState(PlayerState.Air);
            airTime = 0f;
            highestY = transform.position.y;
            PlayClip(jumped ? "JumpStart" : "Fall", jumped ? 0.06f : 0.2f);
        }

        // ------------------------------------------------------------------ udara

        private void StepAir(float dt)
        {
            if (TryCombatActions()) return;
            InputService controls = Game.Controls;
            airTime += dt;
            highestY = Mathf.Max(highestY, transform.position.y);
            Vector3 wish = WishDirection();
            float limit = Mathf.Max(RunSpeed, planar.magnitude);
            planar = Vector3.MoveTowards(planar, wish * limit, 15f * dt);
            Face(wish, 9f, dt);

            float pull = vertical > 0f && !controls.JumpHeld ? Gravity * 1.7f : vertical < 0f ? Gravity * 1.12f : Gravity;
            vertical = Mathf.Max(vertical - pull * dt, -30f);

            if (controls.ConsumeJump())
            {
                Enemy near = Game.Enemies.Nearest(transform.position, 1.9f);
                if (near != null && airJumps < 6)
                {
                    EnemyStep(near);
                    return;
                }
                if (airTime > 0.12f && HeightAboveGround() > 1.7f && Stamina > 5f)
                {
                    StartGlide();
                    return;
                }
            }

            CollisionFlags flags = MoveBody(planar + Vector3.up * vertical, dt);
            if ((flags & CollisionFlags.Above) != 0 && vertical > 0f) vertical = 0f;
            if (TryEnterWater()) return;
            if ((flags & CollisionFlags.Sides) != 0 && airTime > 0.1f && TryStartClimb(wish, dt)) return;
            if (vertical < 1.5f && Visual.animationPlayer.CurrentName != "Fall") PlayClip("Fall", 0.22f);
            if (body.isGrounded && vertical <= 0f) Land();
        }

        private void EnemyStep(Enemy enemy)
        {
            airJumps++;
            airDashes = 1;
            airCombo = 0;
            vertical = JumpSpeed * 0.92f;
            airTime = 0f;
            PlayClip("JumpStart", 0.04f);
            Game.Audio.Play("jump", transform.position, 0.6f, 1.2f);
            Game.Vfx.Ring(transform.position, new Color(0.8f, 0.92f, 1f), 1.6f, 0.25f);
            Game.Style.RegisterFlair("Pijakan Udara", 14f);
            enemy.ShakeBody(0.05f, 0.12f);
        }

        private float HeightAboveGround()
        {
            if (Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down, out RaycastHit hit, 60f, WorldMask.Solid, QueryTriggerInteraction.Ignore))
            {
                return Mathf.Min(hit.distance - 0.2f, transform.position.y - WorldService.SeaLevel + 1f);
            }
            return 60f;
        }

        private void Land()
        {
            float fall = -vertical;
            float power = Mathf.Clamp01((fall - 6f) / 18f);
            SetState(PlayerState.Ground);
            airCombo = 0;
            vertical = -4f;
            bool roll = fall > 15f || (fall > 10f && planar.magnitude > 5.5f);
            landClip = roll ? "LandRoll" : "Land";
            landTimer = roll ? 0.52f : fall > 9f ? 0.26f : 0.12f;
            if (roll || planar.magnitude < 1f || fall > 9f) PlayClip(landClip, 0.05f);
            Game.Audio.Play(fall > 13f ? "land_heavy" : "land", transform.position, 0.35f + power * 0.5f);
            Game.Vfx.Landing(transform.position, power);
            if (power > 0.4f) Game.View.Shake(power * 0.35f);
        }

        // ------------------------------------------------------------------ elak

        private bool TryDodge()
        {
            if (dashCooldown > 0f) return false;
            bool airborne = !body.isGrounded && State != PlayerState.Ground;
            if (airborne && airDashes <= 0) return false;
            if (Stamina < 8f) return false;
            SpendStamina(16f);
            if (airborne) airDashes--;
            CancelCombat();
            Vector3 wish = WishDirection();
            dashBackward = wish.magnitude < 0.15f;
            dashDirection = dashBackward ? -transform.forward : wish.normalized;
            if (!dashBackward) FaceNow(dashDirection);
            SetState(PlayerState.Dash);
            dashCooldown = 0.10f;
            perfectDodgeUsed = false;
            PlayClip(dashBackward ? "Backstep" : "Dash", 0.05f, 1.15f);
            Game.Audio.Play("dash", transform.position, 0.65f);
            Game.View.KickFov(3f);
            Color color = Color.Lerp(ElementPalette.Of(Member.Data.Element), Color.white, 0.4f);
            Game.Vfx.Motes(Center, color, 10, 0.4f, 0.6f, 0.15f);
            if (!airborne) Game.Vfx.Dust(transform.position, VfxSystem.GroundColor(transform.position), 5, 2f, 0.55f);
            CheckPerfectDodge();
            return true;
        }

        private void StepDash(float dt)
        {
            float t = stateTime / DashTime;
            float speed = DashDistance / DashTime * (t < 0.55f ? 1.42f : Mathf.Lerp(1.42f, 0.25f, (t - 0.55f) / 0.45f));
            planar = dashDirection * speed;
            vertical = body.isGrounded ? -6f : 0f;
            CollisionFlags flags = MoveBody(planar + Vector3.up * vertical, dt);
            if (TryEnterWater()) return;
            if (stateTime > 0.20f && TryCombatActions()) return;
            if (stateTime > 0.18f && Game.Controls.ConsumeJump() && (body.isGrounded || (flags & CollisionFlags.Below) != 0))
            {
                planar = dashDirection * SprintSpeed;
                Jump(JumpSpeed);
                return;
            }
            if (stateTime < DashTime) return;
            dashCooldown = 0.14f;
            planar = dashDirection * (Game.Controls.SprintHeld && !dashBackward ? SprintSpeed : 3f);
            sprintHold = Game.Controls.SprintHeld ? 0.2f : 0f;
            if (body.isGrounded)
            {
                SetState(PlayerState.Ground);
                sprintHold = Game.Controls.SprintHeld ? 0.2f : 0f;
            }
            else
            {
                vertical = -1f;
                EnterAir(false);
            }
        }

        // ------------------------------------------------------------------ panjat

        private bool TryStartClimb(Vector3 wish, float dt)
        {
            climbLock -= dt;
            if (climbLock > 0f || wish.sqrMagnitude < 0.2f || Stamina < 6f || Game.Enemies.InCombat) return false;
            Vector3 chest = transform.position + Vector3.up * 1.15f;
            if (!Physics.Raycast(chest, wish.normalized, out RaycastHit hit, 0.75f, WorldMask.Solid, QueryTriggerInteraction.Ignore) || !Climbable(hit))
            {
                wallPush = 0f;
                return false;
            }
            Vector3 headRay = transform.position + Vector3.up * 1.7f;
            if (!Physics.Raycast(headRay, wish.normalized, 0.95f, WorldMask.Solid, QueryTriggerInteraction.Ignore))
            {
                return TryMantle(-MathUtil.FlatDirection(hit.normal, -wish.normalized));
            }
            wallPush += dt;
            bool narrow = Narrow(chest, wish.normalized);
            if (wallPush < (State == PlayerState.Ground ? (narrow ? 0.7f : 0.22f) : narrow ? 0.35f : 0f)) return false;
            wallPush = 0f;
            climbBlocked = 0f;
            wallNormal = hit.normal;
            CancelCombat();
            SetState(PlayerState.Climb);
            planar = Vector3.zero;
            vertical = 0f;
            PlayClip("Climb", 0.14f);
            Game.Audio.Play("climb", transform.position, 0.5f);
            return true;
        }

        private static bool Climbable(RaycastHit hit)
        {
            return hit.normal.y < 0.52f && hit.normal.y > -0.35f && !hit.collider.TryGetComponent(out Npc _);
        }

        /// <summary>Tiang dan batang pohon baru dipanjat bila didorong agak lama, supaya tidak terpanjat saat berlari melewatinya.</summary>
        private static bool Narrow(Vector3 chest, Vector3 forward)
        {
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            bool right = Wall(chest + side * 0.7f, forward) && Wall(chest - side * 0.45f, forward);
            return !right && !(Wall(chest - side * 0.7f, forward) && Wall(chest + side * 0.45f, forward));
        }

        private static bool Wall(Vector3 origin, Vector3 forward)
        {
            return Physics.Raycast(origin, forward, 1.6f, WorldMask.Solid, QueryTriggerInteraction.Ignore);
        }

        private void StepClimb(float dt)
        {
            InputService controls = Game.Controls;
            Vector2 input = controls.Move;
            Vector3 inward = -MathUtil.FlatDirection(wallNormal, -transform.forward);
            Vector3 chest = transform.position + Vector3.up * 1.0f - inward * 0.1f;
            if (!Physics.SphereCast(chest, 0.12f, inward, out RaycastHit hit, 1.0f, WorldMask.Solid, QueryTriggerInteraction.Ignore) || !Climbable(hit))
            {
                if (TryMantle(inward)) return;
                climbLock = 0.35f;
                vertical = 0f;
                EnterAir(false);
                return;
            }

            wallNormal = Vector3.Slerp(wallNormal, hit.normal, 1f - Mathf.Exp(-12f * dt)).normalized;
            Vector3 up = Vector3.ProjectOnPlane(Vector3.up, wallNormal).normalized;
            Vector3 right = Vector3.Cross(wallNormal, up);
            Vector3 motion = up * input.y + right * -input.x;
            float gap = hit.distance - 0.30f;
            Vector3 stick = inward * Mathf.Clamp(gap * 8f, -2f, 2.5f);
            float height = transform.position.y;
            MoveBody(Vector3.ClampMagnitude(motion, 1f) * ClimbSpeed + stick, dt);
            Face(inward, 14f, dt);

            // Terhalang tonjolan, misalnya kepala tiang atau bibir tebing: raih tepinya lalu naik memutarinya.
            bool blocked = input.y > 0.3f && transform.position.y - height < ClimbSpeed * 0.15f * dt;
            climbBlocked = blocked ? climbBlocked + dt : 0f;
            if (climbBlocked > 0.2f)
            {
                climbBlocked = 0f;
                if (TryMantle(inward, 0.42f)) return;
            }

            bool moving = input.sqrMagnitude > 0.02f;
            Visual.animationPlayer.SetSpeed(moving ? (input.y < -0.3f ? -1f : 1.05f) : 0f);
            if (moving) SpendStamina(8.5f * dt);
            if (moving) Footfall(dt);

            if (input.y > 0.3f && !Physics.Raycast(transform.position + Vector3.up * 1.62f - inward * 0.1f, inward, 1.0f, WorldMask.Solid, QueryTriggerInteraction.Ignore))
            {
                if (TryMantle(inward)) return;
            }
            if (controls.ConsumeJump() && Stamina > 18f)
            {
                SpendStamina(20f);
                MoveBody(up * 7.5f, 0.11f);
                Game.Audio.Play("jump", transform.position, 0.5f, 1.1f);
            }
            if (controls.ConsumeDodge() || Stamina <= 0.5f)
            {
                climbLock = 0.6f;
                planar = -inward * 2.2f;
                vertical = 0f;
                EnterAir(false);
                return;
            }
            if (input.y < -0.2f && body.isGrounded)
            {
                climbLock = 0.4f;
                SetState(PlayerState.Ground);
            }
        }

        private void Footfall(float dt)
        {
            stepDistance += dt;
            if (stepDistance < 0.55f) return;
            stepDistance = 0f;
            Game.Audio.Play("climb", transform.position, 0.3f);
        }

        private bool TryMantle(Vector3 inward, float around = 0f)
        {
            for (float reach = 0.55f; reach <= 0.95f; reach += 0.2f)
            {
                Vector3 above = transform.position + Vector3.up * 2.35f + inward * reach;
                if (!Physics.SphereCast(above, 0.18f, Vector3.down, out RaycastHit hit, 2.2f, WorldMask.Solid, QueryTriggerInteraction.Ignore)) continue;
                if (hit.normal.y < 0.62f) continue;
                if (hit.point.y < transform.position.y + 0.35f) continue;
                if (Physics.CheckSphere(hit.point + Vector3.up * 0.75f, 0.24f, WorldMask.Solid, QueryTriggerInteraction.Ignore)) continue;
                mantleFrom = transform.position;
                mantleTo = hit.point + Vector3.up * 0.04f;
                mantleAround = around;
                CancelCombat();
                SetState(PlayerState.Mantle);
                FaceNow(inward);
                PlayClip("JumpStart", 0.08f, 0.9f);
                Game.Audio.Play("climb", transform.position, 0.6f);
                return true;
            }
            return false;
        }

        private void StepMantle(float dt)
        {
            const float Duration = 0.42f;
            float t = Mathf.Clamp01(stateTime / Duration);
            float rise = MathUtil.EaseOut(Mathf.Clamp01(t * 1.5f));
            float forward = MathUtil.EaseInOut(Mathf.Clamp01((t - 0.35f) / 0.65f));
            Vector3 position = Vector3.Lerp(mantleFrom, mantleTo, forward);
            position.y = Mathf.Lerp(mantleFrom.y, mantleTo.y, rise);
            position -= transform.forward * (mantleAround * Mathf.Sin(Mathf.Clamp01(t * 1.5f) * Mathf.PI));
            body.enabled = false;
            transform.position = position;
            body.enabled = true;
            if (t < 1f) return;
            planar = transform.forward * 1.5f;
            vertical = -3f;
            landClip = "Land";
            landTimer = 0.12f;
            SetState(PlayerState.Ground);
        }

        // ------------------------------------------------------------------ melayang

        private void StartGlide()
        {
            CancelCombat();
            SetState(PlayerState.Glide);
            vertical = Mathf.Max(vertical, -2f);
            ShowWeapon(false);
            Visual.ShowWings(true);
            PlayClip("Glide", 0.18f);
            Game.Audio.Play("glide_open", transform.position, 0.7f);
            Game.Vfx.Motes(Center, new Color(0.8f, 0.92f, 1f), 14, 0.8f, 0.6f, 0.16f);
            GameEvents.RaisePerformed("glide");
        }

        private void StepGlide(float dt)
        {
            InputService controls = Game.Controls;
            Vector3 wish = WishDirection();
            Vector3 target = wish.sqrMagnitude > 0.02f ? wish.normalized * GlideSpeed : transform.forward * 2.4f;
            planar = Vector3.MoveTowards(planar, target, 9f * dt);
            Face(planar, 3.4f, dt);
            vertical = MathUtil.Damp(vertical, -1.7f, 5f, dt);
            SpendStamina(3.6f * dt);
            CollisionFlags flags = MoveBody(planar + Vector3.up * vertical, dt);
            if (TryEnterWater()) return;
            if (body.isGrounded)
            {
                vertical = -5f;
                Land();
                return;
            }
            if ((flags & CollisionFlags.Sides) != 0 && TryStartClimb(wish, dt)) return;
            if (controls.ConsumeAttack() || controls.ConsumeLauncher())
            {
                StartPlunge();
                return;
            }
            if (controls.ConsumeJump() || controls.ConsumeDodge() || Stamina <= 0.5f)
            {
                vertical = -2f;
                EnterAir(false);
            }
        }

        // ------------------------------------------------------------------ berenang

        private void StepSwim(float dt)
        {
            InputService controls = Game.Controls;
            Vector3 wish = WishDirection();
            bool fast = controls.SprintHeld && Stamina > 1f && wish.sqrMagnitude > 0.05f;
            planar = Vector3.MoveTowards(planar, wish * (fast ? SwimFastSpeed : SwimSpeed), 7f * dt);
            Face(wish, 6f, dt);
            float wave = Mathf.Sin(Time.time * 1.7f) * 0.05f;
            bool moving = planar.magnitude > 0.5f;
            // Saat berenang tubuh mendatar, jadi diangkat supaya punggung dan kepala tetap di atas permukaan.
            swimDepth = MathUtil.Damp(swimDepth, moving ? 0.84f : 1.26f, 3.5f, dt);
            float target = WorldService.SeaLevel - swimDepth + wave;
            float lift = Mathf.Clamp((target - transform.position.y) * 6f, -4f, 4f);
            vertical = MathUtil.Damp(vertical, lift, 8f, dt);
            MoveBody(planar + Vector3.up * vertical, dt);
            PlayClip(moving ? "Swim" : "SwimIdle", 0.25f, fast ? 1.5f : 1f, false);
            SpendStamina((fast ? 13f : moving ? 4.2f : 1.4f) * dt);

            stepDistance += planar.magnitude * dt;
            if (stepDistance > 1.7f)
            {
                stepDistance = 0f;
                Vector3 surface = new Vector3(transform.position.x, WorldService.SeaLevel + 0.05f, transform.position.z);
                Game.Vfx.GroundRing(surface, new Color(0.75f, 0.92f, 1f, 0.6f), 1.1f, 0.8f);
                Game.Audio.Play("swim", surface, 0.35f);
            }

            float ground = Game.World.Height(transform.position.x, transform.position.z);
            if (ground > WorldService.SeaLevel - WaistDepth + 0.06f || (body.isGrounded && transform.position.y > WorldService.SeaLevel - WaistDepth + 0.1f))
            {
                vertical = -3f;
                SetState(PlayerState.Ground);
                return;
            }
            if (wish.sqrMagnitude > 0.3f && TryLeaveWater(wish.normalized)) return;
            if (Stamina > 0.5f)
            {
                drownTimer = 0f;
                return;
            }
            drownTimer += dt;
            if (drownTimer > 1.4f) Drown();
        }

        private bool TryLeaveWater(Vector3 forward)
        {
            Vector3 chest = transform.position + Vector3.up * 1.2f;
            return Physics.Raycast(chest, forward, 0.7f, WorldMask.Solid, QueryTriggerInteraction.Ignore) && TryMantle(forward);
        }

        private void Drown()
        {
            Member.Damage(Member.Stats.MaxHealth * 0.1f);
            Stamina = MaxStamina * 0.6f;
            Vector3 position = SafePosition;
            Game.Ui.FadeThrough(() => Teleport(position + Vector3.up * 0.1f, transform.eulerAngles.y));
            GameEvents.ShowToast("Kehabisan tenaga di air");
            drownTimer = -3f;
        }

        private void StepScripted(float dt)
        {
            transform.rotation = MathUtil.Damp(transform.rotation, scriptedFacing, 9f, dt);
            vertical = body.isGrounded ? -4f : vertical - Gravity * dt;
            MoveBody(Vector3.up * vertical, dt);
        }

        // ------------------------------------------------------------------ lain-lain

        private void SeparateFromEnemies(float dt)
        {
            if (State == PlayerState.Dash || State == PlayerState.Climb || State == PlayerState.Mantle || State == PlayerState.Ultimate) return;
            foreach (Enemy enemy in Game.Enemies.Active)
            {
                if (!enemy.Alive) continue;
                if (Mathf.Abs(enemy.transform.position.y - transform.position.y) > enemy.BodyHeight) continue;
                Vector3 away = MathUtil.Flat(transform.position - enemy.transform.position);
                float minimum = enemy.BodyRadius + BodyRadius;
                float gap = away.magnitude;
                if (gap >= minimum) continue;
                Vector3 direction = gap > 0.02f ? away / gap : -transform.forward;
                body.Move(direction * Mathf.Min(minimum - gap, 6f * dt));
            }
        }

        private void ShowWeapon(bool value)
        {
            if (value) weaponTimer = 5f;
            if (weaponShown == value) return;
            weaponShown = value;
            Visual.SetWeaponVisible(value);
            Color color = ElementPalette.Of(Member.Data.Element);
            Transform blade = Visual.WeaponTransform;
            if (blade == null) return;
            Vector3 middle = blade.TransformPoint(Vector3.Lerp(Visual.BladeBase, Visual.BladeTip, 0.5f));
            Game.Vfx.Motes(middle, color, 12, 0.45f, 0.5f, 0.13f);
        }

        private void UpdateWeaponVisibility(float dt)
        {
            if (!weaponShown) return;
            if (Exploring)
            {
                ShowWeapon(false);
                return;
            }
            if (Game.Enemies.InCombat || State != PlayerState.Ground)
            {
                weaponTimer = Mathf.Max(weaponTimer, 3.5f);
                return;
            }
            weaponTimer -= dt;
            if (weaponTimer <= 0f) ShowWeapon(false);
        }
    }
}

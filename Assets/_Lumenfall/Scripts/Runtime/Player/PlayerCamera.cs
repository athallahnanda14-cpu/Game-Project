using UnityEngine;

namespace Lumenfall
{
    /// <summary>Satu potongan kamera sinematik relatif terhadap subjek.</summary>
    public struct CameraShot
    {
        public Transform Subject;
        public Vector3 From;
        public Vector3 To;
        public Vector3 LookFrom;
        public Vector3 LookTo;
        public float FovFrom;
        public float FovTo;
        public float Duration;
    }

    /// <summary>
    /// Kamera orang ketiga dengan kunci target, guncangan, dan potongan sinematik.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(Camera))]
    public sealed class PlayerCamera : MonoBehaviour
    {
        private const float MinPitch = -38f;
        private const float MaxPitch = 74f;
        private const float BaseFov = 50f;

        private Camera view;
        private PlayerController player;
        private float yaw;
        private float pitch = 12f;
        private float distance = 4.7f;
        private float targetDistance = 4.7f;
        private float occludedDistance = 4.7f;
        private Vector3 pivot;
        private float trauma;
        private float shakeSeed;
        private Vector3 kick;
        private Vector3 kickVelocity;
        private float fovKick;
        private float idleLook;
        private CameraShot shot;
        private float shotTime = -1f;
        private float blendBack;
        private Vector3 shotPosition;
        private Quaternion shotRotation = Quaternion.identity;
        private float shotFov = BaseFov;
        private Transform orbitSubject;
        private float orbitAngle;
        private float orbitDistance = 3f;
        private float orbitHeight = 1.2f;

        public float ShakeScale { get; set; } = 1f;
        public Camera Camera => view != null ? view : view = GetComponent<Camera>();
        public float Yaw => yaw;
        public bool Cinematic => shotTime >= 0f || orbitSubject != null;
        public Vector3 PlanarForward => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        public Vector3 PlanarRight => Quaternion.Euler(0f, yaw, 0f) * Vector3.right;

        private void Awake()
        {
            view = GetComponent<Camera>();
            view.nearClipPlane = 0.08f;
            view.farClipPlane = 4200f;
            view.fieldOfView = BaseFov;
            shakeSeed = Random.value * 100f;
        }

        public void Follow(PlayerController target)
        {
            player = target;
        }

        public void SnapBehind(float newYaw)
        {
            yaw = newYaw;
            pitch = 12f;
            pivot = Focus();
        }

        private Vector3 Focus()
        {
            return player != null ? player.transform.position + Vector3.up * player.CameraHeight : Vector3.zero;
        }

        public void Shake(float amount)
        {
            trauma = Mathf.Clamp(trauma + amount * ShakeScale, 0f, 1.5f);
        }

        /// <summary>Dorongan kamera searah benturan supaya pukulan terasa berbobot.</summary>
        public void Kick(Vector3 worldDirection, float strength)
        {
            kickVelocity += transform.InverseTransformDirection(worldDirection) * (strength * ShakeScale);
        }

        public void KickFov(float amount)
        {
            fovKick = Mathf.Clamp(fovKick + amount, -14f, 18f);
        }

        public void Play(CameraShot next)
        {
            shot = next;
            shotTime = 0f;
            blendBack = 0f;
        }

        public void StopShot()
        {
            if (shotTime < 0f) return;
            shotTime = -1f;
            blendBack = 1f;
        }

        /// <summary>Kamera memutari objek, dipakai layar judul dan layar karakter.</summary>
        public void Orbit(Transform subject, float angle, float radius, float height)
        {
            orbitSubject = subject;
            orbitAngle = angle;
            orbitDistance = radius;
            orbitHeight = height;
        }

        public void RotateOrbit(float degrees)
        {
            orbitAngle += degrees;
        }

        public void StopOrbit()
        {
            if (orbitSubject == null) return;
            orbitSubject = null;
            blendBack = 1f;
        }

        /// <summary>Musuh yang menempel atau menghalangi pandangan ke pemain dipudarkan, bukan memenuhi layar.</summary>
        private void FadeObstructions(Game game)
        {
            if (game.Enemies == null) return;
            Vector3 eye = transform.position;
            Vector3 toPlayer = player.Center - eye;
            float reach = toPlayer.magnitude;
            Vector3 line = toPlayer / Mathf.Max(reach, 0.01f);
            foreach (Enemy enemy in game.Enemies.Active)
            {
                if (enemy == null || enemy.Visual == null) continue;
                Vector3 feet = enemy.transform.position;
                Vector3 nearest = new Vector3(feet.x, Mathf.Clamp(eye.y, feet.y, feet.y + enemy.BodyHeight), feet.z);
                float distance = Vector3.Distance(eye, nearest) - enemy.BodyRadius;
                Vector3 offset = enemy.Center - eye;
                float along = Vector3.Dot(offset, line);
                if (!Cinematic && along > 0f && along < reach - enemy.BodyRadius - 0.5f)
                {
                    float side = Vector3.Distance(offset, line * along) - enemy.BodyRadius;
                    distance = Mathf.Min(distance, Mathf.Lerp(0.88f, 1.4f, side / 0.5f));
                }
                enemy.Visual.SetCameraDistance(distance);
            }
        }

        private void LateUpdate()
        {
            if (player == null) return;
            Place();
            FadeObstructions(Game.Instance);
        }

        private void Place()
        {
            float dt = Time.unscaledDeltaTime;
            float gameDt = Time.deltaTime;
            Game game = Game.Instance;
            UpdateOrbitInput(game, dt);
            UpdateRig(game, gameDt > 0f ? Mathf.Min(dt, 0.05f) : 0f, out Vector3 position, out Quaternion rotation, out float fov);

            if (orbitSubject != null)
            {
                Vector3 center = orbitSubject.position + Vector3.up * orbitHeight;
                Vector3 offset = Quaternion.Euler(4f, orbitAngle, 0f) * Vector3.forward * orbitDistance;
                shotPosition = Vector3.Lerp(shotPosition == Vector3.zero ? center + offset : shotPosition, center + offset, 1f - Mathf.Exp(-9f * dt));
                shotRotation = Quaternion.LookRotation(center - shotPosition);
                shotFov = 34f;
                Apply(shotPosition, shotRotation, shotFov);
                return;
            }

            if (shotTime >= 0f)
            {
                shotTime += dt;
                float t = MathUtil.EaseInOut(shotTime / Mathf.Max(shot.Duration, 0.01f));
                if (shot.Subject != null)
                {
                    Vector3 local = Vector3.Lerp(shot.From, shot.To, t);
                    Vector3 look = Vector3.Lerp(shot.LookFrom, shot.LookTo, t);
                    Vector3 origin = shot.Subject.position;
                    Quaternion facing = Quaternion.Euler(0f, shot.Subject.eulerAngles.y, 0f);
                    shotPosition = Unblock(origin + facing * look, origin + facing * local);
                    shotRotation = Quaternion.LookRotation(origin + facing * look - shotPosition);
                    shotFov = Mathf.Lerp(shot.FovFrom, shot.FovTo, t);
                }
                ApplyShake(ref shotPosition, ref shotRotation, dt, out _);
                Apply(shotPosition, shotRotation, shotFov);
                if (shotTime >= shot.Duration) StopShot();
                return;
            }

            if (blendBack > 0f)
            {
                blendBack = Mathf.MoveTowards(blendBack, 0f, dt / 0.42f);
                float t = MathUtil.EaseInOut(blendBack);
                position = Vector3.Lerp(position, shotPosition, t);
                rotation = Quaternion.Slerp(rotation, shotRotation, t);
                fov = Mathf.Lerp(fov, shotFov, t);
            }
            Apply(position, rotation, fov);
            if (player.Visual != null) player.Visual.SetCameraDistance(Vector3.Distance(position, pivot));
        }

        private void UpdateOrbitInput(Game game, float dt)
        {
            InputService controls = game.Controls;
            Vector2 look = controls.Look;
            if (game.Mode == GameMode.Playing)
            {
                yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, MinPitch, MaxPitch);
                targetDistance = Mathf.Clamp(targetDistance - controls.Zoom * 0.55f, 2.2f, 7.8f);
            }
            idleLook = look.sqrMagnitude > 0.0004f ? 0f : idleLook + dt;

            Enemy target = player.LockTarget;
            if (target != null)
            {
                Vector3 toTarget = target.Center - player.transform.position;
                float wantedYaw = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
                float flat = MathUtil.Flat(toTarget).magnitude;
                float wantedPitch = Mathf.Clamp(16f - (toTarget.y - 1f) * 7f + 10f / Mathf.Max(flat, 1.4f), -18f, 34f);
                float pull = idleLook > 0.35f ? 5.2f : 1.2f;
                yaw = Mathf.LerpAngle(yaw, wantedYaw, 1f - Mathf.Exp(-pull * dt));
                pitch = Mathf.Lerp(pitch, wantedPitch, 1f - Mathf.Exp(-pull * 0.8f * dt));
            }
            else if (controls.UsingGamepad && idleLook > 0.9f && controls.Move.sqrMagnitude > 0.2f && Mathf.Abs(controls.Move.x) > 0.25f)
            {
                yaw += controls.Move.x * 46f * dt;
            }
        }

        private void UpdateRig(Game game, float dt, out Vector3 position, out Quaternion rotation, out float fov)
        {
            Vector3 focus = Focus();
            Enemy target = player.LockTarget;
            if (target != null)
            {
                Vector3 between = target.Center - focus;
                focus += Vector3.ClampMagnitude(between * 0.22f, 1.6f);
            }
            if ((pivot - focus).sqrMagnitude > 400f || pivot == Vector3.zero) pivot = focus;
            Vector3 horizontal = MathUtil.Damp(new Vector3(pivot.x, 0f, pivot.z), new Vector3(focus.x, 0f, focus.z), 17f, dt);
            float vertical = MathUtil.Damp(pivot.y, focus.y, player.Grounded ? 9f : 13f, dt);
            pivot = new Vector3(horizontal.x, vertical, horizontal.z);

            float combat = game.Enemies != null && game.Enemies.InCombat ? 0.75f : 0f;
            distance = MathUtil.Damp(distance, targetDistance + combat + player.CameraExtraDistance, 5f, dt);
            rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 shoulder = rotation * new Vector3(0.32f, 0.06f, 0f);
            float room = shoulder.magnitude;
            if (Physics.SphereCast(pivot, 0.2f, shoulder / room, out RaycastHit side, room, WorldMask.Solid, QueryTriggerInteraction.Ignore))
            {
                // Saat menempel di dinding, titik bahu ditarik masuk supaya kamera tidak muncul di dalam rumah.
                shoulder *= Mathf.Max(0f, side.distance - 0.02f) / room;
            }
            Vector3 origin = pivot + shoulder;
            Vector3 back = rotation * Vector3.back;
            float allowed = distance;
            if (Physics.SphereCast(origin, 0.24f, back, out RaycastHit hit, distance, WorldMask.Solid, QueryTriggerInteraction.Ignore))
            {
                allowed = Mathf.Max(0.35f, hit.distance - 0.05f);
            }
            occludedDistance = allowed < occludedDistance ? MathUtil.Damp(occludedDistance, allowed, 30f, dt) : MathUtil.Damp(occludedDistance, allowed, 5f, dt);
            position = origin + back * occludedDistance;
            float floor = game.World.Height(position.x, position.z) + 0.25f;
            if (position.y < floor) position.y = floor;
            position.y = Mathf.Max(position.y, WorldService.SeaLevel + 0.35f);

            ApplyShake(ref position, ref rotation, dt, out float shakeFov);
            fovKick = MathUtil.Damp(fovKick, 0f, 6f, dt);
            fov = BaseFov + player.CameraFovOffset + fovKick + shakeFov;
        }

        private void ApplyShake(ref Vector3 position, ref Quaternion rotation, float dt, out float fovOffset)
        {
            trauma = Mathf.MoveTowards(trauma, 0f, dt * 2.3f);
            float power = trauma * trauma;
            float time = Time.unscaledTime * 27f;
            float x = Mathf.PerlinNoise(shakeSeed, time) * 2f - 1f;
            float y = Mathf.PerlinNoise(shakeSeed + 9.1f, time) * 2f - 1f;
            float z = Mathf.PerlinNoise(shakeSeed + 21.7f, time) * 2f - 1f;

            kickVelocity += (-kick * 230f - kickVelocity * 19f) * dt;
            kick += kickVelocity * dt;
            kick = Vector3.ClampMagnitude(kick, 0.6f);

            position += rotation * (new Vector3(x, y, 0f) * (power * 0.16f) + kick * 0.35f);
            rotation *= Quaternion.Euler(y * power * 1.9f - kick.y * 5f, x * power * 1.9f + kick.x * 5f, z * power * 2.6f);
            fovOffset = -power * 1.4f;
        }

        private static Vector3 Unblock(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            float length = delta.magnitude;
            if (length < 0.01f) return to;
            if (Physics.SphereCast(from, 0.18f, delta / length, out RaycastHit hit, length, WorldMask.Solid, QueryTriggerInteraction.Ignore))
            {
                return from + delta / length * Mathf.Max(0.4f, hit.distance);
            }
            return to;
        }

        private void Apply(Vector3 position, Quaternion rotation, float fov)
        {
            transform.SetPositionAndRotation(position, rotation);
            view.fieldOfView = Mathf.Clamp(fov, 20f, 85f);
        }
    }
}

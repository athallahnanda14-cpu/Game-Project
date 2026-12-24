using UnityEngine;

namespace Lumenfall
{
    /// <summary>
    /// Peluru sihir pemain dan musuh. Peluru musuh yang diparry berbalik arah ke penembaknya.
    /// </summary>
    public sealed class Projectile : MonoBehaviour
    {
        private PlayerController player;
        private PartyMember member;
        private Strike strike;
        private HitInfo enemyHit;
        private Enemy target;
        private Vector3 velocity;
        private float speed;
        private float turn = 7f;
        private float life = 3f;
        private float radius = 0.35f;
        private float size = 1f;
        private float trailTimer;
        private bool hostile;
        private Color color;
        private Material material;

        private static Game Game => Game.Instance;

        public static void FirePlayer(PlayerController owner, PartyMember member, Strike strike, Vector3 origin, Vector3 direction, float speed, Enemy target, float size)
        {
            Projectile shot = Create(origin, ElementPalette.Of(member.Data.Element), size);
            shot.player = owner;
            shot.member = member;
            shot.strike = strike;
            shot.target = target;
            shot.speed = speed;
            shot.velocity = direction * speed;
            shot.radius = 0.4f * size;
            shot.turn = 9f;
        }

        public static void FireEnemy(Enemy owner, HitInfo hit, Vector3 origin, Vector3 direction, float speed, float size, float homing)
        {
            Projectile shot = Create(origin, ElementPalette.Of(hit.Element), size);
            shot.hostile = true;
            shot.enemyHit = hit;
            shot.enemyHit.Attacker = owner;
            shot.speed = speed;
            shot.velocity = direction * speed;
            shot.radius = 0.32f * size;
            shot.turn = homing;
            shot.life = 4.5f;
        }

        private static Projectile Create(Vector3 origin, Color color, float size)
        {
            GameObject item = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(item.GetComponent<Collider>());
            item.name = "Proyektil";
            item.transform.position = origin;
            item.transform.localScale = Vector3.one * (1.15f * size);
            Projectile shot = item.AddComponent<Projectile>();
            shot.material = VfxSystem.CreateMaterial(VfxShape.Circle, true);
            shot.material.SetColor("_Tint", color);
            shot.material.SetFloat("_Intensity", 3.2f);
            MeshRenderer view = item.GetComponent<MeshRenderer>();
            view.sharedMaterial = shot.material;
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            view.receiveShadows = false;
            shot.color = color;
            shot.size = size;
            return shot;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (hostile && Game.Enemies.GlobalSlow < 1f) dt *= Game.Enemies.GlobalSlow;
            life -= dt;
            if (life <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            Steer(dt);
            Vector3 previous = transform.position;
            Vector3 next = previous + velocity * dt;
            float distance = velocity.magnitude * dt;
            if (Physics.SphereCast(previous, 0.1f, velocity.normalized, out RaycastHit wall, distance, WorldMask.Solid, QueryTriggerInteraction.Ignore))
            {
                transform.position = wall.point;
                Burst();
                return;
            }
            transform.position = next;
            if (Game.View != null) transform.rotation = Game.View.transform.rotation;

            trailTimer -= dt;
            if (trailTimer <= 0f)
            {
                trailTimer = 0.016f;
                Game.Vfx.Motes(next, color, 1, 0.1f * size, 0.1f, 0.42f * size);
            }
            if (hostile) CheckPlayer();
            else CheckEnemies();
        }

        private void Steer(float dt)
        {
            Vector3 goal;
            if (hostile)
            {
                if (turn <= 0f || Game.Player == null) return;
                goal = Game.Player.Center;
                if (Vector3.Dot(goal - transform.position, velocity) < 0f) return;
            }
            else
            {
                if (target == null || !target.Alive) return;
                goal = target.Center;
            }
            Vector3 desired = (goal - transform.position).normalized * speed;
            velocity = Vector3.RotateTowards(velocity, desired, turn * dt, 0f);
        }

        private void CheckPlayer()
        {
            PlayerController subject = Game.Player;
            if (subject == null || (subject.Center - transform.position).sqrMagnitude > (radius + 0.55f) * (radius + 0.55f)) return;
            enemyHit.Direction = velocity.normalized;
            enemyHit.Point = transform.position;
            HitResult result = subject.ReceiveHit(enemyHit);
            if (result.Outcome == HitOutcome.Dodged) return;
            if (result.Outcome == HitOutcome.Parried)
            {
                Reflect(subject);
                return;
            }
            if (result.Outcome != HitOutcome.Missed) Burst();
        }

        private void Reflect(PlayerController subject)
        {
            hostile = false;
            player = subject;
            member = subject.Member;
            target = enemyHit.Attacker as Enemy;
            strike = new Strike { Move = "Pantulan", Multiplier = 1.9f, Poise = 60f, Break = 24f, Push = 4f, HitStop = 0.08f, Shake = 0.4f, Weight = HitWeight.Heavy, Sound = "cast_hit" };
            color = ElementPalette.Of(member.Data.Element);
            material.SetColor("_Tint", color);
            speed *= 1.8f;
            turn = 12f;
            life = 3f;
            Vector3 back = target != null ? target.Center - transform.position : -velocity;
            velocity = back.normalized * speed;
        }

        private void CheckEnemies()
        {
            foreach (Enemy enemy in Game.Enemies.Active)
            {
                if (!enemy.Alive) continue;
                Vector3 closest = enemy.transform.position + Vector3.up * Mathf.Clamp(transform.position.y - enemy.transform.position.y, 0f, enemy.BodyHeight);
                float reach = radius + enemy.BodyRadius;
                if ((closest - transform.position).sqrMagnitude > reach * reach) continue;
                float blast = strike.Weight >= HitWeight.Heavy ? 2.4f : 0.9f;
                CombatResolver.Area(player, member, transform.position, blast, strike, 2.6f);
                Burst();
                return;
            }
        }

        private void Burst()
        {
            Game.Vfx.Glow(transform.position, color, 2f * size, 0.24f);
            Game.Vfx.Ring(transform.position, color, 1.8f * size, 0.26f);
            Game.Vfx.Sparks(transform.position, Vector3.up, color, Mathf.RoundToInt(12 * size), 5.5f, 1.4f);
            Game.Vfx.Light(transform.position, color, 6f, 1f, 0.2f);
            Game.Audio.Play("cast_hit", transform.position, 0.5f);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}

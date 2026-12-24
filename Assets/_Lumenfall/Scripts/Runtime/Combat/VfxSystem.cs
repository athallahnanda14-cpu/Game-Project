using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Lumenfall
{
    /// <summary>Urutan nilai harus sama dengan properti _Shape pada Vfx.shader.</summary>
    public enum VfxShape
    {
        Circle = 0,
        Ring = 1,
        Spark = 2,
        Star = 3,
        Slash = 4,
        Marker = 5,
        Beam = 6,
        Smoke = 7,
        Lane = 8,
        Petal = 9,
        Shock = 10,
        Rune = 11
    }

    /// <summary>
    /// Pusat semua efek visual tempur. Partikel dipancarkan dari beberapa sistem tetap,
    /// jadi tidak ada objek yang dibuat dan dihapus di tengah pertarungan.
    /// </summary>
    public sealed class VfxSystem : MonoBehaviour
    {
        private const int LightCount = 6;
        private const int ToonLightCount = 4;

        private static readonly int PointPosition = Shader.PropertyToID("_LF_PointPosition");
        private static readonly int PointColor = Shader.PropertyToID("_LF_PointColor");

        private struct Flare
        {
            public Vector3 position;
            public Color color;
            public float range;
            public float power;
            public float life;
            public float age;
        }

        private ParticleSystem sparks;
        private ParticleSystem streaks;
        private ParticleSystem glowOut;
        private ParticleSystem glowIn;
        private ParticleSystem stars;
        private ParticleSystem rings;
        private ParticleSystem groundRings;
        private ParticleSystem groundShocks;
        private ParticleSystem runes;
        private ParticleSystem smoke;
        private ParticleSystem petals;
        private ParticleSystem pillars;
        private readonly List<GroundMarker> markers = new List<GroundMarker>();
        private readonly List<Flare> flares = new List<Flare>();
        private readonly List<Light> lights = new List<Light>();
        private readonly Vector4[] pointPositions = new Vector4[ToonLightCount];
        private readonly Vector4[] pointColors = new Vector4[ToonLightCount];
        private readonly List<WorldLamp> lamps = new List<WorldLamp>();

        /// <summary>EV kamera saat ini; cahaya efek diskalakan supaya terlihat di siang maupun malam.</summary>
        public float Exposure { get; set; } = 13f;

        public static Material CreateMaterial(VfxShape shape, bool additive)
        {
            Material material = new Material(GameCatalog.Instance.vfxMaterial) { name = "VFX " + shape };
            material.SetFloat("_Shape", (float)shape);
            material.SetFloat("_BlendMode", additive ? 1f : 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.One);
            material.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.renderQueue = (int)RenderQueue.Transparent;
            return material;
        }

        public void Initialize()
        {
            Mesh ground = GroundQuad();
            Mesh cross = CrossQuads();
            sparks = Create("Percikan", VfxShape.Spark, true, 700, ParticleSystemRenderMode.Stretch, null, Curve(1f, 0f), 2.4f);
            ParticleSystem.MainModule sparkMain = sparks.main;
            sparkMain.gravityModifier = 1.1f;
            ParticleSystem.LimitVelocityOverLifetimeModule drag = sparks.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.dampen = 0.12f;
            drag.limit = 3f;
            streaks = Create("Garis Tebas", VfxShape.Spark, true, 120, ParticleSystemRenderMode.Stretch, null, Curve(1f, 0.15f), 9f);
            glowOut = Create("Pendar Membesar", VfxShape.Circle, true, 220, ParticleSystemRenderMode.Billboard, null, Curve(0.35f, 1f), 1.6f);
            glowIn = Create("Pendar Mengecil", VfxShape.Circle, true, 900, ParticleSystemRenderMode.Billboard, null, Curve(1f, 0f), 2.2f);
            stars = Create("Kilat Bintang", VfxShape.Star, true, 160, ParticleSystemRenderMode.Billboard, null, Pulse(), 2.6f);
            rings = Create("Cincin", VfxShape.Ring, true, 80, ParticleSystemRenderMode.Billboard, null, Grow(), 1.7f);
            groundRings = Create("Cincin Tanah", VfxShape.Ring, true, 80, ParticleSystemRenderMode.Mesh, ground, Grow(), 1.6f);
            groundShocks = Create("Gelombang Tanah", VfxShape.Shock, true, 80, ParticleSystemRenderMode.Mesh, ground, Grow(), 1.9f);
            runes = Create("Rune", VfxShape.Rune, true, 40, ParticleSystemRenderMode.Mesh, ground, Curve(0.75f, 1f), 1.5f);
            smoke = Create("Debu", VfxShape.Smoke, false, 320, ParticleSystemRenderMode.Billboard, null, Curve(0.45f, 1f), 1f);
            petals = Create("Kelopak", VfxShape.Petal, false, 420, ParticleSystemRenderMode.Billboard, null, Curve(1f, 0.6f), 1.05f);
            ParticleSystem.NoiseModule sway = petals.noise;
            sway.enabled = true;
            sway.strength = 0.9f;
            sway.frequency = 0.5f;
            pillars = Create("Pilar", VfxShape.Beam, true, 60, ParticleSystemRenderMode.Mesh, cross, Curve(1f, 1f), 1.9f);
            ParticleSystem.SizeOverLifetimeModule pillarSize = pillars.sizeOverLifetime;
            pillarSize.separateAxes = true;
            pillarSize.x = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.25f), new Keyframe(0.16f, 1f), new Keyframe(1f, 0f)));
            pillarSize.y = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
            pillarSize.z = pillarSize.x;

            for (int i = 0; i < LightCount; i++)
            {
                GameObject child = new GameObject("Cahaya Efek " + i);
                child.transform.SetParent(transform, false);
                child.AddHDLight(LightType.Point);
                Light item = child.GetComponent<Light>();
                item.useColorTemperature = false;
                item.shadows = LightShadows.None;
                item.enabled = false;
                lights.Add(item);
            }
        }

        private ParticleSystem Create(string label, VfxShape shape, bool additive, int capacity, ParticleSystemRenderMode mode, Mesh mesh, AnimationCurve size, float intensity)
        {
            GameObject child = new GameObject(label);
            child.transform.SetParent(transform, false);
            ParticleSystem system = child.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = capacity;
            main.startSpeed = 0f;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shapeModule = system.shape;
            shapeModule.enabled = false;

            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.45f), new GradientAlphaKey(0f, 1f) });
            color.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystem.SizeOverLifetimeModule sizeModule = system.sizeOverLifetime;
            sizeModule.enabled = true;
            sizeModule.size = new ParticleSystem.MinMaxCurve(1f, size);

            ParticleSystemRenderer view = child.GetComponent<ParticleSystemRenderer>();
            Material material = CreateMaterial(shape, additive);
            material.SetFloat("_Intensity", intensity);
            if (mode == ParticleSystemRenderMode.Mesh || shape == VfxShape.Star) material.SetFloat("_SoftDistance", 0f);
            view.sharedMaterial = material;
            view.renderMode = mode;
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.receiveShadows = false;
            view.maxParticleSize = 5f;
            if (mode == ParticleSystemRenderMode.Stretch)
            {
                view.velocityScale = 0.055f;
                view.lengthScale = 1.6f;
            }
            if (mode == ParticleSystemRenderMode.Mesh)
            {
                view.mesh = mesh;
                view.alignment = ParticleSystemRenderSpace.World;
            }
            system.Play();
            return system;
        }

        private static AnimationCurve Curve(float from, float to)
        {
            return new AnimationCurve(new Keyframe(0f, from, 0f, (to - from) * 1.6f), new Keyframe(1f, to, 0f, 0f));
        }

        private static AnimationCurve Grow()
        {
            return new AnimationCurve(new Keyframe(0f, 0.08f, 0f, 3.6f), new Keyframe(0.45f, 0.82f, 0.9f, 0.9f), new Keyframe(1f, 1f, 0.1f, 0f));
        }

        private static AnimationCurve Pulse()
        {
            return new AnimationCurve(new Keyframe(0f, 0.2f), new Keyframe(0.18f, 1f), new Keyframe(1f, 0f));
        }

        private static Mesh GroundQuad()
        {
            Mesh mesh = new Mesh { name = "Bidang Tanah" };
            mesh.vertices = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f) };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CrossQuads()
        {
            const int Planes = 3;
            Vector3[] vertices = new Vector3[Planes * 4];
            Vector2[] uv = new Vector2[Planes * 4];
            int[] triangles = new int[Planes * 6];
            for (int i = 0; i < Planes; i++)
            {
                float angle = i * Mathf.PI / Planes;
                Vector3 side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.5f;
                int v = i * 4;
                vertices[v] = -side;
                vertices[v + 1] = -side + Vector3.up;
                vertices[v + 2] = side + Vector3.up;
                vertices[v + 3] = side;
                uv[v] = new Vector2(0f, 0f);
                uv[v + 1] = new Vector2(1f, 0f);
                uv[v + 2] = new Vector2(1f, 1f);
                uv[v + 3] = new Vector2(0f, 1f);
                int t = i * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }
            Mesh mesh = new Mesh { name = "Pilar Cahaya" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void Emit(ParticleSystem system, Vector3 position, Vector3 velocity, Color color, float size, float life, float rotation = 0f)
        {
            ParticleSystem.EmitParams data = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startColor = color,
                startSize = size,
                startLifetime = life,
                rotation = rotation
            };
            system.Emit(data, 1);
        }

        private static void EmitFlat(ParticleSystem system, Vector3 position, Color color, float size, float life)
        {
            ParticleSystem.EmitParams data = new ParticleSystem.EmitParams
            {
                position = position,
                startColor = color,
                startSize = size,
                startLifetime = life,
                rotation3D = new Vector3(0f, Random.Range(0f, 360f), 0f)
            };
            system.Emit(data, 1);
        }

        // ------------------------------------------------------------------ efek dasar

        public void Sparks(Vector3 position, Vector3 direction, Color color, int count, float speed, float spread = 0.7f, float size = 0.11f)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 velocity = (direction.normalized + Random.insideUnitSphere * spread).normalized * (speed * Random.Range(0.35f, 1f));
                Emit(sparks, position, velocity, Color.Lerp(color, Color.white, Random.value * 0.5f), size * Random.Range(0.6f, 1.3f), Random.Range(0.18f, 0.46f));
            }
        }

        public void Glow(Vector3 position, Color color, float size, float life)
        {
            Emit(glowOut, position, Vector3.zero, color, size, life);
        }

        public void Star(Vector3 position, Color color, float size, float life = 0.22f)
        {
            Emit(stars, position, Vector3.zero, color, size, life, Random.Range(-18f, 18f));
        }

        public void Ring(Vector3 position, Color color, float size, float life = 0.32f)
        {
            Emit(rings, position, Vector3.zero, color, size, life);
        }

        public void GroundRing(Vector3 position, Color color, float radius, float life = 0.45f)
        {
            EmitFlat(groundRings, position + Vector3.up * 0.07f, color, radius * 2f, life);
        }

        public void Shockwave(Vector3 position, Color color, float radius, float life = 0.5f)
        {
            EmitFlat(groundShocks, position + Vector3.up * 0.08f, color, radius * 2.3f, life);
        }

        public void Rune(Vector3 position, Color color, float radius, float life)
        {
            EmitFlat(runes, position + Vector3.up * 0.06f, color, radius * 2f, life);
        }

        public void Dust(Vector3 position, Color color, int count, float speed, float size = 0.8f)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 circle = Random.insideUnitCircle.normalized;
                Vector3 velocity = new Vector3(circle.x, Random.Range(0.15f, 0.5f), circle.y) * (speed * Random.Range(0.4f, 1f));
                color.a = Random.Range(0.25f, 0.5f);
                Emit(smoke, position + velocity * 0.05f, velocity, color, size * Random.Range(0.6f, 1.3f), Random.Range(0.45f, 0.95f), Random.Range(0f, 360f));
            }
        }

        public void Petals(Vector3 position, Color color, int count, float speed, float size = 0.12f)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 velocity = Random.onUnitSphere * (speed * Random.Range(0.3f, 1f)) + Vector3.up * (speed * 0.35f);
                Emit(petals, position, velocity, color, size * Random.Range(0.7f, 1.4f), Random.Range(0.8f, 1.9f), Random.Range(0f, 360f));
            }
        }

        public void Motes(Vector3 position, Color color, int count, float radius, float rise, float size = 0.14f)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = Random.insideUnitSphere * radius;
                Emit(glowIn, position + offset, Vector3.up * (rise * Random.Range(0.4f, 1f)) - offset * 0.3f, color, size * Random.Range(0.5f, 1.4f), Random.Range(0.4f, 1.1f));
            }
        }

        public void Pillar(Vector3 position, Color color, float height, float width, float life = 0.45f)
        {
            ParticleSystem.EmitParams data = new ParticleSystem.EmitParams
            {
                position = position,
                startColor = color,
                startSize3D = new Vector3(width, height, width),
                startLifetime = life,
                rotation3D = new Vector3(0f, Random.Range(0f, 180f), 0f)
            };
            pillars.Emit(data, 1);
        }

        public void SlashLine(Vector3 position, Vector3 direction, Color color, float length)
        {
            Vector3 velocity = direction.normalized * (length * 14f);
            Emit(streaks, position - velocity * 0.035f, velocity, color, 0.16f + length * 0.03f, 0.15f);
        }

        public void Light(Vector3 position, Color color, float range, float power, float life)
        {
            flares.Add(new Flare { position = position, color = color, range = range, power = power, life = life, age = 0f });
            if (flares.Count > 24) flares.RemoveAt(0);
        }

        // ------------------------------------------------------------------ efek gabungan

        public void Impact(Vector3 position, Vector3 direction, Element element, HitWeight weight, bool critical)
        {
            Color color = ElementPalette.Of(element);
            float scale = weight == HitWeight.Light ? 1f : weight == HitWeight.Medium ? 1.3f : weight == HitWeight.Heavy ? 1.75f : 2.6f;
            if (critical) scale *= 1.2f;
            Vector3 side = Vector3.Cross(Vector3.up, direction);
            Vector3 cut = (side * Random.Range(-1f, 1f) + Vector3.up * Random.Range(-0.8f, 0.8f) + direction * 0.4f).normalized;
            SlashLine(position, cut, Color.Lerp(color, Color.white, 0.45f), 1.15f * scale);
            Star(position, Color.Lerp(color, Color.white, 0.55f), 1.35f * scale, 0.17f + 0.04f * scale);
            Glow(position, color, 1.5f * scale, 0.20f);
            Sparks(position, direction + Vector3.up * 0.35f, color, Mathf.RoundToInt(9 * scale), 7.5f * Mathf.Sqrt(scale), 0.8f);
            if (weight >= HitWeight.Heavy)
            {
                Ring(position, Color.Lerp(color, Color.white, 0.3f), 2.6f * scale * 0.7f, 0.28f);
                SlashLine(position, Vector3.Cross(cut, direction).normalized, color, 1.1f * scale);
            }
            Light(position, color, 6f * Mathf.Sqrt(scale), 1.2f * scale, 0.16f);
        }

        public void Parry(Vector3 position, Vector3 facing, bool perfect)
        {
            Color gold = new Color(1f, 0.88f, 0.55f);
            Color color = perfect ? gold : new Color(0.65f, 0.80f, 1f);
            float scale = perfect ? 1f : 0.55f;
            Star(position, Color.white, 4.4f * scale, 0.30f);
            Ring(position, color, 4.2f * scale, 0.34f);
            Glow(position, color, 3.2f * scale, 0.24f);
            Sparks(position, facing + Vector3.up * 0.2f, color, perfect ? 46 : 14, 13f * scale, 1.15f, 0.13f);
            Light(position, color, 11f * scale, 3.2f * scale, 0.26f);
            if (!perfect) return;
            SlashLine(position, Vector3.Cross(facing, Vector3.up) + Vector3.up * 0.35f, Color.white, 3.6f);
            SlashLine(position, Vector3.Cross(facing, Vector3.up) - Vector3.up * 0.55f, gold, 3.0f);
        }

        /// <summary>Kilau di mata atau senjata musuh sebagai isyarat serangan akan datang.</summary>
        public void Telegraph(Vector3 position, bool unparryable)
        {
            Color color = unparryable ? new Color(1f, 0.16f, 0.14f) : new Color(1f, 0.93f, 0.62f);
            Star(position, color, unparryable ? 2.6f : 2.1f, 0.38f);
            Ring(position, color, 1.3f, 0.26f);
            Light(position, color, 5f, 1.1f, 0.22f);
        }

        public void ElementBurst(Element element, Vector3 position, float scale)
        {
            Color color = ElementPalette.Of(element);
            Glow(position, color, 3.4f * scale, 0.30f);
            Ring(position, color, 4f * scale, 0.36f);
            Star(position, Color.Lerp(color, Color.white, 0.6f), 3.2f * scale, 0.30f);
            Light(position, color, 12f * scale, 3f * scale, 0.35f);
            switch (element)
            {
                case Element.Ignis:
                    Sparks(position, Vector3.up, color, Mathf.RoundToInt(34 * scale), 9f, 1.1f, 0.15f);
                    Motes(position, new Color(1f, 0.55f, 0.2f), Mathf.RoundToInt(22 * scale), 1.2f * scale, 3.6f, 0.34f);
                    Dust(position, new Color(0.78f, 0.46f, 0.34f), Mathf.RoundToInt(4 * scale), 3.4f, 0.85f * scale);
                    break;
                case Element.Aqua:
                    Sparks(position, Vector3.up * 1.4f, color, Mathf.RoundToInt(40 * scale), 8f, 0.9f, 0.16f);
                    Motes(position, new Color(0.55f, 0.88f, 1f), Mathf.RoundToInt(20 * scale), 1.4f * scale, 1.6f, 0.22f);
                    break;
                case Element.Ventus:
                    Petals(position, new Color(0.62f, 1f, 0.74f, 0.9f), Mathf.RoundToInt(20 * scale), 6f, 0.15f);
                    Motes(position, color, Mathf.RoundToInt(16 * scale), 1.5f * scale, 2.6f, 0.2f);
                    break;
                case Element.Glacies:
                    Sparks(position, Vector3.up, Color.white, Mathf.RoundToInt(38 * scale), 8.5f, 1.3f, 0.17f);
                    Dust(position, new Color(0.80f, 0.94f, 1f), Mathf.RoundToInt(6 * scale), 2.4f, 1.5f * scale);
                    break;
                case Element.Umbra:
                    Petals(position, new Color(0.42f, 0.16f, 0.72f, 0.95f), Mathf.RoundToInt(24 * scale), 6.5f, 0.17f);
                    Motes(position, color, Mathf.RoundToInt(20 * scale), 1.4f * scale, 1.9f, 0.26f);
                    break;
                default:
                    Sparks(position, Vector3.up, color, Mathf.RoundToInt(36 * scale), 9f, 1.2f, 0.15f);
                    Motes(position, new Color(1f, 0.95f, 0.75f), Mathf.RoundToInt(24 * scale), 1.4f * scale, 2.8f, 0.2f);
                    break;
            }
        }

        public void Landing(Vector3 position, float power)
        {
            Dust(position, GroundColor(position), Mathf.RoundToInt(5 + power * 9f), 2.2f + power * 2.6f, 0.65f + power * 0.7f);
        }

        public static Color GroundColor(Vector3 position)
        {
            Game game = Game.Instance;
            if (game == null || game.World == null) return new Color(0.75f, 0.70f, 0.60f);
            switch (game.World.SurfaceAt(position))
            {
                case Surface.Sand: return new Color(0.93f, 0.86f, 0.68f);
                case Surface.Snow: return new Color(0.95f, 0.98f, 1f);
                case Surface.Ash: return new Color(0.38f, 0.32f, 0.42f);
                case Surface.Stone: return new Color(0.75f, 0.75f, 0.78f);
                default: return new Color(0.74f, 0.70f, 0.56f);
            }
        }

        // ------------------------------------------------------------------ penanda serangan

        public GroundMarker CircleMarker(Vector3 position, float radius, float seconds, bool unparryable)
        {
            GroundMarker marker = BorrowMarker();
            marker.ShowCircle(position, radius, seconds, MarkerColor(unparryable));
            return marker;
        }

        public GroundMarker LaneMarker(Vector3 position, Vector3 forward, float width, float length, float seconds, bool unparryable)
        {
            GroundMarker marker = BorrowMarker();
            marker.ShowLane(position, forward, width, length, seconds, MarkerColor(unparryable));
            return marker;
        }

        private static Color MarkerColor(bool unparryable)
        {
            return unparryable ? new Color(1f, 0.10f, 0.08f, 0.9f) : new Color(1f, 0.52f, 0.12f, 0.8f);
        }

        private GroundMarker BorrowMarker()
        {
            foreach (GroundMarker marker in markers)
            {
                if (!marker.Busy) return marker;
            }
            GroundMarker created = GroundMarker.Create(transform);
            markers.Add(created);
            return created;
        }

        // ------------------------------------------------------------------ cahaya

        public void Register(WorldLamp lamp)
        {
            if (!lamps.Contains(lamp)) lamps.Add(lamp);
        }

        public void Unregister(WorldLamp lamp)
        {
            lamps.Remove(lamp);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            for (int i = flares.Count - 1; i >= 0; i--)
            {
                Flare flare = flares[i];
                flare.age += dt;
                if (flare.age >= flare.life) flares.RemoveAt(i);
                else flares[i] = flare;
            }

            float exposureScale = Mathf.Pow(2f, Exposure);
            for (int i = 0; i < lights.Count; i++)
            {
                Light item = lights[i];
                int index = flares.Count - 1 - i;
                bool active = index >= 0;
                if (item.enabled != active) item.enabled = active;
                if (!active) continue;
                Flare flare = flares[index];
                float fade = 1f - flare.age / flare.life;
                item.transform.position = flare.position;
                item.color = flare.color;
                item.range = flare.range;
                item.intensity = flare.power * fade * fade * exposureScale * 11f;
            }
            UpdateToonLights();
        }

        /// <summary>Shader karakter menerima empat cahaya terdekat agar ikut diterangi efek dan lampu.</summary>
        private void UpdateToonLights()
        {
            Vector3 focus = Game.Instance != null && Game.Instance.Player != null ? Game.Instance.Player.transform.position : Vector3.zero;
            int used = 0;
            for (int i = flares.Count - 1; i >= 0 && used < ToonLightCount; i--)
            {
                Flare flare = flares[i];
                float fade = 1f - flare.age / flare.life;
                pointPositions[used] = new Vector4(flare.position.x, flare.position.y, flare.position.z, flare.range);
                Color color = flare.color * (flare.power * fade * 0.55f);
                pointColors[used] = new Vector4(color.r, color.g, color.b, 1f);
                used++;
            }
            foreach (WorldLamp lamp in lamps)
            {
                if (used >= ToonLightCount) break;
                if (!lamp.Lit || (lamp.transform.position - focus).sqrMagnitude > 196f) continue;
                Vector3 p = lamp.LightPosition;
                pointPositions[used] = new Vector4(p.x, p.y, p.z, lamp.Range);
                Color color = lamp.Tint * (0.75f * lamp.Strength);
                pointColors[used] = new Vector4(color.r, color.g, color.b, 1f);
                used++;
            }
            for (int i = used; i < ToonLightCount; i++)
            {
                pointPositions[i] = new Vector4(0f, -1000f, 0f, 0.01f);
                pointColors[i] = Vector4.zero;
            }
            Shader.SetGlobalVectorArray(PointPosition, pointPositions);
            Shader.SetGlobalVectorArray(PointColor, pointColors);
        }
    }
}

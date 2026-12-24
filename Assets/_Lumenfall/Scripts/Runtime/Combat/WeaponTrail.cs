using UnityEngine;

namespace Lumenfall
{
    /// <summary>
    /// Jejak tebasan yang mengikuti bilah sesungguhnya. Titik antar frame dihaluskan dengan
    /// kurva Catmull-Rom sehingga lengkungnya mulus walau ayunan hanya beberapa frame.
    /// </summary>
    [DefaultExecutionOrder(300)]
    public sealed class WeaponTrail : MonoBehaviour
    {
        private const int Samples = 40;
        private const int Subdivisions = 5;

        private struct Sample
        {
            public Vector3 basePoint;
            public Vector3 tipPoint;
            public float time;
        }

        private readonly Sample[] samples = new Sample[Samples];
        private Vector3[] vertices;
        private Vector2[] uvs;
        private Color[] colors;
        private int[] triangles;
        private Mesh mesh;
        private Material material;
        private MeshRenderer meshRenderer;
        private CharacterVisual visual;
        private int count;
        private float emitTimer;
        private float life = 0.14f;
        private Color tint = Color.white;

        public static WeaponTrail Create(CharacterVisual owner)
        {
            GameObject child = new GameObject(owner.name + " Trail");
            WeaponTrail trail = child.AddComponent<WeaponTrail>();
            trail.visual = owner;
            return trail;
        }

        private void Awake()
        {
            int points = (Samples - 1) * Subdivisions + 1;
            vertices = new Vector3[points * 2];
            uvs = new Vector2[points * 2];
            colors = new Color[points * 2];
            triangles = new int[(points - 1) * 6];
            for (int i = 0; i < points - 1; i++)
            {
                int v = i * 2;
                int t = i * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v + 1;
                triangles[t + 4] = v + 3;
                triangles[t + 5] = v + 2;
            }
            mesh = new Mesh { name = "Jejak Tebasan" };
            mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            meshRenderer = gameObject.AddComponent<MeshRenderer>();
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.enabled = false;
        }

        private void Start()
        {
            material = VfxSystem.CreateMaterial(VfxShape.Slash, true);
            material.SetFloat("_SoftDistance", 0f);
            meshRenderer.sharedMaterial = material;
        }

        /// <summary>Menyalakan jejak selama beberapa saat dengan warna tertentu.</summary>
        public void Emit(float seconds, Color color, float trailLife = 0.14f, float intensity = 1.6f)
        {
            if (emitTimer <= 0f) count = 0;
            emitTimer = Mathf.Max(emitTimer, seconds);
            life = trailLife;
            tint = color;
            if (material != null) material.SetFloat("_Intensity", intensity);
        }

        public void Stop()
        {
            emitTimer = 0f;
        }

        private void LateUpdate()
        {
            float now = Time.time;
            if (emitTimer > 0f && visual != null && visual.WeaponTransform != null)
            {
                emitTimer -= Time.deltaTime;
                Transform blade = visual.WeaponTransform;
                Push(new Sample
                {
                    basePoint = blade.TransformPoint(visual.BladeBase),
                    tipPoint = blade.TransformPoint(visual.BladeTip),
                    time = now
                });
            }
            while (count > 0 && now - samples[count - 1].time > life) count--;
            if (count < 3)
            {
                if (meshRenderer.enabled) meshRenderer.enabled = false;
                return;
            }
            Rebuild(now);
        }

        private void Push(Sample sample)
        {
            if (count > 0 && (samples[0].tipPoint - sample.tipPoint).sqrMagnitude < 0.0004f)
            {
                samples[0].time = sample.time;
                return;
            }
            int limit = Mathf.Min(count, Samples - 1);
            for (int i = limit; i > 0; i--) samples[i] = samples[i - 1];
            samples[0] = sample;
            count = limit + 1;
        }

        private void Rebuild(float now)
        {
            int last = (count - 1) * Subdivisions;
            Vector3 origin = samples[0].tipPoint;
            transform.position = origin;
            for (int i = 0; i <= last; i++)
            {
                int segment = Mathf.Min(i / Subdivisions, count - 2);
                float t = (i - segment * Subdivisions) / (float)Subdivisions;
                Sample p0 = samples[Mathf.Max(segment - 1, 0)];
                Sample p1 = samples[segment];
                Sample p2 = samples[segment + 1];
                Sample p3 = samples[Mathf.Min(segment + 2, count - 1)];
                Vector3 basePoint = CatmullRom(p0.basePoint, p1.basePoint, p2.basePoint, p3.basePoint, t);
                Vector3 tipPoint = CatmullRom(p0.tipPoint, p1.tipPoint, p2.tipPoint, p3.tipPoint, t);
                float age = 1f - Mathf.Clamp01((now - Mathf.Lerp(p1.time, p2.time, t)) / life);
                int v = i * 2;
                vertices[v] = basePoint - origin;
                vertices[v + 1] = tipPoint - origin;
                uvs[v] = new Vector2(age, 0f);
                uvs[v + 1] = new Vector2(age, 1f);
                colors[v] = colors[v + 1] = tint;
            }
            for (int i = last + 1; i < vertices.Length / 2; i++)
            {
                vertices[i * 2] = vertices[last * 2];
                vertices[i * 2 + 1] = vertices[last * 2];
                colors[i * 2] = colors[i * 2 + 1] = Color.clear;
            }
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.colors = colors;
            if (mesh.GetIndexCount(0) == 0) mesh.triangles = triangles;
            mesh.RecalculateBounds();
            meshRenderer.enabled = true;
        }

        private static Vector3 CatmullRom(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3);
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
        }
    }
}

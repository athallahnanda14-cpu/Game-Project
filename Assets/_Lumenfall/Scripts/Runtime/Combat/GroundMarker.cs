using UnityEngine;
using UnityEngine.Rendering;

namespace Lumenfall
{
    /// <summary>Penanda area serangan yang mengikuti lekuk tanah.</summary>
    public sealed class GroundMarker : MonoBehaviour
    {
        private const int Rings = 6;
        private const int Segments = 36;
        private const int LaneX = 4;
        private const int LaneZ = 18;

        private static readonly int Progress = Shader.PropertyToID("_Progress");
        private static readonly int Tint = Shader.PropertyToID("_Tint");
        private static readonly int ShapeId = Shader.PropertyToID("_Shape");

        private Mesh circleMesh;
        private Mesh laneMesh;
        private Vector3[] circlePoints;
        private Vector3[] lanePoints;
        private Vector3[] circleBase;
        private Vector3[] laneBase;
        private MeshFilter filter;
        private MeshRenderer view;
        private Material material;
        private Color color;
        private float duration;
        private float age;

        public bool Busy { get; private set; }

        public static GroundMarker Create(Transform parent)
        {
            GameObject child = new GameObject("Penanda Serangan");
            child.transform.SetParent(parent, false);
            GroundMarker marker = child.AddComponent<GroundMarker>();
            marker.Build();
            return marker;
        }

        private void Build()
        {
            filter = gameObject.AddComponent<MeshFilter>();
            view = gameObject.AddComponent<MeshRenderer>();
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.receiveShadows = false;
            material = VfxSystem.CreateMaterial(VfxShape.Marker, false);
            material.SetFloat("_SoftDistance", 0f);
            material.SetFloat("_Intensity", 1.5f);
            view.sharedMaterial = material;
            BuildCircle();
            BuildLane();
            view.enabled = false;
        }

        private void BuildCircle()
        {
            int count = 1 + Rings * Segments;
            circleBase = new Vector3[count];
            circlePoints = new Vector3[count];
            Vector2[] uv = new Vector2[count];
            uv[0] = new Vector2(0.5f, 0.5f);
            for (int r = 0; r < Rings; r++)
            {
                float radius = (r + 1f) / Rings;
                for (int s = 0; s < Segments; s++)
                {
                    float angle = s * Mathf.PI * 2f / Segments;
                    int index = 1 + r * Segments + s;
                    circleBase[index] = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                    uv[index] = new Vector2(circleBase[index].x * 0.5f + 0.5f, circleBase[index].z * 0.5f + 0.5f);
                }
            }
            int[] triangles = new int[Segments * 3 + (Rings - 1) * Segments * 6];
            int t = 0;
            for (int s = 0; s < Segments; s++)
            {
                triangles[t++] = 0;
                triangles[t++] = 1 + (s + 1) % Segments;
                triangles[t++] = 1 + s;
            }
            for (int r = 0; r < Rings - 1; r++)
            {
                for (int s = 0; s < Segments; s++)
                {
                    int a = 1 + r * Segments + s;
                    int b = 1 + r * Segments + (s + 1) % Segments;
                    triangles[t++] = a;
                    triangles[t++] = b;
                    triangles[t++] = a + Segments;
                    triangles[t++] = b;
                    triangles[t++] = b + Segments;
                    triangles[t++] = a + Segments;
                }
            }
            circleMesh = NewMesh(circleBase, uv, triangles);
        }

        private void BuildLane()
        {
            int count = (LaneX + 1) * (LaneZ + 1);
            laneBase = new Vector3[count];
            lanePoints = new Vector3[count];
            Vector2[] uv = new Vector2[count];
            for (int z = 0; z <= LaneZ; z++)
            {
                for (int x = 0; x <= LaneX; x++)
                {
                    int index = z * (LaneX + 1) + x;
                    uv[index] = new Vector2(x / (float)LaneX, z / (float)LaneZ);
                    laneBase[index] = new Vector3(uv[index].x - 0.5f, 0f, uv[index].y);
                }
            }
            int[] triangles = new int[LaneX * LaneZ * 6];
            int t = 0;
            for (int z = 0; z < LaneZ; z++)
            {
                for (int x = 0; x < LaneX; x++)
                {
                    int a = z * (LaneX + 1) + x;
                    triangles[t++] = a;
                    triangles[t++] = a + LaneX + 1;
                    triangles[t++] = a + 1;
                    triangles[t++] = a + 1;
                    triangles[t++] = a + LaneX + 1;
                    triangles[t++] = a + LaneX + 2;
                }
            }
            laneMesh = NewMesh(laneBase, uv, triangles);
        }

        private static Mesh NewMesh(Vector3[] points, Vector2[] uv, int[] triangles)
        {
            Mesh mesh = new Mesh { name = "Penanda" };
            mesh.MarkDynamic();
            mesh.vertices = points;
            mesh.uv = uv;
            Color[] colors = new Color[points.Length];
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
            mesh.colors = colors;
            mesh.triangles = triangles;
            return mesh;
        }

        public void ShowCircle(Vector3 position, float radius, float seconds, Color tint)
        {
            Project(circleMesh, circleBase, circlePoints, position, Quaternion.identity, new Vector3(radius, 1f, radius));
            Begin(circleMesh, VfxShape.Marker, position, seconds, tint);
        }

        public void ShowLane(Vector3 position, Vector3 forward, float width, float length, float seconds, Color tint)
        {
            Quaternion rotation = Quaternion.LookRotation(MathUtil.FlatDirection(forward, Vector3.forward));
            Project(laneMesh, laneBase, lanePoints, position, rotation, new Vector3(width, 1f, length));
            Begin(laneMesh, VfxShape.Lane, position, seconds, tint);
        }

        private static void Project(Mesh mesh, Vector3[] source, Vector3[] points, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            for (int i = 0; i < source.Length; i++)
            {
                Vector3 local = rotation * Vector3.Scale(source[i], scale);
                Vector3 world = position + local;
                float ground = position.y;
                if (Physics.Raycast(world + Vector3.up * 3.5f, Vector3.down, out RaycastHit hit, 9f, WorldMask.Solid, QueryTriggerInteraction.Ignore))
                {
                    ground = hit.point.y;
                }
                local.y = ground - position.y + 0.09f;
                points[i] = local;
            }
            mesh.vertices = points;
            mesh.RecalculateBounds();
        }

        private void Begin(Mesh mesh, VfxShape shape, Vector3 position, float seconds, Color tint)
        {
            transform.SetPositionAndRotation(position, Quaternion.identity);
            filter.sharedMesh = mesh;
            material.SetFloat(ShapeId, (float)shape);
            material.SetFloat(Progress, 0f);
            color = tint;
            duration = Mathf.Max(0.05f, seconds);
            age = 0f;
            Busy = true;
            view.enabled = true;
        }

        public void Cancel()
        {
            Busy = false;
            view.enabled = false;
        }

        private void Update()
        {
            if (!Busy) return;
            age += Time.deltaTime;
            float t = age / duration;
            material.SetFloat(Progress, Mathf.Clamp01(t));
            Color current = color;
            current.a *= Mathf.Clamp01(age * 9f) * (1f - Mathf.Clamp01((t - 1f) * 7f));
            material.SetColor(Tint, current);
            if (t > 1.15f) Cancel();
        }

        private void OnDestroy()
        {
            Destroy(circleMesh);
            Destroy(laneMesh);
            Destroy(material);
        }
    }
}

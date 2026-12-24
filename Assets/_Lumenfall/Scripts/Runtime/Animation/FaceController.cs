using UnityEngine;

namespace Lumenfall
{
    /// <summary>Kedipan, ekspresi, dan gerak bibir berdasarkan blendshape pada mesh wajah.</summary>
    public sealed class FaceController : MonoBehaviour
    {
        public SkinnedMeshRenderer face;

        private static readonly string[] Shapes =
        {
            "Blink", "EyeSmile", "EyeWide", "BrowAngry", "BrowSad", "BrowUp",
            "MouthSmile", "MouthA", "MouthO", "MouthGrin", "MouthFrown"
        };

        private readonly int[] indices = new int[Shapes.Length];
        private readonly float[] current = new float[Shapes.Length];
        private readonly float[] target = new float[Shapes.Length];
        private float blinkTimer = 2f;
        private float blinkPhase = -1f;
        private float talkTimer;
        private float moodTimer;
        private bool ready;

        private void Awake()
        {
            Prepare();
        }

        private void Prepare()
        {
            if (ready) return;
            ready = true;
            for (int i = 0; i < Shapes.Length; i++)
            {
                indices[i] = -1;
                if (face == null || face.sharedMesh == null) continue;
                Mesh mesh = face.sharedMesh;
                for (int s = 0; s < mesh.blendShapeCount; s++)
                {
                    string shapeName = mesh.GetBlendShapeName(s);
                    if (shapeName == Shapes[i] || shapeName.EndsWith("." + Shapes[i], System.StringComparison.Ordinal)) indices[i] = s;
                }
            }
        }

        /// <summary>Mengatur suasana hati. Durasi nol berarti bertahan sampai diganti.</summary>
        public void SetMood(string mood, float seconds = 0f)
        {
            for (int i = 0; i < target.Length; i++) target[i] = 0f;
            switch (mood)
            {
                case "smile":
                    Set("MouthSmile", 0.9f);
                    Set("BrowUp", 0.25f);
                    break;
                case "joy":
                    Set("EyeSmile", 1f);
                    Set("MouthGrin", 0.85f);
                    Set("BrowUp", 0.4f);
                    break;
                case "angry":
                    Set("BrowAngry", 1f);
                    Set("MouthFrown", 0.6f);
                    break;
                case "battle":
                    Set("BrowAngry", 0.8f);
                    Set("EyeWide", 0.2f);
                    break;
                case "shout":
                    Set("BrowAngry", 1f);
                    Set("MouthA", 0.9f);
                    break;
                case "sad":
                    Set("BrowSad", 1f);
                    Set("MouthFrown", 0.7f);
                    break;
                case "surprise":
                    Set("EyeWide", 1f);
                    Set("BrowUp", 1f);
                    Set("MouthO", 0.7f);
                    break;
                case "pain":
                    Set("Blink", 0.65f);
                    Set("BrowSad", 0.8f);
                    Set("MouthGrin", 0.35f);
                    break;
                case "closed":
                    Set("Blink", 1f);
                    break;
            }
            moodTimer = seconds;
        }

        public void Talk(float seconds)
        {
            talkTimer = seconds;
        }

        private void Set(string shape, float value)
        {
            for (int i = 0; i < Shapes.Length; i++)
            {
                if (Shapes[i] == shape) target[i] = value;
            }
        }

        private void LateUpdate()
        {
            if (!ready) Prepare();
            if (face == null) return;
            float dt = Time.unscaledDeltaTime;

            if (moodTimer > 0f)
            {
                moodTimer -= dt;
                if (moodTimer <= 0f) SetMood(string.Empty);
            }

            blinkTimer -= dt;
            if (blinkTimer <= 0f && blinkPhase < 0f)
            {
                blinkPhase = 0f;
                blinkTimer = Random.Range(1.8f, 5.2f);
            }
            float blink = 0f;
            if (blinkPhase >= 0f)
            {
                blinkPhase += dt / 0.16f;
                blink = Mathf.Sin(Mathf.Clamp01(blinkPhase) * Mathf.PI);
                if (blinkPhase >= 1f) blinkPhase = -1f;
            }

            float mouth = 0f;
            if (talkTimer > 0f)
            {
                talkTimer -= dt;
                mouth = Mathf.Clamp01(Mathf.PerlinNoise(Time.unscaledTime * 9f, 3.7f) * 1.7f - 0.45f);
            }

            for (int i = 0; i < Shapes.Length; i++)
            {
                current[i] = MathUtil.Damp(current[i], target[i], 14f, dt);
                if (indices[i] < 0) continue;
                float value = current[i];
                if (i == 0) value = Mathf.Max(value, blink * (1f - current[1]));
                if (i == 7) value = Mathf.Max(value, mouth * 0.75f);
                if (i == 8) value = Mathf.Max(value, mouth * 0.25f);
                face.SetBlendShapeWeight(indices[i], Mathf.Clamp01(value) * 100f);
            }
        }
    }
}

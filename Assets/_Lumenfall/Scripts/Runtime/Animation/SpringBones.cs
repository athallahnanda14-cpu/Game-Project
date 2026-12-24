using System;
using UnityEngine;

namespace Lumenfall
{
    [Serializable]
    public sealed class SpringChain
    {
        public string name;
        public Transform[] bones;
        public float stiffness = 180f;
        public float damping = 0.2f;
        public float gravity = 3f;
        public float windScale = 6f;
        /// <summary>Bagian gerak badan yang ikut terbawa. Nilai 1 berarti ruas tidak merasakan lari sama sekali.</summary>
        public float carry = 0.9f;
        /// <summary>Simpangan terbesar dari pose animasi, dalam derajat.</summary>
        public float limit = 45f;
        /// <summary>Bagian dari batas itu yang berlaku ke arah badan. Nilai kecil mencegah rok menguncup seperti balon.</summary>
        public float inward = 1f;
        public bool collideLegs;
        public bool collideBody;
    }

    /// <summary>
    /// Fisika sekunder untuk rambut, rok, jubah, dan pita. Setiap ruas disimulasikan sebagai
    /// partikel Verlet yang selalu ditarik kembali ke pose animasi. Sebagian besar gerak badan ikut
    /// dibawa, dan sudutnya dibatasi, sehingga rambut dan rok mengayun tanpa pernah terbalik.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class SpringBones : MonoBehaviour
    {
        [Serializable]
        private struct Joint
        {
            public Transform bone;
            public Quaternion restRotation;
            public Vector3 axis;
            public float length;
            public float limit;
            public float inward;
            public Vector3 outward;
            public Vector3 position;
            public Vector3 previous;
            public int chain;
        }

        private struct Capsule
        {
            public Transform a;
            public Transform b;
            public float radius;
            public bool legs;
        }

        public SpringChain[] chains = Array.Empty<SpringChain>();

        private Joint[] joints = Array.Empty<Joint>();
        private Capsule[] capsules = Array.Empty<Capsule>();
        private Transform hips;
        private Vector3 lastRoot;
        private Quaternion lastTurn = Quaternion.identity;
        private bool ready;

        public void Build()
        {
            int count = 0;
            foreach (SpringChain chain in chains)
            {
                if (chain.bones != null) count += chain.bones.Length;
            }
            joints = new Joint[count];
            hips = FindDeep(transform, "Hips");
            if (hips == null) hips = transform;
            int index = 0;
            for (int c = 0; c < chains.Length; c++)
            {
                Transform[] bones = chains[c].bones;
                if (bones == null) continue;
                for (int i = 0; i < bones.Length; i++)
                {
                    Transform bone = bones[i];
                    if (bone == null) continue;
                    Vector3 tip;
                    if (i + 1 < bones.Length && bones[i + 1] != null)
                    {
                        tip = bones[i + 1].position;
                    }
                    else
                    {
                        float size = i > 0 && bones[i - 1] != null ? Vector3.Distance(bones[i - 1].position, bone.position) : 0.08f;
                        tip = bone.position + bone.up * Mathf.Max(size, 0.03f);
                    }
                    Vector3 local = bone.InverseTransformPoint(tip);
                    Vector3 side = bone.position - hips.position;
                    side -= transform.up * Vector3.Dot(side, transform.up);
                    joints[index++] = new Joint
                    {
                        bone = bone,
                        restRotation = bone.localRotation,
                        axis = local.normalized,
                        length = Vector3.Distance(tip, bone.position),
                        limit = chains[c].limit * (i == 0 ? 1f : 0.45f) * Mathf.Deg2Rad,
                        inward = i == 0 ? Mathf.Lerp(chains[c].inward, 1f, 0.2f) : chains[c].inward,
                        outward = hips.InverseTransformDirection(side.normalized),
                        position = tip,
                        previous = tip,
                        chain = c
                    };
                }
            }
            Array.Resize(ref joints, index);
            BuildColliders();
            lastRoot = transform.position;
            lastTurn = transform.rotation;
            ready = true;
        }

        private void BuildColliders()
        {
            Transform Find(string boneName) => FindDeep(transform, boneName);
            capsules = new[]
            {
                new Capsule { a = Find("UpperLeg.L"), b = Find("LowerLeg.L"), radius = 0.082f, legs = true },
                new Capsule { a = Find("UpperLeg.R"), b = Find("LowerLeg.R"), radius = 0.082f, legs = true },
                new Capsule { a = Find("LowerLeg.L"), b = Find("Foot.L"), radius = 0.062f, legs = true },
                new Capsule { a = Find("LowerLeg.R"), b = Find("Foot.R"), radius = 0.062f, legs = true },
                new Capsule { a = Find("Hips"), b = Find("Chest"), radius = 0.115f, legs = false },
                new Capsule { a = Find("UpperChest"), b = Find("Neck"), radius = 0.105f, legs = false }
            };
        }

        private static Transform FindDeep(Transform root, string boneName)
        {
            if (root.name == boneName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), boneName);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>Mengembalikan ruas ke pose istirahat; dipanggil sebelum animasi dievaluasi.</summary>
        public void ResetPose()
        {
            if (!ready) return;
            for (int i = 0; i < joints.Length; i++)
            {
                joints[i].bone.localRotation = joints[i].restRotation;
            }
        }

        public void Teleported()
        {
            if (!ready) return;
            ResetPose();
            for (int i = 0; i < joints.Length; i++)
            {
                Vector3 tip = joints[i].bone.TransformPoint(joints[i].axis * (joints[i].length / Mathf.Max(joints[i].bone.lossyScale.x, 0.001f)));
                joints[i].position = tip;
                joints[i].previous = tip;
            }
            lastRoot = transform.position;
            lastTurn = transform.rotation;
        }

        /// <summary>Membawa ruas mengikuti perpindahan dan putaran badan agar lari cepat tidak menerbangkan rambut.</summary>
        private void Carry()
        {
            Vector3 root = transform.position;
            Quaternion turn = transform.rotation * Quaternion.Inverse(lastTurn);
            for (int i = 0; i < joints.Length; i++)
            {
                ref Joint joint = ref joints[i];
                float carry = chains[joint.chain].carry;
                Vector3 position = Vector3.Lerp(joint.position, root + turn * (joint.position - lastRoot), carry);
                joint.previous += position - joint.position;
                joint.position = position;
            }
            lastRoot = root;
            lastTurn = transform.rotation;
        }

        /// <summary>Menjalankan simulasi setelah pose animasi frame ini selesai.</summary>
        public void Simulate(float deltaTime, Vector3 wind)
        {
            if (!ready || joints.Length == 0) return;
            if ((transform.position - lastRoot).sqrMagnitude > 9f) Teleported();
            else Carry();
            float dt = Mathf.Min(deltaTime, 0.033f);
            if (dt <= 0.00001f)
            {
                for (int i = 0; i < joints.Length; i++) Aim(ref joints[i]);
                return;
            }

            int steps = dt > 0.012f ? 2 : 1;
            float step = dt / steps;
            for (int s = 0; s < steps; s++)
            {
                for (int i = 0; i < joints.Length; i++)
                {
                    ref Joint joint = ref joints[i];
                    SpringChain chain = chains[joint.chain];
                    float gust = Mathf.PerlinNoise(Time.time * 0.8f + joint.chain * 0.23f, 3.7f) - 0.25f;
                    joint.bone.localRotation = joint.restRotation;
                    Vector3 origin = joint.bone.position;
                    Vector3 restDirection = joint.bone.TransformDirection(joint.axis);
                    Vector3 rest = origin + restDirection * joint.length;

                    float drag = Mathf.Pow(1f - Mathf.Clamp01(chain.damping), step * 60f);
                    Vector3 velocity = (joint.position - joint.previous) * drag;
                    joint.previous = joint.position;
                    Vector3 force = (rest - joint.position) * chain.stiffness;
                    force += Vector3.down * chain.gravity;
                    force += wind * (chain.windScale * gust);
                    Vector3 next = joint.position + velocity + force * (step * step);

                    if (chain.collideLegs || chain.collideBody) next = Collide(next, chain);
                    Vector3 direction = Limit((next - origin).normalized, restDirection, joint);
                    joint.position = origin + direction * joint.length;
                    Aim(ref joint);
                }
            }
        }

        private Vector3 Limit(Vector3 direction, Vector3 rest, in Joint joint)
        {
            float dot = Vector3.Dot(direction, rest);
            Vector3 side = direction - rest * dot;
            float size = side.magnitude;
            if (size < 0.0001f) return rest;
            side /= size;
            float allowed = joint.limit;
            if (joint.inward < 1f)
            {
                float into = Mathf.Clamp01(-Vector3.Dot(side, hips.TransformDirection(joint.outward)));
                allowed *= Mathf.Lerp(1f, joint.inward, into);
            }
            return Mathf.Atan2(size, dot) <= allowed ? direction : rest * Mathf.Cos(allowed) + side * Mathf.Sin(allowed);
        }

        private static void Aim(ref Joint joint)
        {
            joint.bone.localRotation = joint.restRotation;
            Vector3 from = joint.bone.TransformDirection(joint.axis);
            Vector3 to = joint.position - joint.bone.position;
            if (to.sqrMagnitude < 0.000001f) return;
            joint.bone.rotation = Quaternion.FromToRotation(from, to) * joint.bone.rotation;
        }

        private Vector3 Collide(Vector3 point, SpringChain chain)
        {
            for (int i = 0; i < capsules.Length; i++)
            {
                Capsule capsule = capsules[i];
                if (capsule.a == null || capsule.b == null) continue;
                if (capsule.legs ? !chain.collideLegs : !chain.collideBody) continue;
                Vector3 a = capsule.a.position;
                Vector3 ab = capsule.b.position - a;
                float t = Mathf.Clamp01(Vector3.Dot(point - a, ab) / Mathf.Max(ab.sqrMagnitude, 0.0001f));
                Vector3 closest = a + ab * t;
                Vector3 away = point - closest;
                float radius = capsule.radius * capsule.a.lossyScale.x;
                float distance = away.magnitude;
                if (distance < radius && distance > 0.0001f) point = closest + away * (radius / distance);
            }
            return point;
        }
    }
}

using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Lumenfall
{
    /// <summary>
    /// Pemutar animasi berbasis Playables dengan crossfade. Tidak memakai Animator Controller
    /// sehingga alur combo diatur sepenuhnya dari kode dan waktunya presisi.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class AnimationPlayer : MonoBehaviour
    {
        private const int Slots = 6;

        private struct Slot
        {
            public AnimationClipPlayable playable;
            public ClipEntry entry;
            public float time;
            public float weight;
            public float speed;
        }

        private readonly Slot[] slots = new Slot[Slots];
        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private int current = -1;
        private float fade;
        private bool ready;

        public string CurrentName { get; private set; } = string.Empty;
        public float CurrentTime => current >= 0 ? slots[current].time : 0f;
        public float CurrentLength => current >= 0 && slots[current].entry != null ? slots[current].entry.length : 0f;
        public bool Finished => current < 0 || (!slots[current].entry.loop && slots[current].time >= slots[current].entry.length);

        private void Awake()
        {
            Prepare();
        }

        private void Prepare()
        {
            if (ready) return;
            Animator animator = GetComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("Lumenfall " + name);
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, Slots);
            AnimationPlayableOutput output = AnimationPlayableOutput.Create(graph, "Pose", animator);
            output.SetSourcePlayable(mixer);
            graph.Play();
            ready = true;
        }

        private void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }

        public bool Has(string clipName)
        {
            ClipEntry entry = GameCatalog.Instance.Clip(clipName);
            return entry != null && entry.clip != null;
        }

        /// <summary>Memutar klip dengan peralihan halus. Klip yang sama tidak diulang kecuali diminta.</summary>
        public void Play(string clipName, float fadeSeconds = 0.12f, float speed = 1f, bool restart = true, float startTime = 0f)
        {
            Prepare();
            ClipEntry entry = GameCatalog.Instance.Clip(clipName);
            if (entry == null || entry.clip == null) return;
            if (!restart && current >= 0 && slots[current].entry == entry)
            {
                slots[current].speed = speed;
                return;
            }

            int slot = PickSlot();
            if (slots[slot].playable.IsValid())
            {
                graph.Disconnect(mixer, slot);
                slots[slot].playable.Destroy();
            }

            AnimationClipPlayable playable = AnimationClipPlayable.Create(graph, entry.clip);
            playable.SetApplyFootIK(false);
            graph.Connect(playable, 0, mixer, slot);
            slots[slot] = new Slot
            {
                playable = playable,
                entry = entry,
                time = startTime,
                speed = speed,
                weight = current < 0 || fadeSeconds <= 0f ? 1f : 0f
            };
            current = slot;
            fade = Mathf.Max(fadeSeconds, 0.0001f);
            CurrentName = clipName;
        }

        /// <summary>Berpindah antar siklus langkah tanpa memutus irama kaki.</summary>
        public void PlayCycle(string clipName, float fadeSeconds, float speed)
        {
            ClipEntry entry = GameCatalog.Instance.Clip(clipName);
            if (entry == null || entry.clip == null) return;
            if (current >= 0 && slots[current].entry == entry)
            {
                slots[current].speed = speed;
                return;
            }
            float start = 0f;
            if (current >= 0 && slots[current].entry.loop && slots[current].entry.length > 0f)
            {
                start = Mathf.Repeat(slots[current].time / slots[current].entry.length, 1f) * entry.length;
            }
            Play(clipName, fadeSeconds, speed, true, start);
        }

        public void SetSpeed(float speed)
        {
            if (current >= 0) slots[current].speed = speed;
        }

        private int PickSlot()
        {
            int best = 0;
            float lowest = float.MaxValue;
            for (int i = 0; i < Slots; i++)
            {
                if (!slots[i].playable.IsValid()) return i;
                if (i != current && slots[i].weight < lowest)
                {
                    lowest = slots[i].weight;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>Dipanggil pemilik karakter setiap frame dengan delta waktu lokalnya.</summary>
        public void Tick(float deltaTime)
        {
            if (!ready || current < 0) return;
            float total = 0f;
            for (int i = 0; i < Slots; i++)
            {
                if (!slots[i].playable.IsValid()) continue;
                float target = i == current ? 1f : 0f;
                slots[i].weight = Mathf.MoveTowards(slots[i].weight, target, deltaTime / fade);
                slots[i].time += deltaTime * slots[i].speed;
                ClipEntry entry = slots[i].entry;
                float time = entry.loop && entry.length > 0f ? Mathf.Repeat(slots[i].time, entry.length) : Mathf.Min(slots[i].time, entry.length);
                slots[i].playable.SetTime(time);
                total += Ease(slots[i].weight);
            }
            if (total <= 0f) return;
            for (int i = 0; i < Slots; i++)
            {
                if (slots[i].playable.IsValid()) mixer.SetInputWeight(i, Ease(slots[i].weight) / total);
            }
            graph.Evaluate();
        }

        private static float Ease(float value)
        {
            return value * value * (3f - 2f * value);
        }
    }
}

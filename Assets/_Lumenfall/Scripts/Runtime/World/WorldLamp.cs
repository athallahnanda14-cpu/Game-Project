using UnityEngine;

namespace Lumenfall
{
    /// <summary>Lampu dunia yang menyala saat malam dan ikut menerangi karakter.</summary>
    public sealed class WorldLamp : MonoBehaviour
    {
        public Light source;
        public Color tint = new Color(1f, 0.78f, 0.48f);
        public float range = 9f;
        public float power = 1f;
        public Vector3 offset = new Vector3(0f, 3f, 0f);
        public bool alwaysOn;

        public Color Tint => tint;
        public float Range => range;
        public float Strength { get; private set; }
        public bool Lit => Strength > 0.02f;
        public Vector3 LightPosition => transform.TransformPoint(offset);

        private void OnEnable()
        {
            if (Game.Instance != null && Game.Instance.Vfx != null) Game.Instance.Vfx.Register(this);
        }

        private void Start()
        {
            if (Game.Instance != null && Game.Instance.Vfx != null) Game.Instance.Vfx.Register(this);
        }

        private void OnDisable()
        {
            if (Game.Instance != null && Game.Instance.Vfx != null) Game.Instance.Vfx.Unregister(this);
        }

        private void Update()
        {
            Game game = Game.Instance;
            if (game == null || game.Lighting == null) return;
            float target = alwaysOn ? 1f : game.Lighting.NightAmount;
            Strength = Mathf.MoveTowards(Strength, target * power, Time.deltaTime * 0.6f);
            if (source == null) return;
            bool near = (transform.position - game.ViewPosition).sqrMagnitude < 8100f;
            bool active = Lit && near;
            if (source.enabled != active) source.enabled = active;
            if (active) source.intensity = Strength * Mathf.Pow(2f, game.Vfx.Exposure) * 13f;
        }
    }
}

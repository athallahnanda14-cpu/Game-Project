using System.Collections.Generic;
using UnityEngine;

namespace Lumenfall
{
    /// <summary>
    /// Dasar bersama pemain dan musuh. Menyediakan waktu lokal sehingga hitstop dan
    /// gerak lambat hanya memengaruhi pihak yang terlibat, bukan seluruh dunia.
    /// </summary>
    public abstract class Combatant : MonoBehaviour
    {
        public static readonly List<Combatant> Everyone = new List<Combatant>();

        private float freezeTimer;
        private float slowTimer;
        private float slowScale = 1f;
        private float shakeTimer;
        private float shakePower;

        public CharacterVisual Visual { get; protected set; }
        public abstract bool Alive { get; }
        public abstract float BodyRadius { get; }
        public abstract float BodyHeight { get; }

        public Vector3 Center => transform.position + Vector3.up * (BodyHeight * 0.55f);
        public bool Frozen => freezeTimer > 0f;
        public bool Slowed => slowTimer > 0f;

        /// <summary>Delta waktu yang sudah memperhitungkan hitstop dan perlambatan.</summary>
        public float LocalDelta { get; private set; }

        public abstract HitResult ReceiveHit(in HitInfo hit);

        protected virtual void OnEnable()
        {
            Everyone.Add(this);
        }

        protected virtual void OnDisable()
        {
            Everyone.Remove(this);
        }

        public void Freeze(float seconds)
        {
            freezeTimer = Mathf.Max(freezeTimer, seconds);
        }

        public void Slow(float scale, float seconds)
        {
            slowScale = scale;
            slowTimer = Mathf.Max(slowTimer, seconds);
        }

        public void ShakeBody(float power, float seconds)
        {
            shakePower = power;
            shakeTimer = seconds;
        }

        protected void AdvanceLocalTime()
        {
            float dt = Time.deltaTime;
            LocalDelta = dt;
            if (slowTimer > 0f)
            {
                slowTimer -= dt;
                LocalDelta *= slowScale;
            }
            if (freezeTimer > 0f)
            {
                freezeTimer -= dt;
                LocalDelta = 0f;
            }
            if (Visual != null && Visual.model != null)
            {
                Vector3 offset = Vector3.zero;
                if (shakeTimer > 0f)
                {
                    shakeTimer -= dt;
                    float angle = Time.time * 95f;
                    offset = transform.InverseTransformDirection(Camera.main != null ? Camera.main.transform.right : Vector3.right) * (Mathf.Sin(angle) * shakePower);
                }
                Visual.model.localPosition = offset;
            }
        }
    }
}

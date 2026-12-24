using UnityEngine;

namespace Lumenfall
{
    /// <summary>
    /// Satu-satunya tempat yang mengubah Time.timeScale. Jeda menu, gerak lambat,
    /// dan hentakan waktu digabung di sini supaya tidak saling menimpa.
    /// </summary>
    public sealed class GameClock : MonoBehaviour
    {
        private float slowScale = 1f;
        private float slowTimer;
        private float slowRecover;
        private int pauseRequests;

        public bool Paused => pauseRequests > 0;

        /// <summary>Kekuatan gerak lambat 0..1, dipakai efek layar.</summary>
        public float SlowAmount { get; private set; }

        public void Pause()
        {
            pauseRequests++;
            Apply();
        }

        public void Resume()
        {
            pauseRequests = Mathf.Max(0, pauseRequests - 1);
            Apply();
        }

        public void SlowMotion(float scale, float seconds, float recover = 0.18f)
        {
            slowScale = Mathf.Clamp(scale, 0.02f, 1f);
            slowTimer = seconds;
            slowRecover = Mathf.Max(0.01f, recover);
            Apply();
        }

        public void ClearSlowMotion()
        {
            slowTimer = 0f;
            slowScale = 1f;
            Apply();
        }

        private void Update()
        {
            if (Paused) return;
            if (slowTimer > 0f)
            {
                slowTimer -= Time.unscaledDeltaTime;
            }
            else if (slowScale < 1f)
            {
                slowScale = Mathf.MoveTowards(slowScale, 1f, Time.unscaledDeltaTime / slowRecover);
            }
            SlowAmount = 1f - slowScale;
            Apply();
        }

        private void Apply()
        {
            float scale = Paused ? 0f : slowScale;
            Time.timeScale = scale;
            Time.fixedDeltaTime = 0.02f * Mathf.Max(scale, 0.05f);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }
    }
}

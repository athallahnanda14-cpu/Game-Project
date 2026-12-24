using UnityEngine;

namespace Lumenfall
{
    /// <summary>Kitab sihir melayang di samping tangan kiri dan selalu terbuka menghadap pemiliknya.</summary>
    [DefaultExecutionOrder(250)]
    public sealed class FloatingBook : MonoBehaviour
    {
        private Transform hand;
        private Transform owner;
        private Vector3 spot;
        private Quaternion turn = Quaternion.identity;
        private bool settled;

        /// <summary>Halamannya diperlihatkan ke arah pandang pemiliknya, untuk layar karakter.</summary>
        public bool Presenting { get; set; }

        public void Follow(Transform socket, Transform character)
        {
            hand = socket;
            owner = character;
            settled = false;
        }

        private void OnEnable()
        {
            settled = false;
        }

        private void LateUpdate()
        {
            if (hand == null || owner == null) return;
            float time = Time.unscaledTime;
            Vector3 ahead = owner.forward;
            Vector3 aside = MathUtil.FlatDirection(hand.position - owner.position, -owner.right);
            Vector3 goal = hand.position + aside * 0.15f + Vector3.up * (0.17f + Mathf.Sin(time * 1.9f) * 0.014f);
            Quaternion facing = Presenting
                ? Quaternion.LookRotation(Vector3.up * 0.7f + ahead * 0.72f, Vector3.up * 0.72f - ahead * 0.7f)
                : Quaternion.LookRotation(Vector3.up * 0.8f - ahead * 0.6f, ahead * 0.8f + Vector3.up * 0.6f);
            Quaternion sway = Quaternion.Euler(Mathf.Sin(time * 1.1f) * 3f, 0f, Mathf.Sin(time * 0.8f) * 5f);
            bool jump = !settled || (goal - spot).sqrMagnitude > 2f;
            float step = jump ? 1f : 1f - Mathf.Exp(-28f * Mathf.Min(Time.unscaledDeltaTime, 0.05f));
            settled = true;
            spot = Vector3.Lerp(spot, goal, step);
            turn = jump ? facing * sway : Quaternion.Slerp(turn, facing * sway, step);
            transform.SetPositionAndRotation(spot, turn);
        }
    }
}

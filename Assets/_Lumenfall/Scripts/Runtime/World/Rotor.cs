using UnityEngine;

namespace Lumenfall
{
    /// <summary>Memutar objek dekorasi seperti baling-baling kincir mengikuti hembusan angin.</summary>
    public sealed class Rotor : MonoBehaviour
    {
        public Vector3 axis = Vector3.forward;
        public float degreesPerSecond = 16f;

        private void Update()
        {
            Game game = Game.Instance;
            float gust = game != null && game.Lighting != null ? Mathf.Max(0.4f, game.Lighting.WindVector.magnitude) : 1f;
            transform.Rotate(axis, degreesPerSecond * gust * Time.deltaTime, Space.Self);
        }
    }
}

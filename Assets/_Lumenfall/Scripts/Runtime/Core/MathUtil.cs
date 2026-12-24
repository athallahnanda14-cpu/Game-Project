using UnityEngine;

namespace Lumenfall
{
    public static class MathUtil
    {
        /// <summary>Peredam eksponensial yang hasilnya sama pada frame rate berapa pun.</summary>
        public static float Damp(float current, float target, float sharpness, float deltaTime)
        {
            return Mathf.Lerp(current, target, 1f - Mathf.Exp(-sharpness * deltaTime));
        }

        public static Vector3 Damp(Vector3 current, Vector3 target, float sharpness, float deltaTime)
        {
            return Vector3.Lerp(current, target, 1f - Mathf.Exp(-sharpness * deltaTime));
        }

        public static Quaternion Damp(Quaternion current, Quaternion target, float sharpness, float deltaTime)
        {
            return Quaternion.Slerp(current, target, 1f - Mathf.Exp(-sharpness * deltaTime));
        }

        public static Vector3 Flat(Vector3 value)
        {
            value.y = 0f;
            return value;
        }

        public static Vector3 FlatDirection(Vector3 value, Vector3 fallback)
        {
            value.y = 0f;
            return value.sqrMagnitude > 0.0001f ? value.normalized : fallback;
        }

        public static float FlatDistance(Vector3 a, Vector3 b)
        {
            float x = a.x - b.x;
            float z = a.z - b.z;
            return Mathf.Sqrt(x * x + z * z);
        }

        public static float EaseOut(float t)
        {
            t = 1f - Mathf.Clamp01(t);
            return 1f - t * t * t;
        }

        public static float EaseInOut(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        public static float EaseOutBack(float t)
        {
            t = Mathf.Clamp01(t) - 1f;
            return 1f + 2.70158f * t * t * t + 1.70158f * t * t;
        }

        /// <summary>Kecepatan awal agar benda mendarat di target setelah waktu tertentu.</summary>
        public static Vector3 Ballistic(Vector3 from, Vector3 to, float time, float gravity)
        {
            Vector3 delta = to - from;
            time = Mathf.Max(time, 0.05f);
            return new Vector3(delta.x / time, delta.y / time + 0.5f * gravity * time, delta.z / time);
        }

        public static bool InArc(Vector3 origin, Vector3 forward, Vector3 point, float radius, float targetRadius, float angle)
        {
            Vector3 delta = Flat(point - origin);
            float distance = delta.magnitude;
            if (distance > radius + targetRadius) return false;
            if (distance < targetRadius + 0.35f || angle >= 359f) return true;
            float slack = Mathf.Asin(Mathf.Clamp01(targetRadius / distance)) * Mathf.Rad2Deg;
            return Vector3.Angle(forward, delta) <= angle * 0.5f + slack;
        }
    }
}

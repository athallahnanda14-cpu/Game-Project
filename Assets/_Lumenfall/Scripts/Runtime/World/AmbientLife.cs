using UnityEngine;

namespace Lumenfall
{
    /// <summary>Partikel suasana: kelopak, kunang-kunang, salju, dan bara sesuai wilayah.</summary>
    public sealed class AmbientLife : MonoBehaviour
    {
        private float timer;

        private void Update()
        {
            Game game = Game.Instance;
            if (game == null || game.Player == null || game.World.Terrain == null || game.Mode == GameMode.Menu) return;
            UpdateLoops(game);
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = 0.07f;
            Vector3 center = game.View.transform.position + game.View.transform.forward * 8f;
            Vector3 offset = Random.insideUnitSphere * 14f;
            offset.y = Mathf.Abs(offset.y) * 0.45f;
            Vector3 point = center + offset;
            float ground = game.World.Height(point.x, point.z);
            if (point.y < ground + 0.3f) point.y = ground + Random.Range(0.4f, 4f);
            string region = game.World.Region != null ? game.World.Region.id : string.Empty;
            float night = game.Lighting.NightAmount;
            switch (region)
            {
                case "snow":
                    game.Vfx.Motes(point + Vector3.up * 3f, new Color(0.95f, 0.98f, 1f, 0.8f), 2, 5f, -1.6f, 0.09f);
                    break;
                case "ash":
                    game.Vfx.Motes(point, new Color(1f, 0.42f, 0.22f), 1, 5f, 1.3f, 0.10f);
                    game.Vfx.Petals(point + Vector3.up * 2f, new Color(0.24f, 0.20f, 0.28f, 0.7f), 1, 1.1f, 0.07f);
                    break;
                case "forest":
                    game.Vfx.Motes(point, Color.Lerp(new Color(0.65f, 1f, 0.86f), new Color(0.5f, 0.95f, 1f), Random.value), 1, 4f, 0.35f, 0.12f);
                    break;
                case "village":
                    if (Random.value < 0.6f) game.Vfx.Petals(point + Vector3.up * 2f, new Color(1f, 0.76f, 0.86f, 0.95f), 1, 1.2f, 0.10f);
                    break;
                default:
                    if (night > 0.4f) game.Vfx.Motes(point, new Color(0.85f, 1f, 0.45f), 1, 4f, 0.3f, 0.11f);
                    else if (Random.value < 0.3f) game.Vfx.Petals(point + Vector3.up * 2f, new Color(1f, 0.95f, 0.88f, 0.9f), 1, 1.3f, 0.07f);
                    break;
            }
        }

        private static void UpdateLoops(Game game)
        {
            Vector3 position = game.Player.transform.position;
            float height = position.y;
            float edge = Mathf.Clamp01(1f - (height - 1f) / 16f) * Mathf.Clamp01((position.magnitude - 420f) / 260f);
            float night = game.Lighting.NightAmount;
            string region = game.World.Region != null ? game.World.Region.id : string.Empty;
            game.Audio.SetLoop("loop_ocean", edge * 0.55f);
            game.Audio.SetLoop("loop_wind", Mathf.Clamp01(height / 190f) * 0.5f + (region == "snow" ? 0.3f : 0.06f));
            game.Audio.SetLoop("loop_forest", region == "ash" || region == "snow" ? 0f : (1f - night) * (region == "forest" ? 0.5f : 0.26f));
            game.Audio.SetLoop("loop_night", region == "ash" || region == "snow" ? 0f : night * 0.36f);
        }
    }
}

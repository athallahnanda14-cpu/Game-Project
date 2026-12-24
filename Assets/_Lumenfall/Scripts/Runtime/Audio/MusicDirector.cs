using UnityEngine;

namespace Lumenfall
{
    /// <summary>Memilih musik sesuai wilayah, waktu, dan keadaan tempur.</summary>
    public sealed class MusicDirector : MonoBehaviour
    {
        private float combatHold;

        private void Update()
        {
            Game game = Game.Instance;
            if (game == null || game.Audio == null) return;
            if (game.Mode == GameMode.Title)
            {
                game.Audio.SetMusic("music_title");
                return;
            }
            if (game.Ui != null && game.Ui.MusicOverride != null)
            {
                game.Audio.SetMusic(game.Ui.MusicOverride);
                return;
            }
            combatHold = game.Enemies.InCombat ? 4f : combatHold - Time.deltaTime;
            if (game.Enemies.Boss != null && game.Enemies.Boss.Aggro)
            {
                game.Audio.SetMusic("music_boss");
                return;
            }
            if (combatHold > 0f)
            {
                game.Audio.SetMusic("music_battle");
                return;
            }
            RegionData region = game.World.Region;
            string track = region != null ? region.music : "music_meadow";
            if (game.Lighting.NightAmount > 0.6f && (track == "music_meadow" || track == "music_forest")) track = "music_night";
            game.Audio.SetMusic(track);
        }
    }
}

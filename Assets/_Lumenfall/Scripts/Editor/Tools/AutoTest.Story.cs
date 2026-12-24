using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace Lumenfall.EditorTools
{
    /// <summary>
    /// Uji cerita: gamepad virtual menyusuri jalan dari pantai sampai Takhta Gerhana, berbicara, bertarung,
    /// memanggil karakter, dan melayang sampai cerita tamat. Setelah itu layar toko, tas, peta, simpanan,
    /// panjat, renang, dan kebangkitan dicoba satu per satu. Lamanya sekitar sepuluh menit.
    /// </summary>
    internal static partial class AutoTest
    {
        private const double StepLimit = 300.0;

        /// <summary>Titik-titik jalan cerita setiap 20 meter, berselang-seling x dan z.</summary>
        private static readonly int[] Road =
        {
            20, -838, 21, -818, 26, -799, 31, -779, 38, -760, 44, -742, 51, -723, 56, -703, 61, -684, 62, -664, 61, -644, 55, -625, 46, -607,
            34, -591, 21, -576, 7, -562, -7, -548, -22, -534, -36, -519, -49, -505, -61, -488, -70, -471, -89, -466, -108, -460, -127, -453,
            -145, -445, -163, -436, -180, -426, -197, -415, -214, -404, -230, -392, -246, -380, -262, -368, -277, -356, -293, -343, -309, -331,
            -325, -319, -341, -307, -357, -296, -374, -285, -391, -275, -409, -265, -427, -257, -446, -249, -464, -242, -483, -234, -501, -226,
            -519, -218, -536, -208, -553, -196, -568, -183, -581, -168, -593, -152, -603, -134, -611, -116, -617, -97, -620, -77, -621, -57,
            -620, -37, -614, -18, -607, 0, -597, 18, -585, 34, -572, 49, -557, 63, -542, 75, -526, 87, -509, 98, -491, 108, -474, 117, -455, 125,
            -437, 133, -419, 141, -400, 148, -381, 155, -363, 163, -344, 170, -326, 179, -308, 187, -290, 197, -273, 207, -257, 218, -241, 230,
            -244, 243, -259, 256, -274, 270, -289, 283, -304, 296, -319, 309, -334, 323, -350, 336, -365, 349, -380, 361, -396, 374, -412, 386,
            -428, 398, -444, 410, -460, 422, -476, 434, -492, 446, -507, 458, -522, 472, -536, 486, -549, 502, -561, 517, -573, 534, -583, 551,
            -593, 568, -603, 586
        };

        private static Vector3 anchorSpot;
        private static double anchorTime;
        private static double walkedAt;
        private static double detourUntil;
        private static float detourSide = 1f;
        private static float climbHeight;
        private static double climbSince;
        private static int bumps;
        private static int rescues;
        private static int defeats;

        [MenuItem("Tools/Lumenfall/Uji Cerita", priority = 22)]
        private static void RunStory()
        {
            Launch("alur");
        }

        private static IEnumerable<float> Story()
        {
            double began = clock;
            double stepBegan = clock;
            string shown = string.Empty;
            bool talking = false;
            bumps = rescues = defeats = 0;
            while (!Game.Quests.StoryFinished)
            {
                QuestStepData step = Game.Quests.Step;
                string key = step != null ? Game.Quests.Current.id + " " + Game.Save.Data.questStep : shown;
                if (key != shown)
                {
                    shown = key;
                    stepBegan = clock;
                    Notes.AppendLine("  " + Minutes(clock - began) + "  " + Game.Quests.Current.name + ": " + (step.text.Length > 0 ? step.text : step.type)
                        + "  (Lv. " + Game.Party.Active.Save.level + ", tim " + Game.Party.Members.Count + ")");
                }
                if (clock - stepBegan > StepLimit)
                {
                    Notes.AppendLine("  [GAGAL] tersendat di langkah ini, posisi " + Game.Player.transform.position + ", keadaan " + Game.Player.State + ", mode " + Game.Mode);
                    Shot("tersendat " + key);
                    yield return 0.6f;
                    yield break;
                }
                if (Game.Mode == GameMode.Dialogue)
                {
                    if (!talking)
                    {
                        Press(new GamepadState());
                        yield return 1.6f;
                        Shot("dialog " + key);
                        yield return 0.3f;
                    }
                    talking = true;
                    foreach (float wait in Tap(new GamepadState().WithButton(GamepadButton.South), 0.14f)) yield return wait;
                    continue;
                }
                talking = false;
                foreach (float wait in Act(step)) yield return wait;
            }
            Press(new GamepadState());
            Notes.AppendLine("  " + Minutes(clock - began) + "  Cerita tamat. Tersangkut " + bumps + " kali, dipulihkan " + rescues + " kali, tumbang " + defeats + " kali.");
            yield return 3f;
            Shot("cerita tamat");
            yield return 0.6f;
            foreach (float wait in Systems()) yield return wait;
        }

        /// <summary>Satu keputusan pendek sesuai keadaan sekarang.</summary>
        private static IEnumerable<float> Act(QuestStepData step)
        {
            if (Game.Mode != GameMode.Playing)
            {
                Press(new GamepadState());
                if (Find("Bangkit") != null && Click("Bangkit")) defeats++;
                yield return 1.2f;
                yield break;
            }
            Vector3 position = Game.Player.transform.position;
            Enemy enemy = Game.Enemies.Nearest(position, 20f);
            if (enemy != null && Game.Enemies.InCombat)
            {
                foreach (float wait in Duel(enemy)) yield return wait;
                yield break;
            }
            switch (step != null ? step.type : string.Empty)
            {
                case "talk":
                    Npc npc = Game.Interactions.FindNpc(step.target);
                    bool distant = npc != null && MathUtil.FlatDistance(position, npc.transform.position) > 400f;
                    foreach (float wait in distant ? Travel(Game.Interactions.NearestUnlocked(npc.transform.position)) : Approach(npc)) yield return wait;
                    break;
                case "waypoint":
                    foreach (Waypoint waypoint in Game.Interactions.Waypoints)
                    {
                        if (waypoint.Id != step.target) continue;
                        foreach (float wait in Approach(waypoint)) yield return wait;
                    }
                    break;
                case "goto":
                    Walk(Ground(step.x, step.z));
                    yield return 0.1f;
                    break;
                case "defeat":
                case "boss":
                    Enemy far = Game.Enemies.Nearest(position, 60f);
                    bool arrived = MathUtil.FlatDistance(position, Ground(step.x, step.z)) < 6f;
                    if (arrived && far == null) Press(new GamepadState());
                    else Walk(arrived ? far.transform.position : Ground(step.x, step.z));
                    yield return 0.1f;
                    break;
                case "perform":
                    IEnumerable<float> action = step.target == "wish" ? Wish() : step.target == "glide" ? Glide() : Tap(new GamepadState().WithButton(GamepadButton.RightShoulder), 0.8f);
                    foreach (float wait in action) yield return wait;
                    break;
                default:
                    yield return 0.15f;
                    break;
            }
        }

        private static IEnumerable<float> Tap(GamepadState state, float pause)
        {
            Press(state);
            yield return 0.07f;
            Press(new GamepadState());
            yield return pause;
        }

        private static IEnumerable<float> Approach(Interactable target)
        {
            if (target == null) yield break;
            if (Game.Interactions.Current == target)
            {
                foreach (float wait in Tap(new GamepadState { leftTrigger = 1f }, 0.5f)) yield return wait;
                yield break;
            }
            Walk(target.transform.position);
            yield return 0.08f;
        }

        /// <summary>Bertarung seadanya: menangkis tepat waktu, mengeksekusi, memakai kemampuan, dan berganti karakter.</summary>
        private static IEnumerable<float> Duel(Enemy enemy)
        {
            PlayerController player = Game.Player;
            PartyMember member = Game.Party.Active;
            if (member.Health < member.Stats.MaxHealth * 0.2f)
            {
                Game.Party.RestoreAll();
                rescues++;
            }
            float gap = MathUtil.FlatDistance(enemy.transform.position, player.transform.position) - enemy.BodyRadius;
            GamepadState state = new GamepadState();
            float pause = 0.09f;
            if (Game.Enemies.ThreatTo(player, 0.2f) != null)
            {
                state = state.WithButton(GamepadButton.LeftShoulder);
            }
            else if (player.FinisherTarget != null)
            {
                state.leftTrigger = 1f;
                pause = 0.7f;
            }
            else if (gap > 3.2f)
            {
                Walk(enemy.transform.position, gap > 9f);
                yield return 0.1f;
                yield break;
            }
            else if (member.UltimateReady)
            {
                state.rightTrigger = 1f;
                pause = 1.6f;
            }
            else if (member.SkillReady)
            {
                state = state.WithButton(GamepadButton.RightShoulder);
                pause = 0.45f;
            }
            else
            {
                int next = ReadyMember();
                state = state.WithButton(next == 0 ? GamepadButton.DpadUp : next == 1 ? GamepadButton.DpadRight : next == 2 ? GamepadButton.DpadDown : next == 3 ? GamepadButton.DpadLeft : GamepadButton.West);
            }
            foreach (float wait in Tap(state, pause)) yield return wait;
        }

        private static int ReadyMember()
        {
            for (int i = 0; i < Game.Party.Members.Count; i++)
            {
                if (Game.Party.CanSwitch(i) && Game.Party.Members[i].SkillReady) return i;
            }
            return -1;
        }

        // ------------------------------------------------------------------ berjalan

        private static Vector3 Ground(float x, float z)
        {
            return new Vector3(x, Game.World.Height(x, z), z);
        }

        private static int NearestNode(Vector3 position)
        {
            int best = 0;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < Road.Length / 2; i++)
            {
                float distance = MathUtil.FlatDistance(position, new Vector3(Road[i * 2], 0f, Road[i * 2 + 1]));
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = i;
            }
            return best;
        }

        /// <summary>Mengarahkan stik ke tujuan: menyusuri jalan bila masih jauh, dan memutar bila tersangkut.</summary>
        private static void Walk(Vector3 goal, bool sprint = true)
        {
            PlayerController player = Game.Player;
            Vector3 position = player.transform.position;
            Vector3 aim = goal;
            if (MathUtil.FlatDistance(position, goal) > 40f)
            {
                int here = NearestNode(position);
                int there = NearestNode(goal);
                int next = here + System.Math.Sign(there - here);
                if (here != there) aim = new Vector3(Road[next * 2], 0f, Road[next * 2 + 1]);
            }
            if (clock - walkedAt > 0.5)
            {
                anchorSpot = position;
                anchorTime = clock;
            }
            walkedAt = clock;
            if (clock - anchorTime > 0.9)
            {
                if (MathUtil.FlatDistance(position, anchorSpot) < 0.6f)
                {
                    bumps++;
                    detourUntil = clock + 1.1;
                    detourSide = -detourSide;
                }
                anchorSpot = position;
                anchorTime = clock;
            }
            Vector3 direction = MathUtil.FlatDirection(aim - position, player.transform.forward);
            // Menempel di dinding tanpa bertambah tinggi: lepaskan pegangan lalu memutar, seperti pemain yang menyerah memanjat.
            if (player.State != PlayerState.Climb || position.y > climbHeight + 0.5f)
            {
                climbHeight = position.y;
                climbSince = clock;
            }
            else if (clock - climbSince > 3.0)
            {
                climbSince = clock;
                bumps++;
                detourUntil = clock + 2.4;
                detourSide = -detourSide;
                Press(new GamepadState());
                return;
            }
            bool detour = clock < detourUntil;
            if (detour) direction = Quaternion.Euler(0f, 75f * detourSide, 0f) * direction;
            float turn = Vector3.SignedAngle(Game.View.PlanarForward, direction, Vector3.up);
            GamepadState state = new GamepadState
            {
                leftStick = new Vector2(Vector3.Dot(direction, Game.View.PlanarRight), Vector3.Dot(direction, Game.View.PlanarForward)),
                rightStick = new Vector2(Mathf.Clamp(turn / 60f, -0.9f, 0.9f), 0f)
            };
            if (sprint) state = state.WithButton(GamepadButton.East);
            if (detour && player.Grounded) state = state.WithButton(GamepadButton.South);
            Press(state);
        }

        /// <summary>Teleportasi lewat peta, seperti pemain menekan pin lalu tombolnya.</summary>
        private static IEnumerable<float> Travel(Waypoint target)
        {
            Press(new GamepadState());
            int index = 0;
            for (int i = 0; i < Game.Interactions.Waypoints.Count; i++)
            {
                if (Game.Interactions.Waypoints[i] == target) index = i;
            }
            Game.Ui.Open(new MapScreen());
            yield return 0.8f;
            Submit(Page().Query<Button>(className: "map-pin").AtIndex(index));
            yield return 0.4f;
            Click("Teleportasi");
            yield return 2.2f;
            Check("Teleportasi ke " + target.Data.name, MathUtil.FlatDistance(Game.Player.transform.position, target.ArrivalPoint) < 4f);
        }

        // ------------------------------------------------------------------ kegiatan khusus

        private static IEnumerable<float> Wish()
        {
            Press(new GamepadState());
            int before = Game.Save.Data.history.Count;
            Game.Ui.Open(new GachaScreen());
            yield return 1.4f;
            Click("Panggil 10x");
            yield return 1.3f;
            Shot("panggilan meteor");
            yield return 2.4f;
            Shot("panggilan pertama");
            yield return 0.6f;
            for (int i = 0; i < 12 && Find("Lewati") != null; i++)
            {
                Click("Lewati");
                yield return 1.5f;
                if (Find("Lewati") != null) Shot("panggilan lanjutan");
                yield return 0.3f;
            }
            Check("Panggilan 10x tercatat", Game.Save.Data.history.Count == before + 10);
            Game.Ui.CloseScreen();
            yield return 0.6f;
        }

        private static IEnumerable<float> Glide()
        {
            Press(new GamepadState());
            Game.Player.Teleport(Game.Player.transform.position + Vector3.up * 14f, Game.Player.transform.eulerAngles.y);
            yield return 0.45f;
            foreach (float wait in Tap(new GamepadState().WithButton(GamepadButton.South), 0.2f)) yield return wait;
            Press(new GamepadState { leftStick = new Vector2(0.3f, 0.9f) });
            yield return 1.3f;
            Shot("melayang");
            yield return 4f;
            Press(new GamepadState());
            yield return 1f;
        }

        // ------------------------------------------------------------------ sistem lain

        private static IEnumerable<float> Systems()
        {
            Look(-70f, -500f, 0f, 9.5f);
            yield return 2.5f;
            SaveData save = Game.Save.Data;
            save.journals += 5;
            save.ores += 5;
            save.gold += 20000;

            Game.Ui.OpenShop();
            yield return 0.8f;
            int ores = save.ores;
            Click("Tukar");
            yield return 0.4f;
            Check("Penukaran menambah barang", save.ores == ores + 1);
            Game.Ui.CloseScreen();
            yield return 0.4f;

            CharacterSave active = Game.Party.Active.Save;
            int journals = save.journals;
            Game.Ui.OpenCharacters("stats");
            yield return 0.8f;
            Click("Naikkan (1 jurnal)");
            yield return 0.4f;
            Check("Jurnal menaikkan pengalaman", save.journals == journals - 1);
            Game.Ui.CloseScreen();
            yield return 0.4f;

            Game.Ui.OpenCharacters("weapon");
            yield return 0.8f;
            WeaponSave weapon = save.Weapon(active.weapon);
            int level = weapon.level;
            Click("Tempa");
            yield return 0.4f;
            Check("Senjata naik level", weapon.level == level + 1);
            Button other = Page().Q(className: "side-panel").Query<Button>(className: "card").Where(item => !item.ClassListContains("card-selected")).First();
            if (other != null)
            {
                Submit(other);
                yield return 0.4f;
                Check("Senjata dapat diganti", active.weapon != weapon.uid);
            }
            Game.Ui.CloseScreen();
            yield return 0.4f;

            Look(-39.2f, -443.5f, 0f, 9.5f);
            yield return 1f;
            Press(new GamepadState { leftStick = new Vector2(0f, 1f) });
            float climbed = Game.Player.transform.position.y;
            yield return 2.2f;
            Check("Memanjat dinding", Game.Player.State == PlayerState.Climb || Game.Player.transform.position.y > climbed + 1f);
            Shot("memanjat");
            yield return 0.4f;
            Press(new GamepadState());
            Game.Player.Teleport(new Vector3(20f, WorldService.SeaLevel - 1f, -915f), 180f);
            yield return 1.2f;
            Press(new GamepadState { leftStick = new Vector2(0f, 1f) });
            yield return 1.6f;
            Check("Berenang", Game.Player.Swimming);
            Shot("berenang");
            yield return 0.4f;
            Press(new GamepadState());

            Look(-70f, -500f, 0f, 9.5f);
            yield return 1.5f;
            string before = Snapshot();
            Game.Ui.Open(new MenuScreen());
            yield return 0.8f;
            Click("Kembali ke Layar Judul");
            yield return 2.5f;
            Shot("judul dengan simpanan");
            yield return 0.4f;
            Click("Lanjutkan Petualangan");
            yield return 3f;
            Check("Lanjut dari simpanan", Game.Mode == GameMode.Playing && Snapshot() == before);

            foreach (PartyMember member in Game.Party.Members)
            {
                if (member != Game.Party.Active) member.Damage(float.MaxValue);
            }
            Game.Player.ReceiveHit(new HitInfo { Attack = 1000000f, Multiplier = 1f, Direction = Vector3.forward, Weight = HitWeight.Heavy, Sound = "hurt" });
            yield return 3.6f;
            Shot("tumbang");
            yield return 0.4f;
            Click("Bangkit");
            yield return 2.4f;
            Check("Bangkit setelah tumbang", Game.Mode == GameMode.Playing && Game.Player.Alive && Game.Player.State == PlayerState.Ground);
        }

        // ------------------------------------------------------------------ antarmuka

        private static VisualElement Page()
        {
            return Object.FindFirstObjectByType<UIDocument>().rootVisualElement;
        }

        private static Button Find(string label)
        {
            return Page().Query<Button>().Where(item => item.text != null && item.text.StartsWith(label)).Last();
        }

        private static bool Click(string label)
        {
            Button button = Find(label);
            if (button != null && button.enabledInHierarchy)
            {
                Submit(button);
                return true;
            }
            Notes.AppendLine("  [GAGAL] tombol tidak ada atau tidak aktif: " + label);
            return false;
        }

        private static void Submit(Button button)
        {
            if (button == null) return;
            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
        }

        private static void Check(string label, bool passed)
        {
            Notes.AppendLine((passed ? "  [ok] " : "  [GAGAL] ") + label);
        }

        private static string Snapshot()
        {
            SaveData save = Game.Save.Data;
            return string.Join("|", save.finishedQuests.Count, save.activeQuest, save.questStep, save.characters.Count, save.weapons.Count, save.lumen, save.gold,
                save.waypoints.Count, save.openedChests.Count, string.Join(",", save.party));
        }

        private static string Minutes(double seconds)
        {
            return ((int)seconds / 60).ToString("00") + "." + ((int)seconds % 60).ToString("00");
        }
    }
}

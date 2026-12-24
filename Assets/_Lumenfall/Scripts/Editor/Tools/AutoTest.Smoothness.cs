using System.Collections.Generic;
using System.Text;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;

namespace Lumenfall.EditorTools
{
    /// <summary>
    /// Uji kelancaran: karakter berlari dari pantai menuju hutan sambil setiap frame diukur. Waktu pada frame yang
    /// tersendat dibandingkan dengan frame biasa untuk tiap penanda Profiler, sehingga terlihat apa penyebabnya.
    /// </summary>
    internal static partial class AutoTest
    {
        private const float HitchSeconds = 0.036f;
        private const double RunSeconds = 110.0;

        private static readonly List<ProfilerRecorder> Recorders = new List<ProfilerRecorder>();
        private static readonly List<string> RecorderNames = new List<string>();
        private static readonly List<double> HitchCosts = new List<double>();
        private static readonly List<double> UsualCosts = new List<double>();
        private static readonly StringBuilder HitchList = new StringBuilder();
        private static readonly List<int> HitchOrder = new List<int>();

        /// <summary>Penanda yang membungkus seluruh frame, sehingga tidak menjelaskan apa-apa.</summary>
        private static readonly HashSet<string> Wrappers = new HashSet<string>
        {
            "UpdateScene", "Main Thread", "Application.Tick", "Application.UpdateScene", "UpdateSceneIfNeeded", "PlayerLoop", "CPU Total Frame Time",
            "CPU Main Thread Frame Time", "CPU Render Thread Frame Time", "GPU Frame Time", "WaterSurfaceSimulation", "RaytracingReflectionDirectionGeneration"
        };
        private static int hitchCount;
        private static int usualCount;
        private static int collections;
        private static bool measuring;

        [MenuItem("Tools/Lumenfall/Uji Kelancaran", priority = 23)]
        private static void RunSmoothness()
        {
            Launch("lancar");
        }

        private static IEnumerable<float> Smoothly()
        {
            foreach (CharacterData data in Game.Database.Characters) Game.Inventory.GrantCharacter(data.id);
            SaveData save = Game.Save.Data;
            save.party.Clear();
            save.party.AddRange(new[] { "lyra", "kaelis", "seraphine", "mirelle" });
            Game.Party.Rebuild();
            Look(20f, -818f, 0f, 9.5f);
            yield return 3f;
            Game.Ui.SkipDialogue();
            Vector3 goal = Ground(-560f, -190f);
            double began = clock;
            RestartTimes();
            // Ribuan penanda profiler ikut memperlambat, jadi FPS diukur dulu tanpa penanda, baru penyebabnya dicari.
            while (clock - began < RunSeconds && MathUtil.FlatDistance(Game.Player.transform.position, goal) > 8f)
            {
                if (!measuring && clock - began > RunSeconds * 0.6)
                {
                    Notes.AppendLine("  " + Smoothness());
                    StartRecorders();
                    measuring = true;
                }
                if (Game.Mode == GameMode.Dialogue) Game.Ui.SkipDialogue();
                Game.Party.RestoreAll();
                Walk(goal);
                yield return 0.1f;
            }
            Press(new GamepadState());
            if (!measuring)
            {
                Notes.AppendLine("  " + Smoothness());
                yield break;
            }
            measuring = false;
            ReportHitches();
        }

        private static void StartRecorders()
        {
            List<ProfilerRecorderHandle> handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            foreach (ProfilerRecorderHandle handle in handles)
            {
                ProfilerRecorderDescription about = ProfilerRecorderHandle.GetDescription(handle);
                if (about.UnitType != ProfilerMarkerDataUnit.TimeNanoseconds) continue;
                ProfilerRecorder recorder = new ProfilerRecorder(handle, 1, ProfilerRecorderOptions.Default | ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
                recorder.Start();
                Recorders.Add(recorder);
                RecorderNames.Add(about.Name);
                HitchCosts.Add(0.0);
                UsualCosts.Add(0.0);
            }
            collections = System.GC.CollectionCount(0);
            HitchList.Clear();
            hitchCount = usualCount = 0;
        }

        /// <summary>Dipanggil setiap frame selama pengukuran berlangsung.</summary>
        private static void MeasureFrame(float seconds)
        {
            if (!measuring) return;
            int now = System.GC.CollectionCount(0);
            bool hitch = seconds > HitchSeconds;
            if (seconds > HitchSeconds * 1.5f && HitchList.Length < 24000)
            {
                HitchList.Append("    ").Append(clock.ToString("0.0")).Append(" dtk: ").Append((seconds * 1000f).ToString("0")).Append(" ms")
                    .Append(now > collections ? ", sampah memori dibersihkan" : string.Empty).Append("  ").Append(Blame()).AppendLine();
            }
            collections = now;
            if (!hitch && Time.frameCount % 8 != 0) return;
            List<double> costs = hitch ? HitchCosts : UsualCosts;
            for (int i = 0; i < Recorders.Count; i++)
            {
                // Beberapa penanda kadang melaporkan angka mustahil, jadi hanya waktu yang masuk akal yang dijumlahkan.
                long value = Recorders[i].LastValue;
                if (value > 0 && value < 5000000000) costs[i] += value * 1e-6;
            }
            if (hitch) hitchCount++;
            else usualCount++;
        }

        /// <summary>Lima penanda yang pada frame ini paling jauh melampaui waktu biasanya.</summary>
        private static string Blame()
        {
            HitchOrder.Clear();
            for (int i = 0; i < Recorders.Count; i++)
            {
                if (Recorders[i].LastValue > 6000000 && Recorders[i].LastValue < 5000000000 && !Wrappers.Contains(RecorderNames[i])) HitchOrder.Add(i);
            }
            double Extra(int i) => Recorders[i].LastValue * 1e-6 - UsualCosts[i] / Mathf.Max(usualCount, 1);
            HitchOrder.Sort((a, b) => Extra(b).CompareTo(Extra(a)));
            StringBuilder text = new StringBuilder();
            for (int i = 0; i < 9 && i < HitchOrder.Count; i++) text.Append(RecorderNames[HitchOrder[i]]).Append(' ').Append(Extra(HitchOrder[i]).ToString("0")).Append("; ");
            return text.ToString();
        }

        private static void ReportHitches()
        {
            Notes.AppendLine("  Frame tersendat: " + hitchCount + ", penanda yang diamati: " + Recorders.Count);
            Notes.Append(HitchList);
            List<int> order = new List<int>();
            for (int i = 0; i < Recorders.Count; i++) order.Add(i);
            double Extra(int i) => HitchCosts[i] / Mathf.Max(hitchCount, 1) - UsualCosts[i] / Mathf.Max(usualCount, 1);
            if (hitchCount > 0)
            {
                order.Sort((a, b) => Extra(b).CompareTo(Extra(a)));
                Notes.AppendLine("  Penanda dengan tambahan waktu terbesar saat tersendat (tersendat / biasa, ms):");
                for (int i = 0; i < 60 && i < order.Count; i++)
                {
                    int index = order[i];
                    Notes.AppendLine("    " + (HitchCosts[index] / hitchCount).ToString("0.00") + " / " + (UsualCosts[index] / Mathf.Max(usualCount, 1)).ToString("0.00") + "  " + RecorderNames[index]);
                }
            }
            order.Sort((a, b) => UsualCosts[b].CompareTo(UsualCosts[a]));
            Notes.AppendLine("  Penanda termahal pada frame biasa (ms):");
            for (int i = 0; i < 70 && i < order.Count; i++) Notes.AppendLine("    " + (UsualCosts[order[i]] / Mathf.Max(usualCount, 1)).ToString("0.00") + "  " + RecorderNames[order[i]]);
            foreach (ProfilerRecorder recorder in Recorders) recorder.Dispose();
            Recorders.Clear();
            RecorderNames.Clear();
            HitchCosts.Clear();
            UsualCosts.Clear();
        }
    }
}

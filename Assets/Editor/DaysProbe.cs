using System.Linq;
using UnityEngine;

/// Tools/unity.sh DaysProbe.Run "DAYS DONE": from the journey's start (Day.Start, day 0 at 17.7 h) to the end of day 5, hour by hour, what the
/// game's own clocks hold: rain, hatches (and which insect), the spawn after a warm rain, the brook's spate, the mist omen. Nothing is changed.
public static class DaysProbe
{
    public static void Run()
    {
        for (int day = 0; day <= 5; day++)
        {
            var hours = Enumerable.Range(0, 24).Select(h => day * 24 + h + 0.5).Where(c => c >= Day.Start).ToList();
            string Hours(System.Func<double, bool> f) { var hs = hours.Where(f).Select(c => (int)(c % 24)).ToList(); return hs.Count == 0 ? "-" : string.Join(",", hs); }
            Debug.Log($"DAYS day {day}: rain {Hours(c => Weather.At(c).Rain > 0.3f)}; hatch {Hours(c => Hatches.Now(c, Weather.At(c).Rain) != Insect.None)} ({string.Join("/", hours.Select(c => Hatches.Now(c, Weather.At(c).Rain)).Where(i => i != Insect.None).Distinct())}); spate over 0.3 {Hours(c => Spate.At(c) > 0.3f)}; spawn tomorrow said {Hours(c => Spawn.Tomorrow(c) && Weather.At(c).Rain == 0)}; spawning {Hours(c => Spawn.Now(c) == Spawn.Phase.Spawning)}; hungry {Hours(c => Spawn.Now(c) == Spawn.Phase.Hungry)}; mist tomorrow {Hours(c => Tomorrow.Mist(c) > 0.3f)}");
        }
        Debug.Log("DAYS DONE");
    }
}

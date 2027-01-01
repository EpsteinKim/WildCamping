using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;

/// `aboard` (fly rod), `aboardfloat` (float rod; a name ending in 2 would go on from the save of the one before): a fish of 1 kg (1.6 kg on the float rod) already tired, hooked from the boat on open water at a clear noon and wound in:
/// drawn to the side, taken with both hands, looked at and let go. A picture every 0.2 s from the landing on, aboard-<way>-<00..>.jpg, and when it was in the hand.
public static partial class CampLifePlay
{
    partial class Runner
    {
        IEnumerator FromTheBoat(Tackle way, float kg)
        {
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var (day, angler, boat) = (FindAnyObjectByType<Day>(), On<Angler>(), FindAnyObjectByType<Boat>());
            day.Show(24 + 12); yield return Wait(0.5f);
            var (stand, water) = Beach();
            if (stand == Vector3.zero) yield break;
            angler.bot = true;
            int clear = Enumerable.Range(1, 60).FirstOrDefault(d => Weather.At(d * 24 + 12) is var w && w.Rain <= 0 && w.Cloud < 0.15f);
            day.Show(clear * 24 + 12);
            var ahead = Vector3.ProjectOnPlane(water - stand, Vector3.up).normalized;
            float far = Enumerable.Range(8, 30).Select(i => i * 5f).FirstOrDefault(d => Ground(stand + ahead * d) < -2);
            Expect(far > 0, $"open water {far:0} m out");
            boat.Crewed = true; boat.Lay(new Pose(new Vector3(stand.x, 0, stand.z) + ahead * far, Quaternion.LookRotation(ahead))); yield return Wait(5);
            Expect(On<Rower>().Aboard, "sits in the boat");
            if (angler.Way != way) { angler.Change(way); yield return Wait(1.6f); }
            Look(boat.transform.position + ahead * 8); yield return Wait(0.5f);
            typeof(Angler).GetMethod("NewRig", flags).Invoke(angler, null); yield return Wait(0.5f);
            typeof(Angler).GetMethod("Be", flags).Invoke(angler, new object[] { Species.Of("무지개송어"), kg });
            foreach (string yes in new[] { "thrown", "splashed", "deep" }) typeof(Angler).GetField(yes, flags).SetValue(angler, true);
            var at = angler.transform.position + ahead * 6; at.y = Of<float>(angler, "waterAt") - 0.5f;
            Expect(angler.Sim.Hook(at, kg, 10 * kg), "hooked");
            var tired = typeof(FishingSim).GetProperty("Stamina");
            for (float t0 = Time.time; angler.Sim.Fish == FishState.Hooked && Time.time - t0 < 40; ) { tired.SetValue(angler.Sim, 0.05f); angler.Reel = angler.Sim.Tension < 7; yield return null; }
            angler.Reel = false;
            Expect(angler.Sim.Fish == FishState.Landed, $"landed ({angler.Sim.Fish})");
            float begun = Time.time, held = -1; bool letGo = false;
            for (int k = 0; k < 60; k++)
            {
                while (Time.time - begun < k * 0.2f) { if (held < 0 && angler.InHand) held = Time.time - begun; yield return null; }
                if (!letGo && k == 30) { letGo = true; angler.Reel = true; yield return null; angler.Reel = false; } // a click: let go
                yield return Shot($"aboard-{way}-{k:00}");
            }
            Expect(held > 0, $"in the hand {held:0.0} s after the landing");
            Expect(angler.Sim.Fish == FishState.None, $"let go ({angler.Sim.Fish})");
        }
    }
}

using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// `signs` (clear noon), `signs2` (overcast noon), `signs3` (dusk), `signs4` (night by a lantern set down): what the surface shows of a hooked 0.4 kg crucian wound in,
/// from the player's eye held on where it was hooked, 3.5, 6 and 10 m off; a picture every 0.1 s for 2 s, once with the signs of 2027-01-01 and once as before
/// (Angler.Signs). signs-<light>-<m>m-<new|old>-<00..19>.jpg and signs.txt: per picture the time, rings and V alive, Flash, the fish's depth and the water over it.
public static partial class CampLifePlay
{
    partial class Runner
    {
        IEnumerator Signs(string light, float hour, bool overcast, bool lantern)
        {
            var (day, angler, lamp) = (FindAnyObjectByType<Day>(), On<Angler>(), On<Lantern>());
            var (stand, water) = Beach();
            if (stand == Vector3.zero) yield break;
            angler.bot = true;
            int pick = Enumerable.Range(1, 60).FirstOrDefault(d => Weather.At(d * 24 + hour) is var w && w.Rain <= 0 && (overcast ? w.Cloud > 0.8f : w.Cloud < 0.15f));
            Expect(pick > 0, $"{(overcast ? "an overcast" : "a clear")} {hour:0.0} h on day {pick}");
            day.Show(pick * 24 + hour);
            var way = Vector3.ProjectOnPlane(water - stand, Vector3.up).normalized;
            if (lantern)
            {
                lamp.Use(lamp.lantern.GetComponentInChildren<CampSpot>()); yield return Wait(0.3f);
                typeof(Lantern).GetMethod("Drop", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(lamp, new object[] { new Pose(On(stand + Vector3.Cross(way, Vector3.up) * 1.2f + way * 0.6f), Quaternion.identity) });
            }
            yield return Go(stand, stand + way * 5); yield return Wait(6); // the eye gets used to the light
            if (angler.Way != Tackle.Float) { angler.Change(Tackle.Float); yield return Wait(1.6f); }
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.sharedMaterial && r.sharedMaterial.shader.name.Contains("Swarm")))
                Log($"      a swarm (Midges, Swarm.shader): {r.name} at {r.bounds.center}, {r.bounds.size} across, {Vector3.Distance(r.bounds.center, stand):0} m from the stand"); // the black dots in the sky of HandsCheck.Signs
            var notes = new System.Text.StringBuilder();
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            foreach (float far in new[] { 3.5f, 6f, 10f })
                foreach (bool now in new[] { true, false })
                {
                    Angler.Signs = now;
                    typeof(Angler).GetMethod("Be", flags).Invoke(angler, new object[] { Species.Of("붕어"), 0.4f });
                    foreach (string yes in new[] { "thrown", "splashed", "deep" }) typeof(Angler).GetField(yes, flags).SetValue(angler, true);
                    float level = Of<float>(angler, "waterAt");
                    var at = stand + way * far + Vector3.Cross(way, Vector3.up) * 0.8f; at.y = Mathf.Max(level - 0.5f, Ground(at) + 0.1f);
                    Expect(angler.Sim.Hook(at, 0.4f, 5), $"{far} m {(now ? "new" : "old")}: hooked");
                    var spot = new Vector3(at.x, level, at.z);
                    Look(spot);
                    float begun = Time.time;
                    for (int k = 0; k < 20; k++)
                    {
                        while (Time.time - begun < k * 0.1f)
                        {
                            angler.Reel = angler.Sim.Tension < 7;
                            // Neither landed nor lost while it is filmed: set back, the game's rules untouched.
                            if (angler.Sim.Fish != FishState.Hooked) { typeof(FishingSim).GetProperty("Fish").SetValue(angler.Sim, FishState.Hooked); }
                            Look(spot);
                            yield return null;
                        }
                        yield return Shot($"signs-{light}-{far:0.0}m-{(now ? "new" : "old")}-{k:00}");
                        var fish = Of<Fish>(angler, "fish");
                        int rings = FindObjectsByType<WaterDecal>(FindObjectsSortMode.None).Count(d => d.isActiveAndEnabled && d.name != "Wake of a fish");
                        bool vee = FindObjectsByType<WaterDecal>(FindObjectsSortMode.None).Any(d => d.isActiveAndEnabled && d.name == "Wake of a fish");
                        var p = angler.Sim.FishPosition;
                        notes.AppendLine($"{light} {far:0.0} m {(now ? "new" : "old")} {k:00} {Time.time - begun:0.00} s: rings {rings}, V {vee}, flash {fish.Flash:0.00}, fish {level - p.y:0.00} m down, water over the bed {level - Ground(p):0.00} m, {Vector3.Distance(p, stand):0.0} m off, tension {angler.Sim.Tension:0.0} N, sun {Weather.Now.Sun:0.00}");
                    }
                    angler.Reel = false;
                    typeof(FishingSim).GetProperty("Fish").SetValue(angler.Sim, FishState.None);
                    yield return Wait(2.5f); // the last rings die away
                }
            Angler.Signs = true;
            File.AppendAllText(Path.Combine(folder, "signs.txt"), notes.ToString());
            Log($"      {notes.ToString().Split('\n').Length - 1} pictures");
        }
    }
}

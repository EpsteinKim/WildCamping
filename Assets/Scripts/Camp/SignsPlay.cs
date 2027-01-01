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
        /// `splash` (clear noon), `splash2` (overcast): the white a shallow hooked fish throws as it turns hard, brought about at once (Angler.SplashNow) 3.5 and 6 m off,
        /// a picture every 0.05 s for 0.6 s, the whole view, a crop at full size and what moved.
        /// `landsmall`: a 0.15 kg crucian wound in on the float rod and brought to the hand, as the player sees it at a clear noon: a picture every 0.1 s from the
        /// moment it is landed (Sim) for 3 s, the whole view and a crop round the fish. landsmall-<00..29>.jpg, landsmall.txt with lift, height over the water and distance.
        IEnumerator LandSmall()
        {
            var (day, angler) = (FindAnyObjectByType<Day>(), On<Angler>());
            day.Show(24 + 12); yield return Wait(0.5f);
            var (stand, water) = Beach();
            if (stand == Vector3.zero) yield break;
            angler.bot = true;
            int pick = Enumerable.Range(1, 60).FirstOrDefault(d => Weather.At(d * 24 + 12) is var w && w.Rain <= 0 && w.Cloud < 0.15f);
            day.Show(pick * 24 + 12);
            var way = Vector3.ProjectOnPlane(water - stand, Vector3.up).normalized;
            yield return Go(stand, stand + way * 4); yield return Wait(3);
            if (angler.Way != Tackle.Float) { angler.Change(Tackle.Float); yield return Wait(1.6f); }
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            typeof(Angler).GetMethod("NewRig", flags)?.Invoke(angler, null);
            typeof(Angler).GetMethod("Be", flags).Invoke(angler, new object[] { Species.Of("붕어"), 0.15f });
            foreach (string yes in new[] { "thrown", "splashed", "deep" }) typeof(Angler).GetField(yes, flags).SetValue(angler, true);
            float level = Of<float>(angler, "waterAt");
            // Hooked out in the water, 2.5 m past the edge, not on the beach: at 4.5 m from the stand it lay on gravel and came in under the view.
            float edge = 0; while (edge < 30 && Ground(stand + way * edge) > level - 0.05f) edge += 0.25f;
            var at = stand + way * (edge + 2.5f); at.y = Mathf.Max(level - 0.4f, Ground(at) + 0.1f);
            Log($"      the water's edge {edge:0.0} m off, the fish {edge + 2.5f:0.0} m");
            Expect(angler.Sim.Hook(at, 0.15f, 11 * 0.15f), "a 0.15 kg crucian on");
            float began = Time.time;
            while (angler.Sim.Fish == FishState.Hooked && Time.time - began < 40) { angler.Reel = angler.Sim.Tension < 7; Look(angler.Sim.FishPosition); yield return null; }
            angler.Reel = false;
            Expect(angler.Sim.Fish == FishState.Landed, $"landed after {Time.time - began:0.0} s");
            var notes = new System.Text.StringBuilder();
            before = null;
            float landed = Time.time;
            var aim = Vector3.zero;
            for (int k = 0; k < 30; k++)
            {
                while (Time.time - landed < k * 0.1f) yield return null;
                var fish = Of<Fish>(angler, "fish");
                if (k == 0) aim = Eye.position + way * 4 + Vector3.down * 1.2f; // out over the water it was hooked in, a little down, as one winding in looks
                Look(aim); // held there: turned after the fish as it came close, the view swung round to the land
                yield return Capture($"landsmall-{k:00}", fish.transform.position);
                notes.AppendLine($"{k:00} {Time.time - landed:0.00} s: lift {angler.Lifted:0.00}, fish {fish.transform.position.y - level:+0.00;-0.00} m over the water, {Vector3.SignedAngle(way, Vector3.ProjectOnPlane(fish.transform.position - Eye.position, Vector3.up), Vector3.up):0} deg from the water's way, {Vector3.Distance(fish.transform.position, Eye.position):0.00} m from the eye, in hand {angler.InHand}");
            }
            File.WriteAllText(Path.Combine(folder, "landsmall.txt"), notes.ToString());
            Log("      30 pictures from landed");
        }

        IEnumerator Splashes(string light, bool overcast, float hour = 12, bool lantern = false)
        {
            // Four throws one after another at one spot 6 m off, 1.2 s apart, the rod to one side and nothing wound: as the game throws it now (the wild rise's
            // numbers), a heavier heft, larger and longer sheets, and as the film has it (CF79Frposak 144 to 145 s: a low ragged sheet 30 to 50 cm wide and 15 to
            // 25 cm high, drops back within half a second, lace for a second or two). Pictures at 0.05, 0.15, 0.3, 0.5 and 0.9 s after each.
            var (day, angler) = (FindAnyObjectByType<Day>(), On<Angler>());
            day.Show(24 + 12); yield return Wait(0.5f);
            var (stand, water) = Beach();
            if (stand == Vector3.zero) yield break;
            angler.bot = true;
            int pick = Enumerable.Range(1, 60).FirstOrDefault(d => Weather.At(d * 24 + hour) is var w && w.Rain <= 0 && (overcast ? w.Cloud > 0.8f : w.Cloud < 0.15f));
            Expect(pick > 0, $"{(overcast ? "an overcast" : "a clear")} {hour:0.0} h on day {pick}");
            day.Show(pick * 24 + hour);
            var way = Vector3.ProjectOnPlane(water - stand, Vector3.up).normalized;
            var side = Vector3.Cross(way, Vector3.up);
            // Over open water 6 m off, with nothing of the shore's rocks between (the overcast 3.5 m lay behind one in w0102).
            var spot = Enumerable.Range(0, 11).Select(i => stand + way * 6 + side * ((i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 1f)).FirstOrDefault(q => Ground(q) < -0.5f && !Physics.Linecast(stand + Vector3.up * 1.6f, new Vector3(q.x, 0.1f, q.z)) && !Physics.CheckBox(new Vector3(q.x, 0.5f, q.z), new Vector3(1.2f, 0.4f, 1.2f)) && Ground(q + way * 0.8f) < -0.4f && Ground(q - way * 0.8f) < -0.3f); // clear water under it and round it: in w0103 overcast a rock stood right before it
            if (spot == Vector3.zero) spot = stand + way * 6;
            var rings = FindAnyObjectByType<Wildlife>().Get<global::Rings>();
            float level = Of<float>(angler, "waterAt"); spot.y = level;
            if (lantern)
            {
                var lamp = On<Lantern>();
                lamp.Use(lamp.lantern.GetComponentInChildren<CampSpot>()); yield return Wait(0.3f);
                typeof(Lantern).GetMethod("Drop", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(lamp, new object[] { new Pose(On(stand + side * 1.2f + way * 0.6f), Quaternion.identity) });
            }
            yield return Go(stand, spot); Look(spot - side * 0.7f); yield return Wait(lantern || hour > 19 ? 6 : 4); // the rod, held on the right, off the spot; the eye used to the dark
            // Three sizes by the game's own Splash: the whole 0.5, 0.8 and 1.1 m (for the 20 cm crucian it throws 0.5).
            var drawn = Of<Fish>(angler, "fish"); float small = Mathf.Lerp(0.5f, 1.1f, Mathf.InverseLerp(0.2f, 0.5f, drawn ? drawn.Length : 0.2f));
            var throws = new (string name, System.Action throw_)[]
            {
                ("0.5m", () => angler.SplashNow(spot, 0.5f / small)),
                ("0.8m", () => angler.SplashNow(spot, 0.8f / small)),
                ("1.1m", () => angler.SplashNow(spot, 1.1f / small)),
            };
            before = null;
            foreach (var (name, throw_) in throws)
            {
                throw_();
                float begun = Time.time;
                foreach (float at in Enumerable.Range(1, 12).Select(k => k * 0.1f))
                {
                    while (Time.time - begun < at) yield return null;
                    yield return Capture($"splash-{light}-{name}-{at:0.00}s", spot);
                }
                while (Time.time - begun < 2.5f) yield return null; // the patch breaks up before the next
            }
            Log($"      four throws 6 m off at {spot}, {Vector3.Distance(spot, stand):0.0} m from the stand, sun {Weather.Now.Sun:0.00}");
        }
        bool splashing;
        Color[] before;
        // The whole view, a crop round the place at full size, and how much that crop changed since the picture before, four times as bright: motion is what is found.
        IEnumerator Capture(string name, Vector3 place)
        {
            yield return new WaitForEndOfFrame();
            var image = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); image.Apply();
            File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), image.EncodeToJPG(88));
            var p = Camera.main.WorldToScreenPoint(place);
            int w = 400, h = 225, x = Mathf.Clamp((int)p.x - w / 2, 0, Screen.width - w), y = Mathf.Clamp((int)p.y - h / 2, 0, Screen.height - h);
            var crop = image.GetPixels(x, y, w, h);
            var c = new Texture2D(w, h, TextureFormat.RGB24, false); c.SetPixels(crop); c.Apply();
            File.WriteAllBytes(Path.Combine(folder, name + "-crop.jpg"), c.EncodeToJPG(92));
            if (before != null && before.Length == crop.Length)
            {
                var d = new Color[crop.Length];
                for (int i = 0; i < d.Length; i++) { float v = Mathf.Clamp01(4 * ((Vector4)crop[i] - (Vector4)before[i]).magnitude); d[i] = new Color(v, v, v); }
                c.SetPixels(d); c.Apply();
                File.WriteAllBytes(Path.Combine(folder, name + "-moved.jpg"), c.EncodeToJPG(92));
            }
            before = crop;
            Destroy(image); Destroy(c);
        }

        /// `rises` (clear noon), `rises2` (overcast), `rises3` (dusk 20.2): a wild 0.5 kg trout's splashy rise and its tail slap, thrown on purpose by the game's own
        /// Risers.White and rings, 6, 15 and 30 m off over open water; the whole view and a crop at 0.1, 0.3 and 0.8 s. rises-<light>-<m>m-<splash|slap>-<s>s.jpg
        IEnumerator Rises(string light, float hour, bool overcast)
        {
            var (day, angler) = (FindAnyObjectByType<Day>(), On<Angler>());
            day.Show(24 + 12); yield return Wait(0.5f);
            var (stand, water) = Beach();
            if (stand == Vector3.zero) yield break;
            angler.bot = true;
            int pick = Enumerable.Range(1, 60).FirstOrDefault(d => Weather.At(d * 24 + hour) is var w && w.Rain <= 0 && (overcast ? w.Cloud > 0.8f : w.Cloud < 0.15f));
            Expect(pick > 0, $"{(overcast ? "an overcast" : "a clear")} {hour:0.0} h on day {pick}");
            day.Show(pick * 24 + hour);
            var way = Vector3.ProjectOnPlane(water - stand, Vector3.up).normalized;
            var life = FindAnyObjectByType<Wildlife>();
            var (rings, risers) = (life.Get<global::Rings>(), life.Get<Risers>());
            float l = Species.Of("무지개송어").lengthAtKg * Mathf.Pow(0.5f, 1 / 3f), level = Of<float>(angler, "waterAt");
            yield return Go(stand, stand + way * 10); yield return Wait(4);
            foreach (float far in new[] { 6f, 15f, 30f })
                foreach (var how in new[] { Rise.Splash, Rise.Slap })
                {
                    var spot = stand + way * far; spot.y = level;
                    Look(spot + Vector3.Cross(way, Vector3.up) * (-0.1f * far)); yield return Wait(0.6f); // the rod, held on the right, off it
                    before = null;
                    if (how == Rise.Splash) rings.Drop(spot, 1.5f + l, 1); else rings.Drop(spot, 3.2f, 1.3f);
                    risers.White(how, spot, l);
                    float begun = Time.time;
                    foreach (float at in new[] { 0.1f, 0.3f, 0.8f })
                    {
                        while (Time.time - begun < at) yield return null;
                        yield return Capture($"rises-{light}-{far:0}m-{how.ToString().ToLower()}-{at:0.0}s", spot);
                    }
                    yield return Wait(2.5f);
                }
            Log($"      a 0.5 kg trout ({l:0.00} m): splash and slap at 6, 15 and 30 m, sun {Weather.Now.Sun:0.00}");
        }

        IEnumerator Signs(string light, float hour, bool overcast, bool lantern)
        {
            var (day, angler, lamp) = (FindAnyObjectByType<Day>(), On<Angler>(), On<Lantern>());
            day.Show(24 + 12); yield return Wait(0.5f); // the beach is found by day (at 20.2 it was not: s0101 signs3)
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
            // (Rings are drawn in the build: the wild fish's stood plain by the lantern, s0101 signs4. No proof ring any more.)
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            foreach (float far in splashing ? new[] { 3.5f, 6f } : new[] { 3.5f, 6f, 10f })
                foreach (bool now in splashing ? new[] { true } : new[] { true, false })
                {
                    Angler.Signs = now;
                    typeof(Angler).GetMethod("NewRig", flags)?.Invoke(angler, null); // a fresh line: the one before may have parted (s0101 signs4, 10 m)
                    typeof(Angler).GetMethod("Be", flags).Invoke(angler, new object[] { Species.Of("붕어"), 0.4f });
                    foreach (string yes in new[] { "thrown", "splashed", "deep" }) typeof(Angler).GetField(yes, flags).SetValue(angler, true);
                    float level = Of<float>(angler, "waterAt");
                    // Over water half a metre deep or more, along the shore if need be: at 3.5 m the float hung over dry stones (s0101 signs4).
                    var side = Vector3.Cross(way, Vector3.up);
                    var at = Enumerable.Range(0, 21).Select(i => stand + way * far + side * ((i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 0.8f + 0.8f)).Where(q => Ground(q) < level - 0.55f).DefaultIfEmpty(stand + way * far + side * 0.8f).First();
                    at.y = Mathf.Max(level - 0.5f, Ground(at) + 0.1f);
                    Expect(angler.Sim.Hook(at, 0.4f, 5), $"{far} m {(now ? "new" : "old")}: hooked");
                    var spot = new Vector3(at.x, level, at.z);
                    Look(spot);
                    if (splashing) { yield return Wait(0.5f); angler.SplashNow(); }
                    float begun = Time.time, every = splashing ? 0.05f : 0.1f;
                    for (int k = 0; k < (splashing ? 12 : 20); k++)
                    {
                        while (Time.time - begun < k * every)
                        {
                            angler.Reel = angler.Sim.Tension < 7 && Vector3.Distance(angler.Sim.FishPosition, stand) > 2.5f; // not so near that the sim lands it: set back to Hooked, a landed fish hung in the air (s0101, 6 m)
                            // Neither landed nor lost while it is filmed: set back, the game's rules untouched.
                            if (angler.Sim.Fish != FishState.Hooked) { typeof(FishingSim).GetProperty("Fish").SetValue(angler.Sim, FishState.Hooked); }
                            Look(spot);
                            yield return null;
                        }
                        if (k == 0) before = null;
                        yield return Capture($"{(splashing ? "splash" : "signs")}-{light}-{far:0.0}m-{(now ? "new" : "old")}-{k:00}", Of<Fish>(angler, "fish").transform.position);
                        var fish = Of<Fish>(angler, "fish");
                        int rings = FindObjectsByType<WaterDecal>(FindObjectsSortMode.None).Count(d => d.isActiveAndEnabled && !d.name.StartsWith("Wake of"));
                        bool vee = FindObjectsByType<WaterDecal>(FindObjectsSortMode.None).Any(d => d.isActiveAndEnabled && d.name == "Wake of the hooked fish");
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

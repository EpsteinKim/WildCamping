using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

/// The stages of `-campcheck` for the hot spring, see Tools/check_spring.sh: pictures, the walk up and back, a bath with real keys, a journey saved in the water and taken up again, what it costs.
public static partial class CampLifePlay
{
    partial class Runner
    {
        /// The way up from the camp that the land offers, every 40 metres or so.
        static readonly Vector2[] Way = { new(1036, 52), new(1040, -104), new(1040, -248), new(1008, -424), new(956, -572), new(936, -688), new(876, -844), new(832, -928), new(776, -988), new(732, -1068), new(716, -1132), new(716, -1180), new(712, -1232), new(760, -1272), new(824, -1256), new(880, -1252), new(956, -1212), new(985, -1200) };

        /// The same, turn by turn, for feet.
        static readonly Vector2[] Steps = { new(1036, 52), new(1044, -8), new(1040, -68), new(1040, -132), new(1040, -196), new(1040, -260), new(1040, -324), new(1024, -388), new(996, -448), new(984, -512), new(956, -572), new(936, -632), new(932, -696), new(916, -760), new(888, -816), new(876, -840), new(857, -884), new(843, -910), new(818, -948), new(803, -970), new(796, -976), new(780, -984), new(772, -996), new(764, -1004), new(760, -1012), new(736, -1056), new(732, -1068), new(724, -1088), new(720, -1100), new(720, -1108), new(716, -1116), new(716, -1180), new(716, -1216), new(712, -1224), new(712, -1240), new(720, -1256), new(728, -1264), new(736, -1280), new(744, -1280), new(776, -1264), new(788, -1260), new(800, -1256), new(828, -1256), new(836, -1253), new(854, -1253), new(876, -1251), new(898, -1249), new(920, -1230), new(932, -1220), new(940, -1212), new(948, -1216), new(972, -1204), new(984, -1204), new(992, -1200), new(1000, -1192) };

        static Vector3 Over(Vector2 p, float up = 1.65f)
        {
            float y = Physics.RaycastAll(new Vector3(p.x, 900, p.y), Vector3.down, 1000, ~(1 << Bather.Water), QueryTriggerInteraction.Ignore).Where(h => h.collider is not CharacterController).Select(h => h.point.y).DefaultIfEmpty().Max();
            return new Vector3(p.x, y + up, p.y);
        }

        static Vector3 Water(in Basins.Pool k, float up = 0) => new(k.At.x, k.Level + up, k.At.y);

        IEnumerator SpringLook()
        {
            var args = Environment.GetCommandLineArgs();
            int given = Array.IndexOf(args, "-only");
            var only = given < 0 ? null : args[given + 1].Split(',');
            On<Angler>().enabled = On<Camper>().enabled = On<Walker>().enabled = On<CharacterController>().enabled = false;
            var day = FindAnyObjectByType<Day>();
            Vector3 main = Water(Basins.Main), column = main + Vector3.up * 14;
            Vector3 camp = Over(Way[0]), west = Over(new Vector2(-900, 420)), pass = Over(Sites.BentTree + new Vector2(-1, -3)), lake = new(-500, 0, 800);
            Vector3 edge = Over(Basins.Place(-4.6f, -3.4f)), below = Over(Basins.Place(-4.5f, 7.5f)), wide = Over(Basins.Place(-9, -9), 2.4f), bank = Over(Basins.Place(3.4f, -2), 1.5f);
            Vector3 seat = new(Basins.Seat.x, Basins.Main.Level + 0.32f, Basins.Seat.y);
            float dawn = 6.2f, noon = 12.3f, dusk = 18.7f, night = 23.5f;
            var shots = new List<(string name, double hour, Vector3 at, Vector3 to, float lens)>
            {
                ("01-camp-dawn", dawn, camp, column, 65), ("02-camp-dawn-near", dawn, camp, column, 14), ("03-camp-dusk", dusk, camp, column, 40), ("04-west-dawn", 7.2, west, column, 20), ("05-pass-dusk", 19.2, pass, column, 30), ("06-camp-noon-near", noon, camp, column, 14),
                ("30-edge-dawn", dawn, edge, main + Vector3.down * 0.4f, 65), ("31-edge-noon", noon, edge, main + Vector3.down * 0.4f, 65), ("32-edge-dusk", dusk, edge, main + Vector3.down * 0.4f, 65), ("33-edge-night", night, edge, main + Vector3.down * 0.4f, 65),
                ("34-below-noon", noon, below, main, 65), ("35-below-dusk", dusk, below, main, 65), ("36-wide-noon", noon, wide, main, 65), ("37-wide-dawn", dawn, wide, lake, 65), ("38-bank-noon", noon, bank, Water(Basins.Main, -0.4f), 65),
                ("40-crust", noon, Over(Basins.Place(-2.6f, 4.2f), 1.2f), Water(Basins.Last), 55), ("41-spill", noon, Over(Basins.Place(-0.9f, -0.4f), 1.4f), Over(Basins.Along(0, 0.5f, out _), 0.2f), 50), ("42-bottom", noon, Over(Basins.Step, 1.65f), main + Vector3.down * 0.5f, 60),
                ("43-hung", noon, Over(Basins.Place(0.15f, -1.95f), 1.25f), GameObject.Find("hung_spoon").transform.position + Vector3.down * 0.25f, 40), ("44-rain", 24 + 15.2, edge, main, 65),
                ("50-seat-noon", noon, seat, lake, 65), ("51-seat-dusk", dusk, seat, lake, 65), ("52-seat-dawn", dawn, seat, lake, 65), ("53-seat-night", night, seat, lake + Vector3.up * 500, 65),
            };
            for (int i = 9; i < Way.Length; i += 2)
            {
                var ahead = i + 1 < Way.Length ? Way[i + 1] : Basins.Centre;
                shots.Add(($"1{(i - 9) / 2}-way", 10.5, Over(Way[i]), Over(Vector2.Lerp(ahead, Basins.Centre, 0.3f), 8), 65));
            }
            var cam = Camera.main;
            foreach (var (name, hour, at, to, lens) in shots)
            {
                if (only != null && !only.Any(o => name.StartsWith(o))) continue;
                day.Show(hour);
                cam.fieldOfView = lens;
                player.transform.SetPositionAndRotation(at - Vector3.up * 1.65f, Quaternion.identity);
                Eye.SetPositionAndRotation(at, Quaternion.LookRotation(to - at));
                yield return Big(name, 6);
                Log($"{name} at {at}, column {Spring.Column:0.00}, cold {Warmth.ColdAt(at.y):0.00}, shade {Shader.GetGlobalVector("_SteamShade")}, wind {Wind.Force:0.0}, rain {Weather.Now.Rain:0.00}");
            }
        }

        /// Up and down on foot, the same pace, slope and step as Walker's.
        IEnumerator SpringWalk()
        {
            On<Angler>().enabled = On<Camper>().enabled = On<Walker>().enabled = false;
            var body = On<CharacterController>();
            Vector2 At() => new(player.transform.position.x, player.transform.position.z);
            float walked = 0, seconds = 0;
            int round = 0;
            void Put(Vector2 p) { body.enabled = false; player.transform.position = Over(p, 0.1f); body.enabled = true; }
            float Go(Vector2 to, int most = 6000)
            {
                float left = 0, best = float.MaxValue;
                int since = 0;
                for (int i = 0; i < most && (left = (to - At()).magnitude) > 0.5f; i++)
                {
                    var before = player.transform.position;
                    var way = (to - At()).normalized;
                    float rise = Mathf.Max(0, Ground(before + new Vector3(way.x, 0, way.y)) - Ground(before));
                    var move = way * (2.4f * (1 - 0.35f * Mathf.Min(1, rise)) / Mathf.Sqrt(1 + rise * rise));
                    body.Move(new Vector3(move.x, -5, move.y) * (1 / 30f));
                    walked += (player.transform.position - before).magnitude;
                    seconds += 1 / 30f;
                    // Whoever does not get on for a second looks for another way.
                    if (left < best - 0.1f) (best, since) = (left, 0); else if (++since > 30) break;
                }
                return left;
            }
            bool Reach(Vector2 s)
            {
                if (Go(s) < 1) return true;
                var here = At();
                round++;
                var aside = new Vector2(s.y - here.y, here.x - s.x).normalized;
                foreach (float off in new[] { 3f, -3f, 8, -8, 16, -16 }) { Go(here + aside * off, 400); if (Go(s) < 1) return true; }
                return false;
            }
            var stops = Steps.Append(Basins.Place(-6, -2)).Append(Basins.Step).ToArray();
            foreach (bool up in new[] { true, false })
            {
                var line = up ? stops : stops.Reverse().ToArray();
                Put(line[0]);
                (walked, seconds, round) = (0, 0, 0);
                int stuck = 0;
                foreach (var s in line.Skip(1)) { if (!Reach(s)) { stuck++; Log($"  stuck at {player.transform.position} on the way to {s}"); Put(s); } yield return null; }
                Expect(stuck == 0, $"{(up ? "up" : "down")}: {walked:0} m, {seconds / 60:0.0} minutes at a walk, {round} times round something, stuck {stuck}");
            }
            // Round the basins and through them, from every side, and out again.
            Put(Basins.Step);
            foreach (var k in Basins.All)
                for (int a = 0; a < 8; a++)
                {
                    Put(k.At);
                    float deep = k.Level - player.transform.position.y;
                    float left = Go(Basins.Edge(k, a * Mathf.PI / 4, 1.1f), 300);
                    Log($"  out of {k.Level} to {a * 45}: {left:0.0} m short, {deep:0.00} m deep, level there {Brook.Level(new Vector3(k.At.x, k.Level - 0.3f, k.At.y)):0.00}");
                }
        }

        /// Runner.Go knows only the terrain, which lies far below the model of the rock here.
        IEnumerator Stand(Vector2 at, Vector3 look)
        {
            On<Walker>().enabled = On<CharacterController>().enabled = false;
            player.transform.position = Over(at, 0.06f);
            yield return Wait(0.1f);
            On<Walker>().enabled = On<CharacterController>().enabled = true;
            yield return Wait(0.5f);
            Look(look);
            yield return Wait(0.3f);
        }

        IEnumerator IntoWater()
        {
            yield return Stand(Basins.Step, Water(Basins.Main));
            Look(Water(Basins.Main, -0.1f) + (Over(Basins.Step, 0) - Water(Basins.Main)) * 0.55f); yield return Wait(0.3f);
            Log("before the eyes: " + string.Join(", ", Physics.SphereCastAll(Eye.position, 0.07f, Eye.forward, 2.7f).OrderBy(h => h.distance).Select(h => $"{h.collider.name} {h.distance:0.00}")) + $"; hands full {On<Walker>().HandsFull}, seated {On<Walker>().Seated}, keys {Cursor.lockState}");
            yield return Shot("hint");
            yield return Press(Key.E);
        }

        IEnumerator SpringBath()
        {
            var day = FindAnyObjectByType<Day>();
            day.Show(18.4);
            var bather = On<Bather>();
            yield return IntoWater();
            Expect(bather.Busy, "E goes in");
            for (int i = 0; i < 9; i++) { yield return Wait(0.75f); yield return Shot($"in-{i}"); }
            yield return Wait(2);
            Expect(bather.Soaking && Mathf.Abs(Eye.position.y - Basins.Main.Level - 0.32f) < 0.05f, $"sitting, eyes {Eye.position.y - Basins.Main.Level:0.00} m over the water, rod away {!On<Angler>().enabled}");
            yield return Big("soak-dusk", 3);
            On<Walker>().Pitch = 48; yield return Wait(0.3f); yield return Big("soak-knees", 2);
            left = true; Send(); yield return Wait(1.5f); yield return Big("soak-stir", 1); left = false; Send();
            On<Walker>().Pitch = 12; player.transform.Rotate(0, 60, 0); yield return Big("soak-right", 2);
            player.transform.Rotate(0, 100, 0); yield return Big("soak-back", 2);
            player.transform.Rotate(0, -160, 0);
            On<Walker>().Pitch = -5;
            float warm = Warmth.Level;
            for (int i = 0; i < 5 && day && !Until("깊은 밤"); i++) yield return Wheel(1);
            yield return Press(Key.E); yield return Wait(5); yield return Wait(9);
            Expect(bather.Soaking && Day.Hour is > 22.5f and < 23.6f, $"dozed until {Day.Hour:0.0}, still in the water");
            Expect(File.Exists(Path.Combine(Save.Folder, "save.json")), "saved on waking");
            On<Walker>().Pitch = -46; yield return Wait(3); Log($"ears {Spring.Sunk:0.00}, cutoff {Eye.GetComponent<AudioLowPassFilter>().cutoffFrequency:0}"); yield return Big("soak-night", 3);
            On<Walker>().Pitch = 5;
            down.Add(Key.W); Send(); yield return Wait(0.3f); down.Clear(); Send();
            for (int i = 0; i < 6; i++) { yield return Wait(0.8f); yield return Shot($"out-{i}"); }
            yield return Wait(3);
            Expect(!bather.Busy && On<CharacterController>().enabled && !On<Walker>().Seated && Mathf.Abs(Eye.localPosition.y - 1.65f) < 0.02f && On<Angler>().enabled, $"out again at {Basins.Out(new Vector2(player.transform.position.x, player.transform.position.z)):0.0} m from the water, rod back {On<Angler>().enabled}");
            Expect(Warmth.Level > 0.95f && Warmth.Level > warm && Warmth.Deep > 0.6f, $"warm {Warmth.Level:0.00}, deep {Warmth.Deep:0.00}, wet {Warmth.Wet:0.00}");
            yield return Shot("after-rod");
            float before = Warmth.Level;
            yield return Wait(10);
            Log($"ten seconds cost {before - Warmth.Level:0.0000} of warmth, 0.0167 without a bath");

            // What hangs there.
            day.Show(24 + 10);
            var spoon = GameObject.Find("hung_spoon").transform.position + Vector3.down * 0.3f;
            yield return Stand(Basins.Place(0.1f, -2.8f), spoon);
            Look(spoon); yield return Wait(0.3f); yield return Shot("hung-hint");
            yield return Press(Key.E); yield return Wait(1.1f); yield return Shot("hung-touch"); yield return Wait(2.5f);
            Look(spoon); yield return Wait(0.3f);
            yield return Press(Key.E); yield return Wait(1); yield return Shot("hung-mine"); yield return Wait(2.5f);
            var keep = On<Keepsake>();
            Expect(keep.mine.gameObject.activeSelf && !keep.Busy, "own float hangs");
            foreach (var (name, hours) in new[] { ("hung-day1", 24 + 34.0), ("hung-day4", 24 + 84.0) }) { day.Show(hours); yield return Wait(5.5f); Look(spoon); yield return Wait(0.5f); yield return Shot(name); }
            Expect(keep.mineStone.gameObject.activeSelf, "after three days it is stone");

            day.Show(24 + 84 + 8.4);
            yield return IntoWater();
            yield return Wait(11);
            Expect(bather.Soaking, "in once more; the game ends here, in the water");
        }

        static bool Until(string when) => FindAnyObjectByType<Hint>() is { } h && ((string)typeof(Hint).GetField("offer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(h)).Contains(when);

        IEnumerator SpringSaved()
        {
            yield return Wait(1);
            var p = player.transform.position;
            float off = Basins.Out(new Vector2(p.x, p.z));
            Expect(off is > -1 and < 5 && !On<Walker>().Seated && On<CharacterController>().enabled && Mathf.Abs(Eye.localPosition.y - 1.65f) < 0.02f, $"taken up {off:0.0} m from the water's edge, on the feet, {p.y - Basins.Main.Level:0.00} m over it");
            Expect(On<CharacterController>().isGrounded, "on firm ground");
            Expect(On<Angler>().enabled && !On<Bather>().boots.gameObject.activeSelf, "rod in the hand, boots on");
            Expect(Warmth.Level > 0.5f && Warmth.Deep > 0.1f && On<Keepsake>().mineStone.gameObject.activeSelf, $"warmth {Warmth.Level:0.00} and {Warmth.Deep:0.00} kept, float still there");
            yield return Shot("continued");
            yield return IntoWater();
            yield return Wait(11);
            Expect(On<Bather>().Soaking, "and in again");
        }

        IEnumerator SpringCost()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            On<Angler>().enabled = On<Camper>().enabled = On<Walker>().enabled = On<CharacterController>().enabled = false;
            var day = FindAnyObjectByType<Day>();
            var spring = GameObject.Find("Hot spring");
            var cam = Camera.main;
            cam.targetTexture = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Settings.Fit(2560, 1440);
            var main = Water(Basins.Main);
            foreach (var (name, hour, at, to) in new[] { ("in the water, dawn", 6.2, new Vector3(Basins.Seat.x, Basins.Main.Level + 0.32f, Basins.Seat.y), new Vector3(-300, 0, -100)), ("edge, dawn", 6.2, Over(Basins.Place(-4.6f, -3.4f)), main), ("camp, dawn", 6.2, Over(Way[0]), main) })
            {
                day.Show(hour);
                player.transform.SetPositionAndRotation(at - Vector3.up * 1.65f, Quaternion.identity);
                Eye.SetPositionAndRotation(at, Quaternion.LookRotation(to - at));
                yield return Wait(3);
                // Whole, without steam, the basins as a plain film (no mirror, no depth of its own), and nothing of it; in turns, so that whatever else the machine does falls on all alike.
                var took = Enumerable.Range(0, 4).Select(_ => new List<double>()).ToArray();
                var timing = new FrameTiming[1];
                var waters = spring.GetComponentsInChildren<Renderer>(true).Where(r => r.name.StartsWith("water")).ToArray();
                var own = waters.Select(r => r.sharedMaterial).ToArray();
                var film = waters.First(r => r.name.StartsWith("water run")).sharedMaterial;
                for (int round = 0; round < 16; round++)
                {
                    int mode = round % 4;
                    spring.GetComponent<Spring>().enabled = mode is 0 or 2;
                    for (int i = 0; i < waters.Length; i++) { waters[i].enabled = mode < 3; waters[i].sharedMaterial = mode == 2 ? film : own[i]; }
                    for (int i = 0; i < 80; i++)
                    {
                        FrameTimingManager.CaptureFrameTimings();
                        yield return null;
                        if (i > 30 && FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].gpuFrameTime > 0.5) took[mode].Add(timing[0].gpuFrameTime);
                    }
                }
                var mid = took.Select(l => l.OrderBy(t => t).ElementAtOrDefault(l.Count / 2)).ToArray();
                for (int i = 0; i < waters.Length; i++) waters[i].sharedMaterial = own[i];
                Log($"{name}: costs {mid[0] - mid[3]:0.00} ms of {mid[0]:0.00}; steam {mid[0] - mid[1]:0.00}, mirror and depth of the water {mid[0] - mid[2]:0.00}");
            }
        }
    }
}
